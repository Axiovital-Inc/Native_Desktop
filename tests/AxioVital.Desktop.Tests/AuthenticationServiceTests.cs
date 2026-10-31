using AxioVital.Desktop.Models.Contracts;
using AxioVital.Desktop.Services;
using FluentAssertions;
using Moq;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace AxioVital.Desktop.Tests;

public class AuthenticationServiceTests
{
    private readonly Mock<IApiClient> _mockApiClient;
    private readonly AuthenticationService _authService;

    public AuthenticationServiceTests()
    {
        _mockApiClient = new Mock<IApiClient>();
        _authService = new AuthenticationService(_mockApiClient.Object);
    }

    [Fact]
    public async Task LoginAsync_WithValidCredentials_AuthenticatesAndInjectsBearerToken()
    {
        var authResponse = new AuthResponse
        {
            AccessToken = "sample-valid-jwt-token",
            RefreshToken = "sample-refresh-token",
            Email = "operator@axiovital.local",
            FirstName = "Clinical",
            LastName = "Operator",
            TenantId = Guid.NewGuid().ToString(),
            Roles = new List<string> { "Operator" },
            Permissions = new List<string> { "PATIENT_READ", "PATIENT_CREATE" }
        };

        _mockApiClient
            .Setup(c => c.PostAsync<LoginRequest, AuthResponse>(
                "api/v1/auth/login",
                It.Is<LoginRequest>(r => r.Identifier == "operator@axiovital.local" && r.Password == "Password123!"),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(authResponse);

        var result = await _authService.LoginAsync("operator@axiovital.local", "Password123!");

        result.Should().BeTrue();
        _authService.IsAuthenticated.Should().BeTrue();
        _authService.CurrentToken.Should().Be("sample-valid-jwt-token");
        _authService.CurrentUser.Should().NotBeNull();
        _authService.CurrentUser!.Email.Should().Be("operator@axiovital.local");
        _authService.CurrentUser.FullName.Should().Be("Clinical Operator");

        _mockApiClient.Verify(c => c.SetAuthToken("sample-valid-jwt-token"), Times.Once);
    }

    [Fact]
    public async Task LoginAsync_WithInvalidCredentials_ReturnsFalseAndRemainsUnauthenticated()
    {
        _mockApiClient
            .Setup(c => c.PostAsync<LoginRequest, AuthResponse>(
                "api/v1/auth/login",
                It.IsAny<LoginRequest>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((AuthResponse?)null);

        var result = await _authService.LoginAsync("wrong@user.com", "BadPassword");

        result.Should().BeFalse();
        _authService.IsAuthenticated.Should().BeFalse();
        _authService.CurrentToken.Should().BeNull();
        _authService.CurrentUser.Should().BeNull();
        _mockApiClient.Verify(c => c.SetAuthToken(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task HasPermission_WhenAdministrator_ReturnsTrueForAnyPermission()
    {
        var adminResponse = new AuthResponse
        {
            AccessToken = "admin-jwt-token",
            Roles = new List<string> { "Administrator" },
            Permissions = new List<string>() // empty permissions list
        };

        _mockApiClient
            .Setup(c => c.PostAsync<LoginRequest, AuthResponse>("api/v1/auth/login", It.IsAny<LoginRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(adminResponse);

        await _authService.LoginAsync("admin@axiovital.local", "Secret");

        _authService.HasPermission("PATIENT_CREATE").Should().BeTrue();
        _authService.HasPermission("SYSTEM_SHUTDOWN").Should().BeTrue();
        _authService.HasRole("Administrator").Should().BeTrue();
    }

    [Fact]
    public async Task HasPermission_WhenStandardUser_RespectsExplicitPermissions()
    {
        var operatorResponse = new AuthResponse
        {
            AccessToken = "operator-jwt-token",
            Roles = new List<string> { "Operator" },
            Permissions = new List<string> { "PATIENT_READ", "PATIENT_CREATE" }
        };

        _mockApiClient
            .Setup(c => c.PostAsync<LoginRequest, AuthResponse>("api/v1/auth/login", It.IsAny<LoginRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(operatorResponse);

        await _authService.LoginAsync("operator@axiovital.local", "Secret");

        _authService.HasPermission("PATIENT_READ").Should().BeTrue();
        _authService.HasPermission("PATIENT_CREATE").Should().BeTrue();
        _authService.HasPermission("USER_DELETE").Should().BeFalse();
    }

    [Fact]
    public async Task Logout_ClearsTokenAndState()
    {
        var authResponse = new AuthResponse
        {
            AccessToken = "token-to-clear",
            Email = "provider@axiovital.local",
            Roles = new List<string> { "Physician" }
        };

        _mockApiClient
            .Setup(c => c.PostAsync<LoginRequest, AuthResponse>("api/v1/auth/login", It.IsAny<LoginRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(authResponse);

        await _authService.LoginAsync("provider@axiovital.local", "Secret");
        _authService.IsAuthenticated.Should().BeTrue();

        _authService.Logout();

        _authService.IsAuthenticated.Should().BeFalse();
        _authService.CurrentToken.Should().BeNull();
        _authService.CurrentUser.Should().BeNull();
        _mockApiClient.Verify(c => c.ClearAuthToken(), Times.Once);
    }

    [Fact]
    public async Task UnauthorizedResponseReceived_TriggersSessionExpiredAndClearsAuth()
    {
        var authResponse = new AuthResponse
        {
            AccessToken = "will-expire-token",
            Email = "operator@axiovital.local",
            Roles = new List<string> { "Operator" }
        };

        _mockApiClient
            .Setup(c => c.PostAsync<LoginRequest, AuthResponse>("api/v1/auth/login", It.IsAny<LoginRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(authResponse);

        await _authService.LoginAsync("operator@axiovital.local", "Secret");
        _authService.IsAuthenticated.Should().BeTrue();

        bool sessionExpiredFired = false;
        _authService.SessionExpired += (s, e) => sessionExpiredFired = true;

        // Simulate 401 Unauthorized event from ApiClient
        _mockApiClient.Raise(c => c.UnauthorizedResponseReceived += null, EventArgs.Empty);

        sessionExpiredFired.Should().BeTrue();
        _authService.IsAuthenticated.Should().BeFalse();
        _authService.CurrentToken.Should().BeNull();
    }

    [Theory]
    [InlineData("Dr. Herman Stewart", "Dr. Herman", "Stewart", "Physician")]
    [InlineData("Dr. R. Sharma", "Dr. R.", "Sharma", "Physician")]
    [InlineData("Dr. K. Iyer", "Dr. K.", "Iyer", "Physician")]
    [InlineData("Nurse Jenkins", "Nurse", "Jenkins", "Nurse")]
    [InlineData("Administrator", "System", "Administrator", "Administrator")]
    public void LoginBypass_WithUserRole_SetsCorrectIdentityAndRoles(string inputUser, string expectedFirst, string expectedLast, string expectedRole)
    {
        _authService.LoginBypass(inputUser);

        _authService.IsAuthenticated.Should().BeTrue();
        _authService.CurrentUser.Should().NotBeNull();
        _authService.CurrentUser!.FirstName.Should().Be(expectedFirst);
        _authService.CurrentUser.LastName.Should().Be(expectedLast);
        _authService.HasRole(expectedRole).Should().BeTrue();
        _authService.HasPermission("Patient.Read").Should().BeTrue();
        _authService.HasPermission("Clinical.All").Should().BeTrue();
    }

    [Fact]
    public async Task LogoutAsync_CallsApiLogoutEndpoint_AndClearsSession()
    {
        _authService.LoginBypass("admin@axiovital.local", "Administrator");
        _authService.IsAuthenticated.Should().BeTrue();

        _mockApiClient
            .Setup(c => c.PostAsync<object>("api/v1/auth/logout", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new object());

        await _authService.LogoutAsync();

        _authService.IsAuthenticated.Should().BeFalse();
        _authService.CurrentToken.Should().BeNull();
        _authService.CurrentUser.Should().BeNull();
        _mockApiClient.Verify(c => c.ClearAuthToken(), Times.Once);
        _mockApiClient.Verify(c => c.PostAsync<object>("api/v1/auth/logout", It.IsAny<CancellationToken>()), Times.Once);
    }
}
