using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using AxioVital.Desktop.Models.Contracts;
using AxioVital.Desktop.Models.Contracts.Boundaries;
using AxioVital.Desktop.Services;
using AxioVital.Desktop.Services.Boundaries;
using FluentAssertions;
using Moq;
using Xunit;

namespace AxioVital.Desktop.Tests;

/// <summary>
/// Phase 7: Desktop Security and Integration Validation Tests.
///
/// Invariants verified:
/// - Desktop does not connect directly to PostgreSQL
/// - Desktop does not contain database credentials
/// - Desktop does not make authoritative authorization decisions
/// - Desktop uses backend security decisions
/// - Desktop handles failed authentication states
/// - Desktop handles device-trust failures
/// - Desktop handles MFA state
/// - Desktop handles denied requests
/// - Desktop handles authorized responses
/// </summary>
public class DesktopSecurityAndIntegrationTests
{
    private readonly Mock<IApiClient> _mockApiClient = new();
    private readonly Mock<IAxioCardClient> _mockCardClient = new();
    private readonly Mock<ISecureSessionClient> _mockSessionClient = new();
    private readonly Mock<IDesktopCardAuthenticationClient> _mockCardAuthClient = new();
    private readonly Mock<IDesktopDeviceTrustClient> _mockTrustClient = new();

    #region 1. Direct Database Access & Database Credentials Invariant

    [Fact]
    public void Desktop_MustNotReferenceDatabasePackages_OrDirectDatabaseDrivers()
    {
        var desktopAssembly = typeof(AuthenticationService).Assembly;
        var referencedAssemblies = desktopAssembly.GetReferencedAssemblies();

        referencedAssemblies.Should().NotContain(a => a.Name != null &&
            (a.Name.Contains("Npgsql", StringComparison.OrdinalIgnoreCase) ||
             a.Name.Contains("EntityFrameworkCore", StringComparison.OrdinalIgnoreCase) ||
             a.Name.Contains("Microsoft.Data.SqlClient", StringComparison.OrdinalIgnoreCase) ||
             a.Name.Contains("MySql", StringComparison.OrdinalIgnoreCase) ||
             a.Name.Contains("Oracle", StringComparison.OrdinalIgnoreCase)));
    }

