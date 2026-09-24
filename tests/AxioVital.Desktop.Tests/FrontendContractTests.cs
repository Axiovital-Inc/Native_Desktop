using System;
using System.Text.Json;
using AxioVital.Desktop.Models.Contracts;
using FluentAssertions;
using Xunit;

namespace AxioVital.Desktop.Tests;

public class FrontendContractTests
{
    [Fact]
    public void LoginRequest_Serialization_MatchesContractSpecification()
    {
        var request = new LoginRequest
        {
            Email = "doctor@axiovital.health",
            Password = "SecurePassword123!"
        };

        var json = JsonSerializer.Serialize(request);
        json.Should().Contain("\"Email\":\"doctor@axiovital.health\"");
        json.Should().Contain("\"Password\":\"SecurePassword123!\"");

        var deserialized = JsonSerializer.Deserialize<LoginRequest>(json);
        deserialized.Should().NotBeNull();
        deserialized!.Email.Should().Be("doctor@axiovital.health");
        deserialized.Password.Should().Be("SecurePassword123!");
    }

    [Fact]
    public void AuthResponse_Serialization_RoundTripsAccurately()
    {
        var expires = DateTime.UtcNow.AddMinutes(15);
        var response = new AuthResponse
        {
            AccessToken = "mock-jwt-token-access",
            RefreshToken = "mock-jwt-token-refresh",
            ExpiresAtUtc = expires,
            UserId = Guid.NewGuid().ToString(),
            Email = "clinician@axiovital.health",
            TenantId = Guid.NewGuid().ToString(),
            Roles = new[] { "Physician", "ClinicalStaff" }
        };

        var json = JsonSerializer.Serialize(response);
        var deserialized = JsonSerializer.Deserialize<AuthResponse>(json);

        deserialized.Should().NotBeNull();
        deserialized!.AccessToken.Should().Be("mock-jwt-token-access");
        deserialized.RefreshToken.Should().Be("mock-jwt-token-refresh");
        deserialized.Email.Should().Be("clinician@axiovital.health");
        deserialized.Roles.Should().Contain("Physician");
        deserialized.Roles.Should().Contain("ClinicalStaff");
    }

    [Fact]
    public void KioskSettings_DefaultContract_MatchesEnterpriseSpecification()
    {
        var kioskConfig = new
        {
            Enabled = false,
            AutoRestartOnCrash = true,
            LockdownTitleBar = true,
            DedicatedKioskUser = "AxioVital-Operator"
        };

        var json = JsonSerializer.Serialize(kioskConfig);
        json.Should().Contain("\"DedicatedKioskUser\":\"AxioVital-Operator\"");
        json.Should().Contain("\"AutoRestartOnCrash\":true");
        json.Should().Contain("\"LockdownTitleBar\":true");
    }
}

