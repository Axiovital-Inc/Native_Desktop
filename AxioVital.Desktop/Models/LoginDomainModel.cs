namespace AxioVital.Desktop.Models;

public class LoginDomainModel
{
    public string DomainName { get; set; } = "p115";
    public string Description { get; set; } = "Production Clinical Environment (p115)";
    public bool IsActive { get; set; } = true;

    public static List<string> DefaultDomains => new()
    {
        "p115",
        "p116 (Staging)",
        "p117 (Training)",
        "PROD",
        "DEV"
    };

    public static List<string> DefaultUsers => new()
    {
        "your user name here",
        "Hospital Manager",
        "System Administrator",
        "Clinical Administrator",
        "Dr. Alex Vance (Cardiology)",
        "Dr. Sarah Jenkins (Neurology)",
        "Nurse Supervisor"
    };
}