    [Fact]
    public void Desktop_ModelsAndServices_MustNotContainDatabaseCredentials()
    {
        var desktopAssembly = typeof(AuthenticationService).Assembly;
        var types = desktopAssembly.GetTypes();

        foreach (var type in types)
        {
            var props = type.GetProperties(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            foreach (var prop in props)
            {
                var name = prop.Name.ToLowerInvariant();
                name.Should().NotContain("dbpassword");
                name.Should().NotContain("connectionstring");
                name.Should().NotContain("masterkey");
                name.Should().NotContain("databasehost");
            }
        }
    }

    #endregion

    #region 2. Backend Security Decisions Authoritative Over Desktop

    [Fact]
    public async Task Desktop_DoesNotMakeAuthoritativeAuthorizationDecisions_UsesBackendDecision()
    {
        var authService = new AuthenticationService(_mockApiClient.Object);

        // Backend response explicitly provides user permissions
        var backendAuthResponse = new AuthResponse
        {
            AccessToken = "valid-backend-jwt",
            Roles = new List<string> { "Nurse" },
            Permissions = new List<string> { "PATIENT_READ" }
        };

        _mockApiClient
            .Setup(c => c.PostAsync<LoginRequest, AuthResponse>("api/v1/auth/login", It.IsAny<LoginRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(backendAuthResponse);

        await authService.LoginAsync("nurse@hospital.local", "Password123!");

        // Desktop honors backend permissions: PATIENT_READ is allowed, but CLINICAL_WRITE is denied
        authService.HasPermission("PATIENT_READ").Should().BeTrue();
        authService.HasPermission("CLINICAL_WRITE").Should().BeFalse(
            "Desktop cannot grant permissions not provided by backend authoritative token.");
    }

    #endregion

    #region 3. Handles Failed Authentication States

    [Fact]
    public async Task Desktop_HandlesFailedAuthenticationStates()
    {
        var authService = new AuthenticationService(_mockApiClient.Object);

        // Backend rejects authentication
        _mockApiClient
            .Setup(c => c.PostAsync<LoginRequest, AuthResponse>("api/v1/auth/login", It.IsAny<LoginRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((AuthResponse?)null);

        var loginResult = await authService.LoginAsync("baduser@hospital.local", "WrongPass");

        loginResult.Should().BeFalse();
        authService.IsAuthenticated.Should().BeFalse();
        authService.CurrentToken.Should().BeNull();
        authService.CurrentUser.Should().BeNull();
    }

    #endregion

    #region 4. Handles Device-Trust Failures

    [Fact]
    public async Task Desktop_HandlesDeviceTrustFailures_HaltsCardFlow()
    {
        _mockCardClient.Setup(c => c.IsCardAttachedAsync(It.IsAny<CancellationToken>())).ReturnsAsync(true);
        _mockCardClient.Setup(c => c.ReadCardDataAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CardReadClientDto("CARD-001", true, null, DateTime.UtcNow));
        _mockSessionClient.Setup(s => s.EstablishSessionAsync("CARD-001", It.IsAny<CancellationToken>()))
            .ReturnsAsync("SES-001");
        _mockCardAuthClient.Setup(a => a.AuthenticateCardAsync("CARD-001", "SES-001", "PROOF", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CardAuthenticationClientResult(true, "CARD-001", "SES-001", null, DateTime.UtcNow));

        // Device Trust FAILS
        _mockTrustClient.Setup(t => t.EvaluateDeviceTrustAsync("UNTRUSTED-DEVICE", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DeviceTrustClientEvaluation(false, "UNTRUSTED-DEVICE", "FAILED", "TPM hardware integrity check failed", DateTime.UtcNow));

        var coordinator = new AxioCardDesktopFlowCoordinator(
            _mockCardClient.Object,
            _mockSessionClient.Object,
            _mockCardAuthClient.Object,
            _mockTrustClient.Object);

        await coordinator.DetectCardAsync();
        await coordinator.ReadCardAsync();
        await coordinator.EstablishSessionAsync();
        await coordinator.AuthenticateCardAsync("PROOF");

        var trustResult = await coordinator.EvaluateDeviceTrustAsync("UNTRUSTED-DEVICE");

        trustResult.IsSuccess.Should().BeFalse();
        coordinator.CurrentState.Should().Be(AxioCardDesktopState.Failed);
    }

    #endregion

    #region 5. Handles MFA State

    [Fact]
    public void Desktop_HandlesMfaLockoutState()
    {
        var maintenanceService = new MaintenanceSecurityService();

        // 5 consecutive failed MFA/PIN attempts
        for (int i = 0; i < 5; i++)
        {
            maintenanceService.VerifyMaintenanceCredential($"INVALID_PIN_{i}");
        }

        maintenanceService.IsLockedOut.Should().BeTrue();
        maintenanceService.FailedAttempts.Should().Be(5);
        maintenanceService.LockoutUntilUtc.Should().BeAfter(DateTime.UtcNow);
    }

    #endregion

    #region 6. Handles Denied Requests & Authorized Responses

    [Fact]
    public async Task Desktop_HandlesDeniedRequests_AndSessionExpiration()
    {
        var authService = new AuthenticationService(_mockApiClient.Object);

        _mockApiClient
            .Setup(c => c.PostAsync<LoginRequest, AuthResponse>("api/v1/auth/login", It.IsAny<LoginRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AuthResponse { AccessToken = "valid-token", Roles = new List<string> { "Doctor" } });

        await authService.LoginAsync("doc@hospital.local", "Password123!");
        authService.IsAuthenticated.Should().BeTrue();

        // When backend returns 401 Unauthorized, desktop raises SessionExpired and clears state
        bool sessionExpiredTriggered = false;
        authService.SessionExpired += (s, e) => sessionExpiredTriggered = true;

        _mockApiClient.Raise(c => c.UnauthorizedResponseReceived += null, EventArgs.Empty);

        sessionExpiredTriggered.Should().BeTrue();
        authService.IsAuthenticated.Should().BeFalse();
        authService.CurrentToken.Should().BeNull();
    }

    [Fact]
    public async Task Desktop_HandlesAuthorizedResponses_SuccessfullyPopulatesSession()
    {
        var authService = new AuthenticationService(_mockApiClient.Object);

        var response = new AuthResponse
        {
            AccessToken = "jwt-access-token",
            RefreshToken = "jwt-refresh-token",
            Email = "clinician@hospital.local",
            FirstName = "Siddharth",
            LastName = "Roy",
            TenantId = "AXP-KL-7K4R2F",
            Roles = new List<string> { "Clinician", "Physician" },
            Permissions = new List<string> { "PATIENT_READ", "CLINICAL_WRITE" }
        };

        _mockApiClient
            .Setup(c => c.PostAsync<LoginRequest, AuthResponse>("api/v1/auth/login", It.IsAny<LoginRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);

        var success = await authService.LoginAsync("clinician@hospital.local", "Secret");

        success.Should().BeTrue();
        authService.IsAuthenticated.Should().BeTrue();
        authService.CurrentToken.Should().Be("jwt-access-token");
        authService.CurrentUser!.Email.Should().Be("clinician@hospital.local");
        authService.CurrentUser.TenantId.Should().Be("AXP-KL-7K4R2F");
        authService.HasRole("Clinician").Should().BeTrue();
        authService.HasPermission("CLINICAL_WRITE").Should().BeTrue();
    }

    #endregion
}
