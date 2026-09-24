using System;

namespace AxioVital.Desktop.Services;

/// <summary>
/// Security service governing access to the protected AxioVital Workstation Maintenance Console.
/// Enforces cryptographic verification, anti-tamper rate limiting, and session unlock states.
/// </summary>
public interface IMaintenanceSecurityService
{
    /// <summary>
    /// Gets whether the maintenance console is currently unlocked.
    /// </summary>
    bool IsMaintenanceUnlocked { get; }

    /// <summary>
    /// Gets the number of consecutive failed authentication attempts in the current window.
    /// </summary>
    int FailedAttempts { get; }

    /// <summary>
    /// Gets whether authentication is currently locked out due to excessive failed attempts.
    /// </summary>
    bool IsLockedOut { get; }

    /// <summary>
    /// Gets the UTC expiration time if the maintenance console is temporarily throttled/locked out.
    /// </summary>
    DateTime? LockoutUntilUtc { get; }

    /// <summary>
    /// Verifies the operator-provided maintenance credential against the protected representation.
    /// </summary>
    /// <param name="providedPassword">The candidate password entered by the technician.</param>
    /// <returns>True if the credential matches and authentication succeeds; otherwise false.</returns>
    bool VerifyMaintenanceCredential(string? providedPassword);

    /// <summary>
    /// Locks the maintenance console, returning the workstation to locked kiosk mode.
    /// </summary>
    void Lock();
}
