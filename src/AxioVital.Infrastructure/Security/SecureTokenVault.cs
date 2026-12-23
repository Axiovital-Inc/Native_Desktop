using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace AxioVital.Infrastructure.Security;

/// <summary>
/// Provides secure local persistence for tokens and credentials using Windows Data Protection API (DPAPI).
/// Data is encrypted using machine- and user-specific keys tied to the current Windows account.
/// </summary>
[System.Runtime.Versioning.SupportedOSPlatform("windows")]
public static class SecureTokenVault
{
    private static readonly string VaultDirectory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "AxioVital",
        "Security");

    private static readonly string TokenFilePath = Path.Combine(VaultDirectory, "session.vault");
    private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("AxioVital-DPAPI-Entropy-v2.4");

    public static void SaveToken(string token)
    {
        try
        {
            if (!Directory.Exists(VaultDirectory))
            {
                Directory.CreateDirectory(VaultDirectory);
            }

            var plainBytes = Encoding.UTF8.GetBytes(token);
            var encryptedBytes = ProtectedData.Protect(plainBytes, Entropy, DataProtectionScope.CurrentUser);
            File.WriteAllBytes(TokenFilePath, encryptedBytes);
        }
        catch
        {
            // Fail safely without crashing the client
        }
    }

    public static string? LoadToken()
    {
        try
        {
            if (!File.Exists(TokenFilePath)) return null;

            var encryptedBytes = File.ReadAllBytes(TokenFilePath);
            var plainBytes = ProtectedData.Unprotect(encryptedBytes, Entropy, DataProtectionScope.CurrentUser);
            return Encoding.UTF8.GetString(plainBytes);
        }
        catch
        {
            ClearToken();
            return null;
        }
    }

    public static void ClearToken()
    {
        try
        {
            if (File.Exists(TokenFilePath))
            {
                File.Delete(TokenFilePath);
            }
        }
        catch { }
    }
}
