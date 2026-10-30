namespace AxioVital.Desktop.Models;

public class MessageCenterItem
{
    public string PatientName { get; set; } = string.Empty;
    public string PlanName { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string DetailsDate { get; set; } = string.Empty;
    public string DetailsDesc { get; set; } = string.Empty;
    public string Comment { get; set; } = string.Empty;
    public string OriginatorName { get; set; } = string.Empty;
    public string CreateDate { get; set; } = string.Empty;
    public string StopDate { get; set; } = string.Empty;
    public string StopType { get; set; } = string.Empty;
    public string Status { get; set; } = "Open";

    public string Subject { get; set; } = string.Empty;
    public string DateTimeText { get; set; } = string.Empty;
    public string SenderName { get; set; } = string.Empty;
    public string Priority { get; set; } = "Normal";
    public string PriorityColor { get; set; } = "#333333";
    public string StatusColor { get; set; } = "#28A745";
    public string RowBackground { get; set; } = "#FFFFFF";

    // Dynamic Clinical Demographics for Message Popup Modal
    public string MRN { get; set; } = string.Empty;
    public string AxioId { get; set; } = string.Empty;
    public string Gender { get; set; } = "Male";
    public string DOB { get; set; } = string.Empty;
    public string Weight { get; set; } = string.Empty;
    public string Height { get; set; } = string.Empty;
    public string BloodType { get; set; } = "A+";
    public string HealthLife { get; set; } = "Yes";
    public string Allergies { get; set; } = "No Known Allergies";

    public string From { get; set; } = "System";
    public string To { get; set; } = "Axiovital Admin";
    public string MessageBody { get; set; } = string.Empty;
}
