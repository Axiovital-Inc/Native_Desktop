using System;

namespace AxioVital.Application.Interfaces;

public interface IMaintenanceSecurityService
{
    bool IsMaintenanceUnlocked { get; }
    int FailedAttempts { get; }
    int RemainingAttempts { get; }
    bool IsLockedOut { get; }
    DateTime? LockoutUntilUtc { get; }
    bool VerifyMaintenanceCredential(string? providedPassword);
    void LockMaintenanceConsole();
}
