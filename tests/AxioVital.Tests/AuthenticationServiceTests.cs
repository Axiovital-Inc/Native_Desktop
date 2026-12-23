using System;
using System.Threading;
using System.Threading.Tasks;
using AxioVital.Application.Contracts;
using AxioVital.Application.Interfaces;
using AxioVital.Infrastructure.Services;
using FluentAssertions;
using Moq;
using Xunit;

namespace AxioVital.Tests;

public class AuthenticationServiceTests
{
    private readonly Mock<IApiClient> _mockApiClient;
    private readonly AuthenticationService _authService;

    public AuthenticationServiceTests()
    {
        AxioVital.Infrastructure.Security.SecureTokenVault.ClearToken();
        _mockApiClient = new Mock<IApiClient>();
        _authService = new AuthenticationService(_mockApiClient.Object);
    }

    [Fact]
    public void InitialState_ShouldNotBeAuthenticated()
    {
        _authService.IsAuthenticated.Should().BeFalse();
        _authService.CurrentToken.Should().BeNull();
        _authService.CurrentUser.Should().BeNull();
    }

    [Fact]
    public async Task LoginAsync_ValidCredentials_SetsAuthenticationState()
    {
        // Arrange
        var expectedResponse = new AuthResponse
        {
            AccessToken = "test-jwt-token-xyz",
            RefreshToken = "test-refresh-token",
            ExpiresAtUtc = DateTime.UtcNow.AddHours(8),
            FirstName = "Herman",
            LastName = "Stewart",
            Roles = new[] { "Physician" },
            Permissions = new[] { "PATIENT_READ", "PATIENT_WRITE" }
        };

        _mockApiClient
            .Setup(c => c.PostAsync<LoginRequest, AuthResponse>(
                "api/v1/auth/login",
                It.IsAny<LoginRequest>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedResponse);

        // Act
        var result = await _authService.LoginAsync("dr.stewart@axiovital.net", "Password123!");

        // Assert
        result.Should().BeTrue();
        _authService.IsAuthenticated.Should().BeTrue();
        _authService.CurrentToken.Should().Be("test-jwt-token-xyz");
        _authService.CurrentUser.Should().NotBeNull();
        _authService.CurrentUser!.FullName.Should().Be("Herman Stewart");
        _mockApiClient.Verify(c => c.SetAuthToken("test-jwt-token-xyz"), Times.Once);
    }

    [Fact]
    public void LoginBypass_Clinician_GrantsCorrectRolesAndPermissions()
    {
        // Act
        _authService.LoginBypass("Dr. Herman Stewart, MD", "Physician");

        // Assert
        _authService.IsAuthenticated.Should().BeTrue();
        _authService.CurrentUser.Should().NotBeNull();
        _authService.CurrentUser!.FirstName.Should().Be("Dr. Herman");
        _authService.CurrentUser!.LastName.Should().Be("Stewart");
        _authService.HasRole("Physician").Should().BeTrue();
        _authService.HasPermission("Patient.Read").Should().BeTrue();
    }

    [Fact]
    public void Logout_ClearsStateAndRevokesToken()
    {
        // Arrange
        _authService.LoginBypass("System Administrator", "Administrator");
        _authService.IsAuthenticated.Should().BeTrue();

        // Act
        _authService.Logout();

        // Assert
        _authService.IsAuthenticated.Should().BeFalse();
        _authService.CurrentToken.Should().BeNull();
        _authService.CurrentUser.Should().BeNull();
        _mockApiClient.Verify(c => c.ClearAuthToken(), Times.Once);
    }
}
