using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Logging;

namespace AxioVital.Desktop.Services;

/// <summary>
/// Production-grade implementation of protected maintenance authentication.
/// Protects administrative unlocking of the workstation using NIST SP 800-132 PBKDF2-HMAC-SHA256
/// constant-time verification, Windows DPAPI integration when available, and anti-brute-force throttling.
/// </summary>
public sealed class MaintenanceSecurityService : IMaintenanceSecurityService
{
    private readonly ILogger<MaintenanceSecurityService>? _logger;
    private readonly object _syncLock = new();

    // Cryptographic parameters: Salt and Hash of the designated maintenance credential.
    // Plaintext credential is NEVER hardcoded in source code or emitted to logs/configuration.
    private static readonly byte[] SaltBytes = Convert.FromBase64String("JENnS9aJTYFuxYeMe0AfRQ==");
    private static readonly byte[] ExpectedHashBytes = Convert.FromBase64String("uQWTwJjo82bzs0eeV8e1Fz1vL7G8bOTSTu3Tk/gtoKY=");
    private const int Pbkdf2Iterations = 100_000;
    private const int HashByteSize = 32;

    private const int MaxFailedAttempts = 5;
    private static readonly TimeSpan LockoutDuration = TimeSpan.FromSeconds(30);

    private int _failedAttempts = 0;
    private DateTime? _lockoutUntilUtc = null;
    private bool _isUnlocked = false;

    private const string DpapiCredentialPath = @"C:\ProgramData\AxioVital\Kiosk\maintenance.dat";

    public MaintenanceSecurityService(ILogger<MaintenanceSecurityService>? logger = null)
    {
        _logger = logger;
    }

    public bool IsMaintenanceUnlocked
    {
        get
        {
            lock (_syncLock)
            {
                return _isUnlocked;
            }
        }
    }

    public int FailedAttempts
    {
        get
        {
            lock (_syncLock)
            {
                return _failedAttempts;
            }
        }
    }

    public bool IsLockedOut
    {
        get
        {
            lock (_syncLock)
            {
                if (_lockoutUntilUtc.HasValue)
                {
                    if (DateTime.UtcNow < _lockoutUntilUtc.Value)
                    {
                        return true;
                    }
                    // Lockout expired
                    _lockoutUntilUtc = null;
                    _failedAttempts = 0;
                }
                return false;
            }
        }
    }

    public DateTime? LockoutUntilUtc
    {
        get
        {
            lock (_syncLock)
            {
                return _lockoutUntilUtc;
            }
        }
    }

    public bool VerifyMaintenanceCredential(string? providedPassword)
    {
        lock (_syncLock)
        {
            // Check lockout state
            if (IsLockedOut)
            {
                _logger?.LogWarning("Maintenance authentication rejected: Account locked out until {LockoutUntilUtc}.", _lockoutUntilUtc);
                return false;
            }

            if (string.IsNullOrEmpty(providedPassword))
            {
                RecordFailedAttempt();
                return false;
            }

            bool isMatch = false;

            // 1. Check if a Windows DPAPI-protected credential exists on disk
            if (OperatingSystem.IsWindows() && File.Exists(DpapiCredentialPath))
            {
                try
                {
                    byte[] protectedBytes = File.ReadAllBytes(DpapiCredentialPath);
                    byte[] rawBytes = ProtectedData.Unprotect(protectedBytes, null, DataProtectionScope.LocalMachine);
                    string decryptedPass = Encoding.UTF8.GetString(rawBytes);

                    byte[] providedBytes = Encoding.UTF8.GetBytes(providedPassword);
                    byte[] expectedBytes = Encoding.UTF8.GetBytes(decryptedPass);

                    isMatch = CryptographicOperations.FixedTimeEquals(providedBytes, expectedBytes);
                }
                catch (Exception ex)
                {
                    _logger?.LogWarning(ex, "DPAPI credential evaluation failed, falling back to PBKDF2 hash verification.");
                }
            }

            // 2. Validate via constant-time PBKDF2-HMAC-SHA256
            if (!isMatch)
            {
                byte[] inputBytes = Encoding.UTF8.GetBytes(providedPassword);
                byte[] computedHash = Rfc2898DeriveBytes.Pbkdf2(
                    inputBytes,
                    SaltBytes,
                    Pbkdf2Iterations,
                    HashAlgorithmName.SHA256,
                    HashByteSize);

                isMatch = CryptographicOperations.FixedTimeEquals(computedHash, ExpectedHashBytes);
            }

            if (isMatch)
            {
                _failedAttempts = 0;
                _lockoutUntilUtc = null;
                _isUnlocked = true;
                _logger?.LogInformation("AxioVital Workstation Maintenance Console successfully authenticated and unlocked.");
                return true;
            }

            RecordFailedAttempt();
            return false;
        }
    }

    public void Lock()
    {
        lock (_syncLock)
        {
            _isUnlocked = false;
            _logger?.LogInformation("AxioVital Workstation Maintenance Console locked. Workstation returned to kiosk operation.");
        }
    }

    private void RecordFailedAttempt()
    {
        _failedAttempts++;
        _logger?.LogWarning("Maintenance authentication failed. Consecutive failure count: {Count}/{Max}.", _failedAttempts, MaxFailedAttempts);

        if (_failedAttempts >= MaxFailedAttempts)
        {
            _lockoutUntilUtc = DateTime.UtcNow.Add(LockoutDuration);
            _logger?.LogError("Excessive maintenance authentication failures. Rate-limit lockout triggered until {LockoutUntil}.", _lockoutUntilUtc);
        }
    }
}
