using System.Collections.Generic;

namespace AxioVital.Desktop.Models;

/// <summary>
/// Domain model for clinical environments.
/// </summary>
public class LoginDomainModel
{
    public string DomainName { get; set; } = "PROD";
    public string Description { get; set; } = "Production Clinical Environment (PROD)";
    public bool IsActive { get; set; } = true;

    public static List<string> DefaultDomains => new()
    {
        "PROD",
        "p115",
        "p116 (Staging)",
        "p117 (Training)",
        "DEV"
    };
}
