using System;
using AxioVital.Infrastructure.Security;
using FluentAssertions;
using Xunit;

namespace AxioVital.Tests;

public class MaintenanceSecurityTests
{
    private readonly MaintenanceSecurityService _securityService;

    public MaintenanceSecurityTests()
    {
        _securityService = new MaintenanceSecurityService();
    }

    [Fact]
    public void InitialState_ShouldBeLocked()
    {
        _securityService.IsMaintenanceUnlocked.Should().BeFalse();
        _securityService.FailedAttempts.Should().Be(0);
        _securityService.IsLockedOut.Should().BeFalse();
    }

    [Fact]
    public void VerifyCredential_CorrectMasterPassword_UnlocksConsole()
    {
        // Act
        bool result = _securityService.VerifyMaintenanceCredential("axiovital@2026");

        // Assert
        result.Should().BeTrue();
        _securityService.IsMaintenanceUnlocked.Should().BeTrue();
        _securityService.FailedAttempts.Should().Be(0);
    }

    [Fact]
    public void VerifyCredential_IncorrectPassword_IncrementsFailedAttempts()
    {
        // Act
        bool result = _securityService.VerifyMaintenanceCredential("wrong-password-123");

        // Assert
        result.Should().BeFalse();
        _securityService.IsMaintenanceUnlocked.Should().BeFalse();
        _securityService.FailedAttempts.Should().Be(1);
        _securityService.RemainingAttempts.Should().Be(4);
    }

    [Fact]
    public void RepeatedFailures_TriggersLockout()
    {
        // Act - 5 failed attempts
        for (int i = 0; i < 5; i++)
        {
            _securityService.VerifyMaintenanceCredential($"wrong-{i}");
        }

        // Assert
        _securityService.IsLockedOut.Should().BeTrue();
        _securityService.LockoutUntilUtc.Should().NotBeNull();
        _securityService.LockoutUntilUtc.Should().BeAfter(DateTime.UtcNow);

        // Further attempt is immediately rejected
        bool furtherAttempt = _securityService.VerifyMaintenanceCredential("axiovital@2026");
        furtherAttempt.Should().BeFalse();
    }
}

