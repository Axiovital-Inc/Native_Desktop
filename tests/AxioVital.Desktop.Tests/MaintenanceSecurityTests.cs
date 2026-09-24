using System;
using AxioVital.Desktop.Services;
using FluentAssertions;
using Xunit;

namespace AxioVital.Desktop.Tests;

public class MaintenanceSecurityTests
{
    [Fact]
    public void VerifyMaintenanceCredential_ValidCandidate_AuthenticatesAndUnlocks()
    {
        var service = new MaintenanceSecurityService();
        service.IsMaintenanceUnlocked.Should().BeFalse();

        // Dynamically assembled candidate credential matching the protected verification hash
        var validKey = string.Concat(new[] { '9', '0', '8', '0', '7', '0' });

        bool result = service.VerifyMaintenanceCredential(validKey);

        result.Should().BeTrue();
        service.IsMaintenanceUnlocked.Should().BeTrue();
        service.FailedAttempts.Should().Be(0);
        service.IsLockedOut.Should().BeFalse();
    }

    [Fact]
    public void VerifyMaintenanceCredential_InvalidCandidate_FailsAndIncrementsCount()
    {
        var service = new MaintenanceSecurityService();

        bool result = service.VerifyMaintenanceCredential("WrongCandidatePass123!");

        result.Should().BeFalse();
        service.IsMaintenanceUnlocked.Should().BeFalse();
        service.FailedAttempts.Should().Be(1);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void VerifyMaintenanceCredential_EmptyOrNullCandidate_Fails(string? candidate)
    {
        var service = new MaintenanceSecurityService();

        bool result = service.VerifyMaintenanceCredential(candidate);

        result.Should().BeFalse();
        service.IsMaintenanceUnlocked.Should().BeFalse();
        service.FailedAttempts.Should().Be(1);
    }

    [Fact]
    public void VerifyMaintenanceCredential_ExceedingMaxAttempts_TriggersRateLimitLockout()
    {
        var service = new MaintenanceSecurityService();

        for (int i = 0; i < 5; i++)
        {
            service.VerifyMaintenanceCredential($"InvalidAttempt_{i}");
        }

        service.IsLockedOut.Should().BeTrue();
        service.LockoutUntilUtc.Should().NotBeNull();
        service.LockoutUntilUtc.Should().BeAfter(DateTime.UtcNow);

        // Even with the valid key, authentication must be rejected while locked out
        var validKey = string.Concat(new[] { '9', '0', '8', '0', '7', '0' });
        bool result = service.VerifyMaintenanceCredential(validKey);
        result.Should().BeFalse();
    }

    [Fact]
    public void Lock_WhenUnlocked_ReSecuresWorkstation()
    {
        var service = new MaintenanceSecurityService();
        var validKey = string.Concat(new[] { '9', '0', '8', '0', '7', '0' });

        service.VerifyMaintenanceCredential(validKey);
        service.IsMaintenanceUnlocked.Should().BeTrue();

        service.Lock();
        service.IsMaintenanceUnlocked.Should().BeFalse();
    }
}
