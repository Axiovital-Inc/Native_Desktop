using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using AxioVital.Desktop.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.ApplicationModel.DataTransfer;
using Windows.Storage;
using Windows.Storage.Pickers;
using Windows.System;

namespace AxioVital.Desktop.Views;

public class PatientClinicalProfile
{
    public Guid? Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Mrn { get; set; } = string.Empty;
    public string Dob { get; set; } = string.Empty;
    public string Age { get; set; } = string.Empty;
    public string Gender { get; set; } = string.Empty;
    public string BloodType { get; set; } = "O+";
    public string Phone { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string Status { get; set; } = "Active Inpatient";
    public string AttendingMd { get; set; } = "Dr. Robert Axio, MD";
    public string Allergies { get; set; } = "Allergies: shellfish";
    public string DoseWt { get; set; } = "Dose Wt: 80.000 kg (04/25/2021)";
    public string HealtheLife { get; set; } = "HealtheLife: No";
    public string Clinic { get; set; } = "Clinic: 01XTQ";
    public string CodeStatus { get; set; } = "Code Status: Active";
    public string Location { get; set; } = "Loc: GLW-01";
    public string Nominee { get; set; } = "Nominee: Mr. Ajan singh";
    public string Fin { get; set; } = "Inpatient FIN: 00095526415 [Admit Dt: 10/6/2020 3:14:12 PM CDT]";

    // Form data
    public string ImplantLot { get; set; } = "";
    public string DermalMatrix { get; set; } = "No";
    public string OpDescription { get; set; } = "";
    public string Comments { get; set; } = "";
    public string OtherComments { get; set; } = "I am signing this report at the direction of administration, in the absence of AxioVital Surgeon 1.";

    // Clinical Sections Data
    public List<(string Title, string Date, string Author, string Summary)> Notes { get; set; } = new();
    public List<(string Allergen, string Reaction, string Severity, string Type)> AllergyList { get; set; } = new();
    public List<(string Code, string Description, string Type, string OnsetDate, string Status)> Diagnoses { get; set; } = new();
    public List<(string MedName, string Dose, string Route, string Frequency, string Status)> Medications { get; set; } = new();
    public List<(string Category, string Details)> Histories { get; set; } = new();
    public (string Provider, string PolicyNo, string GroupNo, string Guarantor, string PlanType) Insurance { get; set; }
}

public class PatientMedicalReport
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Title { get; set; } = string.Empty;
    public string Date { get; set; } = string.Empty;
    public string Author { get; set; } = string.Empty;
    public string Category { get; set; } = "Clinical Note";
    public string Summary { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; } = 0;
    public bool IsUserUploaded { get; set; } = false;
    public string PatientMrn { get; set; } = string.Empty;
}

public sealed partial class PatientProfileView : UserControl
{
    private PatientClinicalProfile? _currentPatient;
    private Border? _activeNavBorder;
    private bool _isMenuExpanded = true;
    private bool _isMenuPinned = true;
    private const double ExpandedWidth = 200;
    private const double CollapsedWidth = 28;

    private readonly List<PatientMedicalReport> _currentReports = new();
    private PatientMedicalReport? _selectedReport = null;
    private string _currentFilterCategory = "All";
    private string _searchFilter = string.Empty;
    private FontIcon? NavDocAddIcon = null;

    public PatientProfileView()
    {
        this.InitializeComponent();
        SetDefaultPatient();
        HighlightNav(NavCarenetNurseSummaryBorder, NavCarenetNurseSummaryBar, NavCarenetNurseSummaryText);
        if (OpNoteProdEdgePanel != null) OpNoteProdEdgePanel.Visibility = Visibility.Visible;
        this.KeyDown += OnPatientProfileKeyDown;
    }

    public void SetDefaultPatient()
    {
        var defaultPatient = new PatientClinicalProfile
        {
            Name = "JOHN DOE",
            Mrn = "AVX-SL-A1H4XE",
            Dob = "03/22/1984",
            Age = "39",
            Gender = "Female",
            BloodType = "A+",
            Phone = "(416) 555-0192",
            Address = "742 Evergreen Terrace, Toronto, ON",
            Status = "Active Inpatient",
            AttendingMd = "Dr. Sarah Miller, MD",
            Allergies = "Allergies: shellfish",
            DoseWt = "Dose Wt: 80.000 kg (04/25/2021)",
            HealtheLife = "HealtheLife: No",
            Clinic = "Clinic: 01XTQ",
            CodeStatus = "Code Status: Active",
            Location = "Loc: GLW-01",
            Nominee = "Nominee: Mr. Ajan singh",
            Fin = "Inpatient FIN: 00095526415 [Admit Dt: 10/6/2020 3:14:12 PM CDT]",
            ImplantLot = "LOT-99281-AXIOVITAL-A",
            DermalMatrix = "No",
            OpDescription = "Routine laparoscopic bilateral exploration and tissue repair",
            Comments = "Patient tolerated general anesthesia without acute complications.",
            OtherComments = "I am signing this report at the direction of administration, in the absence of AxioVital Surgeon 1.",
            Notes = new List<(string, string, string, string)>
            {
                ("Post-Operative Progress Note", "Today 08:30 AM", "Dr. Sarah Miller, MD", "Patient is alert, oriented x4. Surgical site clean, dry and intact. Pain well controlled on oral analgesics. Tolerating regular diet."),
                ("Pre-Anesthetic Evaluation", "Yesterday 04:15 PM", "Dr. Alan Reed, MD (Anesthesiology)", "ASA Class II. Airway Mallampati Class 1. No contraindications to general endotracheal anesthesia."),
                ("Nursing Admission Assessment", "10/06/2025 03:30 PM", "Jane Doe, RN", "Vitals stable upon unit arrival. Fall risk assessment score: Low. Allergy bracelet applied.")
            },
            AllergyList = new List<(string, string, string, string)>
            {
                ("Shellfish", "Anaphylaxis / Hives", "Severe", "Food"),
                ("Penicillin", "Maculopapular Rash", "Moderate", "Drug"),
                ("Latex", "Contact Dermatitis", "Mild", "Environmental")
            },
            Diagnoses = new List<(string, string, string, string, string)>
            {
                ("K40.90", "Unilateral inguinal hernia, without obstruction or gangrene", "Principal", "10/06/2025", "Active"),
                ("I10", "Essential (primary) hypertension", "Chronic", "04/12/2018", "Active"),
                ("E78.5", "Hyperlipidemia, unspecified", "Secondary", "09/19/2020", "Active")
            },
            Medications = new List<(string, string, string, string, string)>
            {
                ("Cefazolin IV", "2 g", "Intravenous", "Q8H x 3 doses", "Active"),
                ("Acetaminophen PO", "650 mg", "Oral", "Q6H PRN Pain", "Active"),
                ("Lisinopril PO", "10 mg", "Oral", "Daily (Morning)", "Active"),
                ("Enoxaparin SubQ", "40 mg", "Subcutaneous", "Daily (DVT Prophylaxis)", "Active")
            },
            Histories = new List<(string, string)>
            {
                ("Past Medical History", "Hypertension (diagnosed 2018), Hyperlipidemia."),
                ("Past Surgical History", "Appendectomy (2004), Right knee arthroscopy (2015)."),
                ("Family History", "Father: Myocardial infarction at age 62. Mother: Type 2 Diabetes."),
                ("Social History", "Non-smoker, occasional social alcohol, denies illicit substances.")
            },
            Insurance = ("Sun Life Financial Healthcare", "POL-99281-01", "GRP-7741", "Self (John Doe)", "Comprehensive Major Medical")
        };

        SetPatient(defaultPatient);
    }

    public void SetPatient(PatientClinicalProfile patient)
    {
        _currentPatient = patient;

        // 1. Form Browser Fields
        if (FormImplantLotBox != null) FormImplantLotBox.Text = patient.ImplantLot;
        if (FormCommentsBox != null) FormCommentsBox.Text = patient.Comments;
        if (FormOtherCommentsBox != null) FormOtherCommentsBox.Text = patient.OtherComments;

        if (FormDermalYes != null) FormDermalYes.IsChecked = (patient.DermalMatrix == "Yes");
        if (FormDermalNo != null) FormDermalNo.IsChecked = (patient.DermalMatrix == "No");
        if (FormDermalUnknown != null) FormDermalUnknown.IsChecked = (patient.DermalMatrix == "Unknown");

        if (FormOpDescriptionCombo != null)
        {
            FormOpDescriptionCombo.Items.Clear();
            FormOpDescriptionCombo.Items.Add(patient.OpDescription);
            FormOpDescriptionCombo.Items.Add("Diagnostic Arthroscopy with debridement");
            FormOpDescriptionCombo.Items.Add("Robotic assisted laparoscopic resection");
            FormOpDescriptionCombo.Items.Add("Endoscopic mucosal evaluation & biopsy");
            FormOpDescriptionCombo.SelectedIndex = 0;
        }

        // Render Clinical Panels
        RenderDocumentation(patient.Notes);
        RenderAllergies(patient.AllergyList);
        RenderDiagnoses(patient.Diagnoses);
        RenderMedications(patient.Medications);
        RenderInsurance(patient.Insurance);
        RenderProviderView();
        RenderResultsReview();
        RenderOrders();
        RenderOutsideRecords();
        RenderClinicalMedia();
        RenderInteractiveView();
        RenderMarSummary();
    }

    private void RenderProviderView()
    {
        if (ProviderNotesContainer == null) return;
        ProviderNotesContainer.Children.Clear();

        var items = new (string Title, string Date, string Author, string Content)[]
        {
            ("Surgical Discharge Summary Plan", "Today 09:15 AM", "Dr. Sarah Miller, MD", "Patient is recovering well post laparoscopic repair. Scheduled for outpatient suture removal in 10 days. Resume activity as tolerated."),
            ("Attending Daily Rounds", "Today 07:45 AM", "Dr. Robert Axio, MD", "Wound site clean without erythema. Pain score 2/10. Discontinue IV antibiotics post 3rd dose. Plan for discharge tomorrow morning."),
            ("Clinical Pharmacy Consultation", "Yesterday 02:00 PM", "Dr. Emily Chen, PharmD", "Renal dosage adjustment reviewed. Lisinopril 10mg verified. No drug-drug interactions detected.")
        };

        foreach (var itm in items)
        {
            var card = new Border
            {
                Background = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 248, 250, 252)),
                BorderBrush = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 226, 232, 240)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(4),
                Padding = new Thickness(14, 10, 14, 10)
            };
            var sp = new StackPanel { Spacing = 4 };
            var headerGrid = new Grid();
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Auto) });

            var titleTb = new TextBlock { Text = itm.Title, FontWeight = Microsoft.UI.Text.FontWeights.Bold, Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 15, 23, 42)), FontSize = 12 };
            var dateTb = new TextBlock { Text = itm.Date, Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 100, 116, 139)), FontSize = 10 };
            Grid.SetColumn(titleTb, 0);
            Grid.SetColumn(dateTb, 1);
            headerGrid.Children.Add(titleTb);
            headerGrid.Children.Add(dateTb);

            var authorTb = new TextBlock { Text = itm.Author, FontSize = 10.5, Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 2, 132, 199)), FontWeight = Microsoft.UI.Text.FontWeights.SemiBold };
            var bodyTb = new TextBlock { Text = itm.Content, FontSize = 11, Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 51, 65, 85)), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 0) };

            sp.Children.Add(headerGrid);
            sp.Children.Add(authorTb);
            sp.Children.Add(bodyTb);
            card.Child = sp;
            ProviderNotesContainer.Children.Add(card);
        }
    }

    private void RenderResultsReview()
    {
        if (ResultsListContainer == null) return;
        ResultsListContainer.Children.Clear();

        var tests = new (string Category, (string Name, string Value, string Unit, string RefRange, string Flag)[] Panels)[]
        {
            ("Complete Blood Count (CBC) • Today 06:30 AM", new [] {
                ("Hemoglobin", "14.2", "g/dL", "13.5 - 17.5", "Normal"),
                ("White Blood Cell (WBC)", "8.4", "x10^3/uL", "4.5 - 11.0", "Normal"),
                ("Platelets", "248", "x10^3/uL", "150 - 450", "Normal"),
                ("Hematocrit", "42.1", "%", "41.0 - 50.0", "Normal")
            }),
            ("Basic Metabolic Panel (BMP) • Today 06:30 AM", new [] {
                ("Sodium", "139", "mmol/L", "135 - 145", "Normal"),
                ("Potassium", "4.1", "mmol/L", "3.5 - 5.0", "Normal"),
                ("Chloride", "102", "mmol/L", "96 - 106", "Normal"),
                ("Creatinine", "0.92", "mg/dL", "0.70 - 1.30", "Normal"),
                ("Glucose (Fasting)", "108", "mg/dL", "70 - 99", "High")
            })
        };

        foreach (var group in tests)
        {
            var header = new TextBlock { Text = group.Category, FontSize = 12, FontWeight = Microsoft.UI.Text.FontWeights.Bold, Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 30, 41, 59)), Margin = new Thickness(0, 4, 0, 2) };
            ResultsListContainer.Children.Add(header);

            var border = new Border { Background = new SolidColorBrush(Colors.White), BorderBrush = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 226, 232, 240)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4) };
            var stack = new StackPanel();

            foreach (var row in group.Panels)
            {
                var rowGrid = new Grid { Height = 28, Padding = new Thickness(12, 0, 12, 0), BorderBrush = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 241, 245, 249)), BorderThickness = new Thickness(0, 0, 0, 1) };
                rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(200) });
                rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(100) });
                rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(80) });
                rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(120) });
                rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(80) });

                var nameTb = new TextBlock { Text = row.Name, FontSize = 11, Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 15, 23, 42)), VerticalAlignment = VerticalAlignment.Center };
                var valTb = new TextBlock { Text = row.Value, FontSize = 11, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, Foreground = row.Flag == "High" ? new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 220, 38, 38)) : new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 15, 23, 42)), VerticalAlignment = VerticalAlignment.Center };
                var unitTb = new TextBlock { Text = row.Unit, FontSize = 10, Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 100, 116, 139)), VerticalAlignment = VerticalAlignment.Center };
                var refTb = new TextBlock { Text = row.RefRange, FontSize = 10, Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 100, 116, 139)), VerticalAlignment = VerticalAlignment.Center };
                var flagTb = new TextBlock { Text = row.Flag, FontSize = 10, FontWeight = Microsoft.UI.Text.FontWeights.Bold, Foreground = row.Flag == "High" ? new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 220, 38, 38)) : new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 16, 185, 129)), VerticalAlignment = VerticalAlignment.Center };

                Grid.SetColumn(nameTb, 0);
                Grid.SetColumn(valTb, 1);
                Grid.SetColumn(unitTb, 2);
                Grid.SetColumn(refTb, 3);
                Grid.SetColumn(flagTb, 4);

                rowGrid.Children.Add(nameTb);
                rowGrid.Children.Add(valTb);
                rowGrid.Children.Add(unitTb);
                rowGrid.Children.Add(refTb);
                rowGrid.Children.Add(flagTb);
                stack.Children.Add(rowGrid);
            }
            border.Child = stack;
            ResultsListContainer.Children.Add(border);
        }
    }

    private void RenderOrders()
    {
        if (OrdersListContainer == null) return;
        OrdersListContainer.Children.Clear();

        var orders = new (string Id, string Type, string Description, string OrderingMd, string Status, string OrderedAt)[]
        {
            ("ORD-2025-8841", "Pharmacy", "Cefazolin IV 2g Q8H x 3 doses", "Dr. Sarah Miller, MD", "Active", "Today 07:00 AM"),
            ("ORD-2025-8842", "Nursing", "Vital signs every 4 hours, record I&O", "Dr. Robert Axio, MD", "Active", "Today 07:15 AM"),
            ("ORD-2025-8843", "Laboratory", "Repeat CBC & Basic Metabolic Panel in AM", "Dr. Sarah Miller, MD", "Pending", "Today 08:30 AM"),
            ("ORD-2025-8844", "Dietary", "Regular post-op diet as tolerated", "Dr. Sarah Miller, MD", "Active", "Today 08:00 AM")
        };

        foreach (var ord in orders)
        {
            var card = new Border
            {
                Background = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 248, 250, 252)),
                BorderBrush = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 226, 232, 240)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(4),
                Padding = new Thickness(14, 8, 14, 8)
            };
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(110) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(90) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(160) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(80) });

            var idTb = new TextBlock { Text = ord.Id, FontSize = 10.5, Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 100, 116, 139)), VerticalAlignment = VerticalAlignment.Center };
            var typeTb = new TextBlock { Text = ord.Type, FontSize = 10.5, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 2, 132, 199)), VerticalAlignment = VerticalAlignment.Center };
            var descTb = new TextBlock { Text = ord.Description, FontSize = 11, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 15, 23, 42)), VerticalAlignment = VerticalAlignment.Center };
            var mdTb = new TextBlock { Text = $"{ord.OrderingMd} ({ord.OrderedAt})", FontSize = 10, Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 71, 85, 105)), VerticalAlignment = VerticalAlignment.Center };
            var statTb = new TextBlock { Text = ord.Status, FontSize = 10.5, FontWeight = Microsoft.UI.Text.FontWeights.Bold, Foreground = ord.Status == "Active" ? new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 16, 185, 129)) : new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 234, 179, 8)), VerticalAlignment = VerticalAlignment.Center };

            Grid.SetColumn(idTb, 0);
            Grid.SetColumn(typeTb, 1);
            Grid.SetColumn(descTb, 2);
            Grid.SetColumn(mdTb, 3);
            Grid.SetColumn(statTb, 4);

            g.Children.Add(idTb);
            g.Children.Add(typeTb);
            g.Children.Add(descTb);
            g.Children.Add(mdTb);
            g.Children.Add(statTb);

            card.Child = g;
            OrdersListContainer.Children.Add(card);
        }
    }

    private void RenderOutsideRecords()
    {
        if (OutsideRecordsListContainer == null) return;
        OutsideRecordsListContainer.Children.Clear();

        var docs = new (string Source, string Type, string Date, string Summary)[]
        {
            ("University Health Network (HIE)", "Continuity of Care Document (CCD)", "09/14/2025", "Outpatient Cardiology Consultation. Normal ECG, LVEF 60%. Continues Lisinopril 10mg."),
            ("Mount Sinai Regional Clinic", "Operative Report", "05/18/2021", "Right knee arthroscopy with partial meniscectomy. Dr. P. Johnson, MD."),
            ("Toronto Western Diagnostic Imaging", "Radiology / Ultrasound Report", "08/10/2025", "Right groin ultrasound confirming reducible indirect inguinal hernia.")
        };

        foreach (var d in docs)
        {
            var card = new Border
            {
                Background = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 248, 250, 252)),
                BorderBrush = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 226, 232, 240)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(4),
                Padding = new Thickness(14, 10, 14, 10)
            };
            var sp = new StackPanel { Spacing = 3 };
            sp.Children.Add(new TextBlock { Text = d.Source, FontSize = 12, FontWeight = Microsoft.UI.Text.FontWeights.Bold, Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 2, 132, 199)) });
            sp.Children.Add(new TextBlock { Text = $"{d.Type} • Date: {d.Date}", FontSize = 10.5, Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 100, 116, 139)) });
            sp.Children.Add(new TextBlock { Text = d.Summary, FontSize = 11, Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 51, 65, 85)), Margin = new Thickness(0, 2, 0, 0) });
            card.Child = sp;
            OutsideRecordsListContainer.Children.Add(card);
        }
    }

    private void RenderClinicalMedia()
    {
        if (ClinicalMediaContainer == null) return;
        ClinicalMediaContainer.Children.Clear();

        var mediaList = new (string Title, string Date, string Modality, string Description)[]
        {
            ("Intraoperative Laparoscopy Capture", "10/06/2025 11:20 AM", "Video Still / High-Res HD", "Bilateral inguinal ring inspection and synthetic mesh placement verification."),
            ("Surgical Incision Site Baseline", "10/06/2025 02:45 PM", "Clinical Photo", "Baseline photo of surgical portal closures. Skin intact, sterile dressings intact."),
            ("Pre-Op Chest X-Ray (PA & Lateral)", "10/05/2025 04:10 PM", "DICOM Radiography", "Clear lung fields, normal cardiothoracic ratio, no active consolidation.")
        };

        foreach (var m in mediaList)
        {
            var card = new Border
            {
                Background = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 248, 250, 252)),
                BorderBrush = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 226, 232, 240)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(4),
                Padding = new Thickness(14, 10, 14, 10)
            };
            var sp = new StackPanel { Spacing = 3 };
            sp.Children.Add(new TextBlock { Text = m.Title, FontSize = 12, FontWeight = Microsoft.UI.Text.FontWeights.Bold, Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 15, 23, 42)) });
            sp.Children.Add(new TextBlock { Text = $"Modality: {m.Modality} • Captured: {m.Date}", FontSize = 10.5, Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 100, 116, 139)) });
            sp.Children.Add(new TextBlock { Text = m.Description, FontSize = 11, Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 51, 65, 85)) });
            card.Child = sp;
            ClinicalMediaContainer.Children.Add(card);
        }
    }

    private void RenderInteractiveView()
    {
        if (IoListContainer == null) return;
        IoListContainer.Children.Clear();

        var flows = new (string Time, string IntakeOral, string IntakeIv, string OutputUrine, string OutputDrain, string NetBalance)[]
        {
            ("08:00 AM", "250 mL (Water)", "125 mL/hr Normal Saline", "350 mL", "15 mL (Serosanguinous)", "+10 mL"),
            ("04:00 AM", "100 mL (Ice chips)", "125 mL/hr Normal Saline", "280 mL", "20 mL", "-35 mL"),
            ("12:00 AM", "150 mL (Juice)", "125 mL/hr Normal Saline", "320 mL", "25 mL", "-20 mL"),
            ("08:00 PM (Yesterday)", "400 mL (Clear Broth)", "125 mL/hr Normal Saline", "450 mL", "30 mL", "+45 mL")
        };

        var border = new Border { Background = new SolidColorBrush(Colors.White), BorderBrush = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 226, 232, 240)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4) };
        var stack = new StackPanel();

        // Header
        var hGrid = new Grid { Height = 26, Background = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 241, 245, 249)), Padding = new Thickness(10, 0, 10, 0) };
        hGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(140) });
        hGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(150) });
        hGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(180) });
        hGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(120) });
        hGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(150) });
        hGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(90) });

        hGrid.Children.Add(new TextBlock { Text = "Time Interval", FontSize = 10, FontWeight = Microsoft.UI.Text.FontWeights.Bold });
        var t1 = new TextBlock { Text = "Oral Intake", FontSize = 10, FontWeight = Microsoft.UI.Text.FontWeights.Bold }; Grid.SetColumn(t1, 1); hGrid.Children.Add(t1);
        var t2 = new TextBlock { Text = "IV Infusion", FontSize = 10, FontWeight = Microsoft.UI.Text.FontWeights.Bold }; Grid.SetColumn(t2, 2); hGrid.Children.Add(t2);
        var t3 = new TextBlock { Text = "Urine Output", FontSize = 10, FontWeight = Microsoft.UI.Text.FontWeights.Bold }; Grid.SetColumn(t3, 3); hGrid.Children.Add(t3);
        var t4 = new TextBlock { Text = "Surgical Drains", FontSize = 10, FontWeight = Microsoft.UI.Text.FontWeights.Bold }; Grid.SetColumn(t4, 4); hGrid.Children.Add(t4);
        var t5 = new TextBlock { Text = "Net Balance", FontSize = 10, FontWeight = Microsoft.UI.Text.FontWeights.Bold }; Grid.SetColumn(t5, 5); hGrid.Children.Add(t5);

        stack.Children.Add(hGrid);

        foreach (var f in flows)
        {
            var rowGrid = new Grid { Height = 26, Padding = new Thickness(10, 0, 10, 0), BorderBrush = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 241, 245, 249)), BorderThickness = new Thickness(0, 0, 0, 1) };
            rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(140) });
            rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(150) });
            rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(180) });
            rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(120) });
            rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(150) });
            rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(90) });

            var c0 = new TextBlock { Text = f.Time, FontSize = 10.5, Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 15, 23, 42)), VerticalAlignment = VerticalAlignment.Center };
            var c1 = new TextBlock { Text = f.IntakeOral, FontSize = 10.5, Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 51, 65, 85)), VerticalAlignment = VerticalAlignment.Center };
            var c2 = new TextBlock { Text = f.IntakeIv, FontSize = 10.5, Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 51, 65, 85)), VerticalAlignment = VerticalAlignment.Center };
            var c3 = new TextBlock { Text = f.OutputUrine, FontSize = 10.5, Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 51, 65, 85)), VerticalAlignment = VerticalAlignment.Center };
            var c4 = new TextBlock { Text = f.OutputDrain, FontSize = 10.5, Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 51, 65, 85)), VerticalAlignment = VerticalAlignment.Center };
            var c5 = new TextBlock { Text = f.NetBalance, FontSize = 10.5, FontWeight = Microsoft.UI.Text.FontWeights.Bold, Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 16, 185, 129)), VerticalAlignment = VerticalAlignment.Center };

            Grid.SetColumn(c0, 0);
            Grid.SetColumn(c1, 1);
            Grid.SetColumn(c2, 2);
            Grid.SetColumn(c3, 3);
            Grid.SetColumn(c4, 4);
            Grid.SetColumn(c5, 5);

            rowGrid.Children.Add(c0);
            rowGrid.Children.Add(c1);
            rowGrid.Children.Add(c2);
            rowGrid.Children.Add(c3);
            rowGrid.Children.Add(c4);
            rowGrid.Children.Add(c5);
            stack.Children.Add(rowGrid);
        }
        border.Child = stack;
        IoListContainer.Children.Add(border);
    }

    private void RenderMarSummary()
    {
        if (_currentPatient != null)
        {
            if (MarPatientNameText != null && !string.IsNullOrWhiteSpace(_currentPatient.Name))
                MarPatientNameText.Text = _currentPatient.Name;
            if (MarPatientMrnText != null && !string.IsNullOrWhiteSpace(_currentPatient.Mrn))
                MarPatientMrnText.Text = _currentPatient.Mrn;
            if (MarPatientGenderText != null && !string.IsNullOrWhiteSpace(_currentPatient.Gender))
                MarPatientGenderText.Text = _currentPatient.Gender;
            if (MarPatientAgeDobText != null && !string.IsNullOrWhiteSpace(_currentPatient.Age) && !string.IsNullOrWhiteSpace(_currentPatient.Dob))
                MarPatientAgeDobText.Text = $"{_currentPatient.Age} years ({_currentPatient.Dob})";
            if (MarResponsiblePartyText != null && !string.IsNullOrWhiteSpace(_currentPatient.Name))
                MarResponsiblePartyText.Text = $"{_currentPatient.Name} (Self)";
        }

        if (MarSummaryContainer == null) return;
        MarSummaryContainer.Children.Clear();

        var mars = new (string Med, string Dose, string Route, string SchedTime, string GivenAt, string GivenBy, string BarcodeStatus)[]
        {
            ("Cefazolin IV", "2 g", "IV Piggyback", "08:00 AM", "08:05 AM", "Jane Doe, RN", "Verified (BCMA Scanned)"),
            ("Lisinopril PO", "10 mg", "Oral", "08:00 AM", "08:12 AM", "Jane Doe, RN", "Verified (BCMA Scanned)"),
            ("Enoxaparin SubQ", "40 mg", "Subcutaneous", "09:00 PM (Yesterday)", "09:02 PM", "Mark Taylor, RN", "Verified (BCMA Scanned)"),
            ("Acetaminophen PO", "650 mg", "Oral PRN", "PRN (06:30 AM)", "06:35 AM", "Jane Doe, RN", "Verified (BCMA Scanned)")
        };

        foreach (var m in mars)
        {
            var card = new Border
            {
                Background = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 248, 250, 252)),
                BorderBrush = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 226, 232, 240)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(4),
                Padding = new Thickness(14, 8, 14, 8)
            };
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(140) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(70) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(110) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(120) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(120) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var m0 = new TextBlock { Text = m.Med, FontSize = 11, FontWeight = Microsoft.UI.Text.FontWeights.Bold, Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 15, 23, 42)), VerticalAlignment = VerticalAlignment.Center };
            var m1 = new TextBlock { Text = m.Dose, FontSize = 10.5, Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 51, 65, 85)), VerticalAlignment = VerticalAlignment.Center };
            var m2 = new TextBlock { Text = m.Route, FontSize = 10.5, Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 100, 116, 139)), VerticalAlignment = VerticalAlignment.Center };
            var m3 = new TextBlock { Text = $"Sched: {m.SchedTime}", FontSize = 10, Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 100, 116, 139)), VerticalAlignment = VerticalAlignment.Center };
            var m4 = new TextBlock { Text = $"Given: {m.GivenAt} ({m.GivenBy})", FontSize = 10, Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 51, 65, 85)), VerticalAlignment = VerticalAlignment.Center };
            var m5 = new TextBlock { Text = m.BarcodeStatus, FontSize = 10, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 16, 185, 129)), VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Right };

            Grid.SetColumn(m0, 0);
            Grid.SetColumn(m1, 1);
            Grid.SetColumn(m2, 2);
            Grid.SetColumn(m3, 3);
            Grid.SetColumn(m4, 4);
            Grid.SetColumn(m5, 5);

            g.Children.Add(m0);
            g.Children.Add(m1);
            g.Children.Add(m2);
            g.Children.Add(m3);
            g.Children.Add(m4);
            g.Children.Add(m5);

            card.Child = g;
            MarSummaryContainer.Children.Add(card);
        }
    }

    // ==================== CLINICAL DOCUMENTATION & MEDICAL REPORTS SIDE PAGE ====================

    private void OnNavDocAddPointerEntered(object sender, PointerRoutedEventArgs e)
    {
        if (NavDocAddButton != null)
        {
            NavDocAddButton.Background = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 19, 77, 116));
        }
        if (NavDocAddIcon != null)
        {
            NavDocAddIcon.Foreground = new SolidColorBrush(Colors.White);
        }
    }

    private void OnNavDocAddPointerExited(object sender, PointerRoutedEventArgs e)
    {
        if (NavDocAddButton != null)
        {
            NavDocAddButton.Background = new SolidColorBrush(Colors.Transparent);
        }
        if (NavDocAddIcon != null)
        {
            NavDocAddIcon.Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 186, 203, 212));
        }
    }

    private async void OnNavDocAddPressed(object sender, PointerRoutedEventArgs e)
    {
        e.Handled = true;
        SelectSection("documentation");
        await TriggerUploadTxtReportAsync();
    }

    private void OnQuickUploadBoxEntered(object sender, PointerRoutedEventArgs e)
    {
        if (sender is Border b)
        {
            b.Background = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 224, 242, 254)); // #E0F2FE
            b.BorderBrush = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 2, 132, 199));   // #0284C7
        }
    }

    private void OnQuickUploadBoxExited(object sender, PointerRoutedEventArgs e)
    {
        if (sender is Border b)
        {
            b.Background = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 240, 249, 255)); // #F0F9FF
            b.BorderBrush = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 125, 211, 252)); // #7DD3FC
        }
    }

    private async void OnQuickUploadBoxPressed(object sender, PointerRoutedEventArgs e)
    {
        e.Handled = true;
        await TriggerUploadTxtReportAsync();
    }

    private async void OnUploadTxtFileClicked(object sender, RoutedEventArgs e)
    {
        await TriggerUploadTxtReportAsync();
    }

    private void OnDocFilterAllClicked(object sender, RoutedEventArgs e)
    {
        _currentFilterCategory = "All";
        UpdateFilterButtons();
        RenderReportsList();
    }

    private void OnDocFilterNotesClicked(object sender, RoutedEventArgs e)
    {
        _currentFilterCategory = "Notes";
        UpdateFilterButtons();
        RenderReportsList();
    }

    private void OnDocFilterUploadedClicked(object sender, RoutedEventArgs e)
    {
        _currentFilterCategory = "Uploaded";
        UpdateFilterButtons();
        RenderReportsList();
    }

    private void UpdateFilterButtons()
    {
        var activeBg = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 0, 92, 138));
        var activeFg = new SolidColorBrush(Colors.White);
        var inactiveBg = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 241, 245, 249));
        var inactiveFg = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 71, 85, 105));

        if (DocFilterAllBtn != null)
        {
            DocFilterAllBtn.Background = _currentFilterCategory == "All" ? activeBg : inactiveBg;
            DocFilterAllBtn.Foreground = _currentFilterCategory == "All" ? activeFg : inactiveFg;
        }
        if (DocFilterNotesBtn != null)
        {
            DocFilterNotesBtn.Background = _currentFilterCategory == "Notes" ? activeBg : inactiveBg;
            DocFilterNotesBtn.Foreground = _currentFilterCategory == "Notes" ? activeFg : inactiveFg;
        }
        if (DocFilterUploadedBtn != null)
        {
            DocFilterUploadedBtn.Background = _currentFilterCategory == "Uploaded" ? activeBg : inactiveBg;
            DocFilterUploadedBtn.Foreground = _currentFilterCategory == "Uploaded" ? activeFg : inactiveFg;
        }
    }

    private void OnDocSearchBoxTextChanged(object sender, TextChangedEventArgs e)
    {
        _searchFilter = DocSearchBox?.Text ?? string.Empty;
        RenderReportsList();
    }

    private void OnViewerCopyClicked(object sender, RoutedEventArgs e)
    {
        try
        {
            if (ViewerReportContentBox != null && !string.IsNullOrEmpty(ViewerReportContentBox.Text))
            {
                var pkg = new Windows.ApplicationModel.DataTransfer.DataPackage();
                pkg.SetText(ViewerReportContentBox.Text);
                Windows.ApplicationModel.DataTransfer.Clipboard.SetContent(pkg);

                if (DocUploadInfoBar != null)
                {
                    DocUploadInfoBar.Severity = InfoBarSeverity.Informational;
                    DocUploadInfoBar.Title = "Copied to Clipboard";
                    DocUploadInfoBar.Message = "Medical report content copied to system clipboard.";
                    DocUploadInfoBar.IsOpen = true;
                }
            }
        }
        catch { }
    }

    private void OnViewerPrintClicked(object sender, RoutedEventArgs e)
    {
        if (DocUploadInfoBar != null)
        {
            DocUploadInfoBar.Severity = InfoBarSeverity.Informational;
            DocUploadInfoBar.Title = "Print Request";
            DocUploadInfoBar.Message = $"Report '{_selectedReport?.Title}' queued for secure workstation print.";
            DocUploadInfoBar.IsOpen = true;
        }
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    private struct OpenFileName
    {
        public int lStructSize;
        public IntPtr hwndOwner;
        public IntPtr hInstance;
        public string lpstrFilter;
        public string lpstrCustomFilter;
        public int nMaxCustFilter;
        public int nFilterIndex;
        public string lpstrFile;
        public int nMaxFile;
        public string lpstrFileTitle;
        public int nMaxFileTitle;
        public string lpstrInitialDir;
        public string lpstrTitle;
        public int Flags;
        public short nFileOffset;
        public short nFileExtension;
        public string lpstrDefExt;
        public IntPtr lCustData;
        public IntPtr lpfnHook;
        public string lpTemplateName;
        public IntPtr pvReserved;
        public int dwReserved;
        public int flagsEx;
    }

    [DllImport("comdlg32.dll", SetLastError = true, CharSet = CharSet.Auto)]
    private static extern bool GetOpenFileName(ref OpenFileName ofn);

    public async Task TriggerUploadTxtReportAsync()
    {
        try
        {
            string? pickedFilePath = null;
            string? pickedContent = null;
            string? pickedFileName = null;
            long pickedSize = 0;

            // Step 1: Windows App SDK FileOpenPicker
            try
            {
                var picker = new FileOpenPicker();
                picker.ViewMode = PickerViewMode.List;
                picker.SuggestedStartLocation = PickerLocationId.Desktop;
                picker.FileTypeFilter.Add(".txt");
                picker.FileTypeFilter.Add(".text");
                picker.FileTypeFilter.Add("*");

                IntPtr hwnd = IntPtr.Zero;
                if (App.MainWindowInstance != null)
                {
                    hwnd = WinRT.Interop.WindowNative.GetWindowHandle(App.MainWindowInstance);
                }
                if (hwnd == IntPtr.Zero && App.Current != null)
                {
                    hwnd = WinRT.Interop.WindowNative.GetWindowHandle(App.Current);
                }

                if (hwnd != IntPtr.Zero)
                {
                    WinRT.Interop.InitializeWithWindow.Initialize(picker, hwnd);
                }

                var file = await picker.PickSingleFileAsync();
                if (file != null)
                {
                    pickedFilePath = file.Path;
                    pickedFileName = file.Name;
                    var props = await file.GetBasicPropertiesAsync();
                    pickedSize = (long)props.Size;
                    pickedContent = await FileIO.ReadTextAsync(file);
                }
            }
            catch (Exception pickerEx)
            {
                System.Diagnostics.Debug.WriteLine($"FileOpenPicker error: {pickerEx.Message}");
            }

            // Step 2: Native Win32 OpenFileName Fallback if needed
            if (string.IsNullOrEmpty(pickedContent) && string.IsNullOrEmpty(pickedFilePath))
            {
                var desktopPath = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
                var ofn = new OpenFileName
                {
                    lStructSize = Marshal.SizeOf<OpenFileName>(),
                    lpstrFilter = "Text Documents (*.txt)\0*.txt;*.text\0All Files (*.*)\0*.*\0\0",
                    lpstrFile = new string(new char[260]),
                    nMaxFile = 260,
                    lpstrInitialDir = desktopPath,
                    lpstrTitle = "Select Patient Medical Report (.txt)",
                    Flags = 0x00080000 | 0x00001000 | 0x00000800 | 0x00000008 // OFN_EXPLORER | OFN_FILEMUSTEXIST | OFN_PATHMUSTEXIST | OFN_NOCHANGEDIR
                };

                if (App.MainWindowInstance != null)
                {
                    ofn.hwndOwner = WinRT.Interop.WindowNative.GetWindowHandle(App.MainWindowInstance);
                }

                if (GetOpenFileName(ref ofn))
                {
                    pickedFilePath = ofn.lpstrFile?.TrimEnd('\0');
                    if (!string.IsNullOrEmpty(pickedFilePath) && File.Exists(pickedFilePath))
                    {
                        pickedFileName = Path.GetFileName(pickedFilePath);
                        var fi = new FileInfo(pickedFilePath);
                        pickedSize = fi.Length;
                        pickedContent = await File.ReadAllTextAsync(pickedFilePath);
                    }
                }
            }

            if (string.IsNullOrEmpty(pickedContent) || string.IsNullOrEmpty(pickedFileName))
            {
                return;
            }

            string cleanTitle = Path.GetFileNameWithoutExtension(pickedFileName).Replace('_', ' ').Replace('-', ' ');
            if (string.IsNullOrWhiteSpace(cleanTitle)) cleanTitle = "Uploaded Medical Report";

            // Persist to backend API storage for current patient
            string reportId = Guid.NewGuid().ToString();
            try
            {
                var docService = App.Services?.GetService<IDocumentClientService>();
                if (docService != null && !string.IsNullOrEmpty(pickedFilePath))
                {
                    var uploadedDoc = await docService.UploadDocumentAsync(
                        pickedFilePath,
                        category: "ClinicalNotes",
                        description: cleanTitle,
                        tags: "patient-report",
                        patientId: _currentPatient?.Id);
                    if (uploadedDoc != null)
                    {
                        reportId = uploadedDoc.Id.ToString();
                    }
                }
            }
            catch (Exception docEx)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to upload document to backend API: {docEx.Message}");
            }

            // Persist to local app storage for current patient MRN
            string mrn = _currentPatient?.Mrn ?? "UNKNOWN";
            string safeMrn = string.Concat(mrn.Split(Path.GetInvalidFileNameChars()));
            var storageDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AxioVital", "MedicalReports", safeMrn);
            Directory.CreateDirectory(storageDir);
            var destPath = Path.Combine(storageDir, pickedFileName);
            await File.WriteAllTextAsync(destPath, pickedContent);




            string summarySnippet = ExtractSummarySnippet(pickedContent);

            var newReport = new PatientMedicalReport
            {
                Id = reportId,
                Title = cleanTitle,
                Date = DateTime.Now.ToString("MM/dd/yyyy hh:mm tt"),
                Author = "Dr. Louis P. Krenn, MD (Uploaded)",
                Category = "Uploaded Medical Report (.txt)",
                Summary = summarySnippet,
                Content = pickedContent,
                FileName = pickedFileName,
                FileSizeBytes = pickedSize,
                IsUserUploaded = true,
                PatientMrn = mrn
            };

            _currentReports.Insert(0, newReport);
            _selectedReport = newReport;

            RenderReportsList();
            DisplayReportInViewer(newReport);

            if (DocUploadInfoBar != null)
            {
                DocUploadInfoBar.Severity = InfoBarSeverity.Success;
                DocUploadInfoBar.Title = "Medical Report Uploaded";
                DocUploadInfoBar.Message = $"Successfully uploaded and attached '{pickedFileName}' ({FormatFileSize(pickedSize)}) to {(_currentPatient?.Name ?? "patient")}'s record.";
                DocUploadInfoBar.IsOpen = true;
            }
        }
        catch (Exception ex)
        {
            if (DocUploadInfoBar != null)
            {
                DocUploadInfoBar.Severity = InfoBarSeverity.Error;
                DocUploadInfoBar.Title = "Upload Failed";
                DocUploadInfoBar.Message = $"Could not upload file: {ex.Message}";
                DocUploadInfoBar.IsOpen = true;
            }
        }
    }

    private static string ExtractSummarySnippet(string content)
    {
        if (string.IsNullOrWhiteSpace(content)) return "Uploaded text document.";
        var lines = content.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                           .Select(l => l.Trim())
                           .Where(l => !string.IsNullOrEmpty(l))
                           .Take(4);
        string snippet = string.Join(" ", lines);
        if (snippet.Length > 160) snippet = snippet[..157] + "...";
        return snippet;
    }

    private static string FormatFileSize(long bytes)
    {
        if (bytes <= 0) return "0 B";
        if (bytes < 1024) return $"{bytes} B";
        if (bytes < 1024 * 1024) return $"{bytes / 1024.0:F1} KB";
        return $"{bytes / (1024.0 * 1024.0):F2} MB";
    }

    private void RenderDocumentation(List<(string Title, string Date, string Author, string Summary)> notes)
    {
        if (DocPatientBadgeText != null && _currentPatient != null)
        {
            DocPatientBadgeText.Text = $"{_currentPatient.Name} • MRN: {_currentPatient.Mrn}";
        }

        _currentReports.Clear();

        if (notes != null && notes.Count > 0)
        {
            foreach (var n in notes)
            {
                _currentReports.Add(new PatientMedicalReport
                {
                    Title = n.Title,
                    Date = n.Date,
                    Author = n.Author,
                    Category = CategorizeReportTitle(n.Title),
                    Summary = n.Summary,
                    Content = GenerateFullContentForNote(n.Title, n.Date, n.Author, n.Summary),
                    IsUserUploaded = false,
                    PatientMrn = _currentPatient?.Mrn ?? ""
                });
            }
        }
        else
        {
            var defaultReports = GenerateDefaultReportsForPatient(_currentPatient);
            _currentReports.AddRange(defaultReports);
        }

        LoadPersistentUploadedReports();
        _ = LoadRemoteDocumentsAsync();

        _selectedReport = _currentReports.FirstOrDefault();
        RenderReportsList();
        DisplayReportInViewer(_selectedReport);
    }

    private void LoadPersistentUploadedReports()
    {
        try
        {
            string mrn = _currentPatient?.Mrn ?? "UNKNOWN";
            string safeMrn = string.Concat(mrn.Split(Path.GetInvalidFileNameChars()));
            var storageDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AxioVital", "MedicalReports", safeMrn);
            if (Directory.Exists(storageDir))
            {
                var files = Directory.GetFiles(storageDir, "*.txt").OrderByDescending(f => File.GetLastWriteTime(f));
                foreach (var f in files)
                {
                    string fname = Path.GetFileName(f);
                    if (_currentReports.Any(r => r.FileName == fname)) continue;

                    string content = File.ReadAllText(f);
                    var fi = new FileInfo(f);
                    string cleanTitle = Path.GetFileNameWithoutExtension(fname).Replace('_', ' ').Replace('-', ' ');

                    _currentReports.Insert(0, new PatientMedicalReport
                    {
                        Id = Guid.NewGuid().ToString(),
                        Title = cleanTitle,
                        Date = fi.LastWriteTime.ToString("MM/dd/yyyy hh:mm tt"),
                        Author = "Dr. Louis P. Krenn, MD (Uploaded)",
                        Category = "Uploaded Medical Report (.txt)",
                        Summary = ExtractSummarySnippet(content),
                        Content = content,
                        FileName = fname,
                        FileSizeBytes = fi.Length,
                        IsUserUploaded = true,
                        PatientMrn = mrn
                    });
                }
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Failed to load persistent uploaded reports: {ex.Message}");
        }
    }

    private async Task LoadRemoteDocumentsAsync()
    {
        try
        {
            var docService = App.Services?.GetService<IDocumentClientService>();
            if (docService != null && _currentPatient?.Id != null)
            {
                var docs = await docService.GetDocumentsAsync(patientId: _currentPatient.Id);
                if (docs != null && docs.Count > 0)
                {
                    bool added = false;
                    foreach (var d in docs)
                    {
                        if (_currentReports.Any(r => r.Id == d.Id.ToString() || r.FileName == d.FileName)) continue;

                        _currentReports.Insert(0, new PatientMedicalReport
                        {
                            Id = d.Id.ToString(),
                            Title = !string.IsNullOrWhiteSpace(d.Description) ? d.Description : d.FileName,
                            Date = d.CreatedAtUtc.ToString("MM/dd/yyyy hh:mm tt"),
                            Author = !string.IsNullOrWhiteSpace(d.UploadedByName) ? d.UploadedByName : "Medical Records",
                            Category = d.Category,
                            Summary = $"Cloud document: {d.FileName} ({d.FileSizeBytes} bytes)",
                            Content = $"[Cloud Document: {d.FileName}]\nSize: {d.FileSizeBytes} bytes\nCategory: {d.Category}\nUploaded: {d.CreatedAtUtc:yyyy-MM-dd HH:mm:ss} UTC",
                            FileName = d.FileName,
                            FileSizeBytes = d.FileSizeBytes,
                            IsUserUploaded = true,
                            PatientMrn = _currentPatient?.Mrn ?? ""
                        });
                        added = true;
                    }
                    if (added)
                    {
                        RenderReportsList();
                    }
                }
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Failed to load remote documents: {ex.Message}");
        }
    }

    private void DisplayReportInViewer(PatientMedicalReport? report)
    {
        if (report == null)
        {
            if (ReportViewerContainer != null) ReportViewerContainer.Visibility = Visibility.Collapsed;
            if (ReportEmptyStatePanel != null) ReportEmptyStatePanel.Visibility = Visibility.Visible;
            return;
        }

        if (ReportViewerContainer != null) ReportViewerContainer.Visibility = Visibility.Visible;
        if (ReportEmptyStatePanel != null) ReportEmptyStatePanel.Visibility = Visibility.Collapsed;

        if (ViewerCategoryText != null) ViewerCategoryText.Text = report.Category.ToUpperInvariant();
        if (ViewerCategoryBadge != null)
        {
            if (report.IsUserUploaded)
            {
                ViewerCategoryBadge.Background = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 220, 252, 231));
                ViewerCategoryBadge.BorderBrush = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 134, 239, 172));
                if (ViewerCategoryText != null) ViewerCategoryText.Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 21, 128, 61));
            }
            else
            {
                ViewerCategoryBadge.Background = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 224, 242, 254));
                ViewerCategoryBadge.BorderBrush = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 186, 230, 253));
                if (ViewerCategoryText != null) ViewerCategoryText.Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 3, 105, 161));
            }
        }

        if (ViewerReportTitleText != null) ViewerReportTitleText.Text = report.Title;
        if (ViewerPatientMetaText != null) ViewerPatientMetaText.Text = $"{_currentPatient?.Name ?? "Patient"} ({_currentPatient?.Mrn ?? "AVX-617821"})";
        if (ViewerDateMetaText != null) ViewerDateMetaText.Text = report.Date;
        if (ViewerAuthorMetaText != null) ViewerAuthorMetaText.Text = report.Author;
        if (ViewerSourceMetaText != null)
        {
            ViewerSourceMetaText.Text = report.IsUserUploaded
                ? $"Local File: {report.FileName} ({FormatFileSize(report.FileSizeBytes)})"
                : "AxioVital Millennium Core";
        }

        if (ViewerReportContentBox != null) ViewerReportContentBox.Text = report.Content;
        if (ViewerSignatureText != null) ViewerSignatureText.Text = $"Digitally signed and certified by {report.Author}";
    }

    private void RenderReportsList()
    {
        if (DocumentationListContainer == null) return;
        DocumentationListContainer.Children.Clear();

        var query = (_searchFilter ?? string.Empty).Trim().ToLowerInvariant();
        var filtered = _currentReports.Where(r =>
        {
            if (_currentFilterCategory == "Notes" && r.IsUserUploaded) return false;
            if (_currentFilterCategory == "Uploaded" && !r.IsUserUploaded) return false;

            if (!string.IsNullOrEmpty(query))
            {
                bool matches = r.Title.ToLowerInvariant().Contains(query) ||
                               r.Author.ToLowerInvariant().Contains(query) ||
                               r.Summary.ToLowerInvariant().Contains(query) ||
                               r.Content.ToLowerInvariant().Contains(query);
                if (!matches) return false;
            }
            return true;
        }).ToList();

        if (filtered.Count == 0)
        {
            var emptyNotice = new Border
            {
                Background = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 248, 250, 252)),
                BorderBrush = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 226, 232, 240)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(4),
                Padding = new Thickness(16)
            };
            var sp = new StackPanel { Spacing = 6, HorizontalAlignment = HorizontalAlignment.Center };
            sp.Children.Add(new TextBlock { Text = "No matching reports found", FontSize = 12, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 100, 116, 139)), HorizontalAlignment = HorizontalAlignment.Center });
            sp.Children.Add(new TextBlock { Text = "Click + Upload to add a .txt report from desktop", FontSize = 11, Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 148, 163, 184)), HorizontalAlignment = HorizontalAlignment.Center });
            emptyNotice.Child = sp;
            DocumentationListContainer.Children.Add(emptyNotice);
            return;
        }

        foreach (var report in filtered)
        {
            bool isSelected = (_selectedReport != null && _selectedReport.Id == report.Id);

            var card = new Border
            {
                Background = isSelected
                    ? new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 240, 249, 255))
                    : new SolidColorBrush(Colors.White),
                BorderBrush = isSelected
                    ? new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 2, 132, 199))
                    : new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 226, 232, 240)),
                BorderThickness = new Thickness(isSelected ? 1.5 : 1),
                CornerRadius = new CornerRadius(4),
                Padding = new Thickness(10, 8, 10, 8),
                Tag = report
            };

            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(4) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var stripColor = report.IsUserUploaded
                ? Microsoft.UI.ColorHelper.FromArgb(255, 16, 185, 129)
                : Microsoft.UI.ColorHelper.FromArgb(255, 2, 132, 199);
            var strip = new Border
            {
                Background = new SolidColorBrush(stripColor),
                CornerRadius = new CornerRadius(2),
                Margin = new Thickness(0, 2, 0, 2)
            };
            Grid.SetColumn(strip, 0);
            grid.Children.Add(strip);

            var sp = new StackPanel { Spacing = 3, Margin = new Thickness(10, 0, 0, 0) };
            Grid.SetColumn(sp, 1);

            var hGrid = new Grid();
            hGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            hGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Auto) });

            var titleTb = new TextBlock
            {
                Text = report.Title,
                FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
                Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 15, 23, 42)),
                FontSize = 11.5,
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            Grid.SetColumn(titleTb, 0);
            hGrid.Children.Add(titleTb);

            var badgeBorder = new Border
            {
                Background = report.IsUserUploaded
                    ? new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 220, 252, 231))
                    : new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 224, 242, 254)),
                CornerRadius = new CornerRadius(2),
                Padding = new Thickness(5, 1, 5, 1)
            };
            var badgeTb = new TextBlock
            {
                Text = report.IsUserUploaded ? ".TXT" : "NOTE",
                FontSize = 9,
                FontWeight = Microsoft.UI.Text.FontWeights.Bold,
                Foreground = report.IsUserUploaded
                    ? new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 21, 128, 61))
                    : new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 3, 105, 161))
            };
            badgeBorder.Child = badgeTb;
            Grid.SetColumn(badgeBorder, 1);
            hGrid.Children.Add(badgeBorder);

            sp.Children.Add(hGrid);

            var metaGrid = new Grid();
            metaGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            metaGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Auto) });

            var authorTb = new TextBlock
            {
                Text = report.Author,
                FontSize = 10,
                Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 2, 132, 199)),
                FontWeight = Microsoft.UI.Text.FontWeights.Medium,
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            var dateTb = new TextBlock
            {
                Text = report.Date,
                FontSize = 9.5,
                Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 100, 116, 139))
            };
            Grid.SetColumn(authorTb, 0);
            Grid.SetColumn(dateTb, 1);
            metaGrid.Children.Add(authorTb);
            metaGrid.Children.Add(dateTb);
            sp.Children.Add(metaGrid);

            var summaryTb = new TextBlock
            {
                Text = report.Summary,
                FontSize = 10.5,
                Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 71, 85, 105)),
                TextTrimming = TextTrimming.CharacterEllipsis,
                MaxLines = 2,
                Margin = new Thickness(0, 1, 0, 0)
            };
            sp.Children.Add(summaryTb);

            grid.Children.Add(sp);
            card.Child = grid;

            card.PointerEntered += (s, e) =>
            {
                if (card.Tag is PatientMedicalReport r && (_selectedReport == null || _selectedReport.Id != r.Id))
                {
                    card.Background = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 248, 250, 252));
                }
            };
            card.PointerExited += (s, e) =>
            {
                if (card.Tag is PatientMedicalReport r && (_selectedReport == null || _selectedReport.Id != r.Id))
                {
                    card.Background = new SolidColorBrush(Colors.White);
                }
            };
            card.PointerPressed += (s, e) =>
            {
                if (card.Tag is PatientMedicalReport r)
                {
                    _selectedReport = r;
                    RenderReportsList();
                    DisplayReportInViewer(r);
                }
            };

            DocumentationListContainer.Children.Add(card);
        }
    }

    private static string CategorizeReportTitle(string title)
    {
        var t = title.ToLowerInvariant();
        if (t.Contains("operative") || t.Contains("surgery") || t.Contains("surgical")) return "Operative Report";
        if (t.Contains("consult") || t.Contains("cardiology") || t.Contains("specialist")) return "Specialist Consult";
        if (t.Contains("discharge")) return "Discharge Summary";
        if (t.Contains("admission") || t.Contains("assessment")) return "Admission Assessment";
        if (t.Contains("imaging") || t.Contains("radiology") || t.Contains("x-ray")) return "Radiology Report";
        return "Clinical Progress Note";
    }

    private string GenerateFullContentForNote(string title, string date, string author, string summary)
    {
        string patientName = _currentPatient?.Name ?? "Patient";
        string mrn = _currentPatient?.Mrn ?? "AVX-617821";
        string fin = _currentPatient?.Fin ?? "00095526415";

        return $"AXIOVITAL HEALTH SYSTEM — CLINICAL DOCUMENTATION\n" +
               $"DOCUMENT TITLE: {title.ToUpperInvariant()}\n" +
               $"PATIENT: {patientName} | MRN: {mrn} | {fin}\n" +
               $"DATE OF SERVICE: {date}\n" +
               $"AUTHOR: {author}\n" +
               $"STATUS: Authenticated & Filed in EMR Core\n\n" +
               $"CLINICAL SUMMARY:\n{summary}\n\n" +
               $"DETAILED CLINICAL EVALUATION:\n" +
               $"The patient underwent evaluation in accordance with clinical care protocols. " +
               $"All physiological monitoring parameters have been verified and documented in the electronic health record. " +
               $"Subjective findings, physical examination results, and current medication administration records remain concordant with expected clinical milestones.\n\n" +
               $"ORDERS & RECOMMENDATIONS:\n" +
               $"1. Continue active inpatient orders and routine monitoring.\n" +
               $"2. Reassess vital signs and symptom profile on scheduled nursing intervals.\n" +
               $"3. Patient education regarding current care pathway and discharge criteria completed.\n\n" +
               $"ELECTRONIC SIGNATURE:\n" +
               $"Electronically signed by: {author}\n" +
               $"Recorded at {date} | AxioVital Millennium Core Bridge";
    }

    private List<PatientMedicalReport> GenerateDefaultReportsForPatient(PatientClinicalProfile? patient)
    {
        string pName = patient?.Name ?? "James Holden";
        string mrn = patient?.Mrn ?? "AVX-617821";
        string attending = patient?.AttendingMd ?? "Dr. Robert Axio, MD";

        return new List<PatientMedicalReport>
        {
            new PatientMedicalReport
            {
                Title = "Inpatient Admission Clinical Assessment",
                Date = "Today 08:30 AM",
                Author = attending,
                Category = "Admission Assessment",
                Summary = "Comprehensive inpatient admission evaluation. Vitals stable, afebrile, acute recovery plan active.",
                Content = $"AXIOVITAL HEALTH SYSTEM — CLINICAL DOCUMENTATION\n" +
                          $"INPATIENT ADMISSION & CLINICAL ASSESSMENT\n" +
                          $"PATIENT: {pName} | MRN: {mrn}\n" +
                          $"DATE OF ADMISSION: Today 08:30 AM\n" +
                          $"ATTENDING PHYSICIAN: {attending}\n" +
                          $"DEPARTMENT: General Medicine / Inpatient Surgical Unit\n\n" +
                          $"SUBJECTIVE:\n" +
                          $"Patient {pName} presents alert, oriented x4, admitted for scheduled inpatient observation and post-procedural monitoring. " +
                          $"Denies acute distress, shortness of breath, or palpitations. Pain score 2/10 managed effectively on prescribed oral analgesics.\n\n" +
                          $"OBJECTIVE:\n" +
                          $"- Blood Pressure: 124/80 mmHg\n" +
                          $"- Heart Rate: 72 bpm, regular sinus rhythm\n" +
                          $"- Respiratory Rate: 16 bpm, unlabored\n" +
                          $"- Temperature: 36.8 deg C (oral)\n" +
                          $"- SpO2: 99% on room air\n" +
                          $"- Physical Exam: Well-developed, well-nourished. Lungs clear to auscultation bilaterally. Heart S1/S2 normal without murmurs. Abdomen soft, non-tender.\n\n" +
                          $"ASSESSMENT & DIAGNOSTIC IMPRESSION:\n" +
                          $"1. Acute clinical evaluation — Stable inpatient status.\n" +
                          $"2. Baseline laboratory panels verified within reference range.\n" +
                          $"3. Inpatient safety and fall prevention protocols verified.\n\n" +
                          $"PLAN & DIRECTIVES:\n" +
                          $"1. Routine vital signs monitoring Q4H.\n" +
                          $"2. Advance diet to regular as tolerated.\n" +
                          $"3. Interdisciplinary care team rounds at 10:00 AM.\n" +
                          $"4. Anticipated discharge planning initiated.\n\n" +
                          $"ELECTRONIC SIGNATURE:\n" +
                          $"Signed electronically by: {attending}\n" +
                          $"AxioVital Clinical Workstation • Verified EMR Record",
                IsUserUploaded = false,
                PatientMrn = mrn
            },
            new PatientMedicalReport
            {
                Title = "Post-Operative Progress & Recovery Note",
                Date = "Yesterday 03:15 PM",
                Author = "Dr. Sarah Miller, MD",
                Category = "Clinical Progress Note",
                Summary = "Post-operative Day 1. Surgical site clean, dry, intact. Pain well controlled. Ambulating with assistance.",
                Content = $"AXIOVITAL HEALTH SYSTEM — CLINICAL DOCUMENTATION\n" +
                          $"POST-OPERATIVE PROGRESS & CLINICAL ROUNDS NOTE\n" +
                          $"PATIENT: {pName} | MRN: {mrn}\n" +
                          $"DATE: Yesterday 03:15 PM\n" +
                          $"STAFF SURGEON: Dr. Sarah Miller, MD\n\n" +
                          $"CLINICAL STATUS:\n" +
                          $"Post-operative Day 1. Patient is resting comfortably in room. " +
                          $"Reports pain score 2/10 on oral analgesics. Tolerating liquids and light diet without nausea or emesis.\n\n" +
                          $"SURGICAL SITE EVALUATION:\n" +
                          $"Incision site clean, dry, and intact with sterile dressings in place. No erythema, purulent drainage, or edema noted.\n\n" +
                          $"INTERVENTIONS & MEDICATIONS:\n" +
                          $"- Discontinue IV maintenance infusion; encourage oral fluids.\n" +
                          $"- DVT prophylaxis active and administered on schedule.\n" +
                          $"- Physical therapy evaluation completed: cleared for independent room ambulation.\n\n" +
                          $"DISCHARGE PROGNOSIS:\n" +
                          $"Patient meeting all post-operative milestones. Discharge anticipated within 24 to 48 hours.\n\n" +
                          $"ELECTRONIC SIGNATURE:\n" +
                          $"Signed electronically by: Dr. Sarah Miller, MD\n" +
                          $"AxioVital Clinical Workstation",
                IsUserUploaded = false,
                PatientMrn = mrn
            },
            new PatientMedicalReport
            {
                Title = "Diagnostic Radiology & Imaging Summary",
                Date = "10/24/2026 11:00 AM",
                Author = "Dr. Alan Reed, MD (Diagnostic Radiology)",
                Category = "Radiology Report",
                Summary = "PA and lateral chest radiograph demonstrates clear lung parenchyma without focal consolidation or pneumothorax.",
                Content = $"AXIOVITAL HEALTH SYSTEM — DEPARTMENT OF RADIOLOGY\n" +
                          $"DIAGNOSTIC IMAGING REPORT: CHEST RADIOGRAPH (PA & LATERAL)\n" +
                          $"PATIENT: {pName} | MRN: {mrn}\n" +
                          $"EXAMINATION DATE: 10/24/2026 11:00 AM\n" +
                          $"ACCESSION #: RAD-2026-90412\n" +
                          $"REPORTING RADIOLOGIST: Dr. Alan Reed, MD\n\n" +
                          $"CLINICAL INDICATION:\n" +
                          $"Baseline cardiopulmonary screening prior to inpatient clinical clearance.\n\n" +
                          $"FINDINGS:\n" +
                          $"- Lungs: Clear bilaterally. No focal air space consolidation, pneumothorax, or large pleural effusion.\n" +
                          $"- Heart & Mediastinum: Cardiothoracic ratio is normal. Mediastinal contours and hila are unremarkable.\n" +
                          $"- Osseous Structures: No acute fracture or osseous lesion identified.\n" +
                          $"- Visualized Soft Tissues: Unremarkable.\n\n" +
                          $"IMPRESSION:\n" +
                          $"1. Normal radiologic chest examination.\n" +
                          $"2. No acute cardiopulmonary disease.\n\n" +
                          $"ELECTRONIC SIGNATURE:\n" +
                          $"Digitally authenticated by Dr. Alan Reed, MD\n" +
                          $"AxioVital Diagnostic Imaging Network",
                IsUserUploaded = false,
                PatientMrn = mrn
            }
        };
    }

    private void RenderAllergies(List<(string Allergen, string Reaction, string Severity, string Type)> allergies)
    {
        if (AllergiesListContainer == null) return;
        AllergiesListContainer.Children.Clear();

        foreach (var a in allergies)
        {
            var card = new Border
            {
                Background = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 254, 242, 242)),
                BorderBrush = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 254, 202, 202)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(4),
                Padding = new Thickness(12, 8, 12, 8)
            };

            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(140) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(90) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(80) });

            var nameTb = new TextBlock { Text = a.Allergen, FontWeight = Microsoft.UI.Text.FontWeights.Bold, Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 185, 28, 28)), FontSize = 11.5, VerticalAlignment = VerticalAlignment.Center };
            var reactTb = new TextBlock { Text = a.Reaction, Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 51, 65, 85)), FontSize = 11, VerticalAlignment = VerticalAlignment.Center };
            var sevTb = new TextBlock { Text = a.Severity, Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 220, 38, 38)), FontSize = 10.5, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center };
            var typeTb = new TextBlock { Text = a.Type, Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 100, 116, 139)), FontSize = 10.5, VerticalAlignment = VerticalAlignment.Center };

            Grid.SetColumn(nameTb, 0);
            Grid.SetColumn(reactTb, 1);
            Grid.SetColumn(sevTb, 2);
            Grid.SetColumn(typeTb, 3);

            grid.Children.Add(nameTb);
            grid.Children.Add(reactTb);
            grid.Children.Add(sevTb);
            grid.Children.Add(typeTb);

            card.Child = grid;
            AllergiesListContainer.Children.Add(card);
        }
    }

    private void RenderDiagnoses(List<(string Code, string Description, string Type, string OnsetDate, string Status)> diagnoses)
    {
        if (DiagnosesListContainer == null) return;
        DiagnosesListContainer.Children.Clear();

        foreach (var d in diagnoses)
        {
            var card = new Border
            {
                Background = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 248, 250, 252)),
                BorderBrush = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 226, 232, 240)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(4),
                Padding = new Thickness(12, 8, 12, 8)
            };

            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(80) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(90) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(90) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(70) });

            var codeTb = new TextBlock { Text = d.Code, FontWeight = Microsoft.UI.Text.FontWeights.Bold, Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 2, 132, 199)), FontSize = 11, VerticalAlignment = VerticalAlignment.Center };
            var descTb = new TextBlock { Text = d.Description, Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 15, 23, 42)), FontSize = 11, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center };
            var typeTb = new TextBlock { Text = d.Type, Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 100, 116, 139)), FontSize = 10.5, VerticalAlignment = VerticalAlignment.Center };
            var dateTb = new TextBlock { Text = d.OnsetDate, Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 100, 116, 139)), FontSize = 10.5, VerticalAlignment = VerticalAlignment.Center };
            var statusTb = new TextBlock { Text = d.Status, Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 16, 185, 129)), FontSize = 10.5, FontWeight = Microsoft.UI.Text.FontWeights.Bold, VerticalAlignment = VerticalAlignment.Center };

            Grid.SetColumn(codeTb, 0);
            Grid.SetColumn(descTb, 1);
            Grid.SetColumn(typeTb, 2);
            Grid.SetColumn(dateTb, 3);
            Grid.SetColumn(statusTb, 4);

            grid.Children.Add(codeTb);
            grid.Children.Add(descTb);
            grid.Children.Add(typeTb);
            grid.Children.Add(dateTb);
            grid.Children.Add(statusTb);

            card.Child = grid;
            DiagnosesListContainer.Children.Add(card);
        }
    }

    private void RenderMedications(List<(string MedName, string Dose, string Route, string Frequency, string Status)> meds)
    {
        if (MedicationsListContainer == null) return;
        MedicationsListContainer.Children.Clear();

        foreach (var m in meds)
        {
            var card = new Border
            {
                Background = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 248, 250, 252)),
                BorderBrush = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 226, 232, 240)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(4),
                Padding = new Thickness(12, 8, 12, 8)
            };

            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(160) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(70) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(110) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(140) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(70) });

            var nameTb = new TextBlock { Text = m.MedName, FontWeight = Microsoft.UI.Text.FontWeights.Bold, Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 15, 23, 42)), FontSize = 11, VerticalAlignment = VerticalAlignment.Center };
            var doseTb = new TextBlock { Text = m.Dose, Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 51, 65, 85)), FontSize = 11, VerticalAlignment = VerticalAlignment.Center };
            var routeTb = new TextBlock { Text = m.Route, Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 100, 116, 139)), FontSize = 10.5, VerticalAlignment = VerticalAlignment.Center };
            var freqTb = new TextBlock { Text = m.Frequency, Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 71, 85, 105)), FontSize = 10.5, VerticalAlignment = VerticalAlignment.Center };
            var statTb = new TextBlock { Text = m.Status, Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 16, 185, 129)), FontSize = 10.5, FontWeight = Microsoft.UI.Text.FontWeights.Bold, VerticalAlignment = VerticalAlignment.Center };

            Grid.SetColumn(nameTb, 0);
            Grid.SetColumn(doseTb, 1);
            Grid.SetColumn(routeTb, 2);
            Grid.SetColumn(freqTb, 3);
            Grid.SetColumn(statTb, 4);

            grid.Children.Add(nameTb);
            grid.Children.Add(doseTb);
            grid.Children.Add(routeTb);
            grid.Children.Add(freqTb);
            grid.Children.Add(statTb);

            card.Child = grid;
            MedicationsListContainer.Children.Add(card);
        }
    }

    private void RenderInsurance((string Provider, string PolicyNo, string GroupNo, string Guarantor, string PlanType) ins)
    {
        if (InsuranceDetailsContainer == null) return;
        InsuranceDetailsContainer.Children.Clear();

        var card = new Border
        {
            Background = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 248, 250, 252)),
            BorderBrush = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 226, 232, 240)),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(4),
            Padding = new Thickness(16, 12, 16, 12)
        };

        var stack = new StackPanel { Spacing = 8 };
        stack.Children.Add(new TextBlock { Text = $"Primary Carrier: {ins.Provider}", FontSize = 13, FontWeight = Microsoft.UI.Text.FontWeights.Bold, Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 15, 23, 42)) });
        stack.Children.Add(new TextBlock { Text = $"Policy / Member ID: {ins.PolicyNo}", FontSize = 11, Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 51, 65, 85)) });
        stack.Children.Add(new TextBlock { Text = $"Group Number: {ins.GroupNo}", FontSize = 11, Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 51, 65, 85)) });
        stack.Children.Add(new TextBlock { Text = $"Guarantor / Subscriber: {ins.Guarantor}", FontSize = 11, Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 51, 65, 85)) });
        stack.Children.Add(new TextBlock { Text = $"Coverage Type: {ins.PlanType}", FontSize = 11, Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 51, 65, 85)) });

        card.Child = stack;
        InsuranceDetailsContainer.Children.Add(card);
    }

    public void SelectSection(string sectionName)
    {
        switch (sectionName.ToLowerInvariant())
        {
            case "carenet":
            case "carenet nurse patient summary":
            case "carenet_nurse_patient_summary":
            case "op_note_prod_edge":
            case "opnote":
            case "op note":
            case "op note - prod - edge":
            case "clin_op_note_prod_edge":
                HighlightNav(NavCarenetNurseSummaryBorder, NavCarenetNurseSummaryBar, NavCarenetNurseSummaryText);
                if (OpNoteProdEdgePanel != null) OpNoteProdEdgePanel.Visibility = Visibility.Visible;
                break;
            case "mar":
                HighlightNav(NavMarBorder, NavMarBar, NavMarText);
                if (MarSummaryPanel != null) MarSummaryPanel.Visibility = Visibility.Visible;
                break;
            case "interactive_view":
            case "interactiveview":
            case "interactive view and i&o":
            case "interactive view and io":
            case "clin_interactive_view":
                HighlightNav(NavInteractiveViewBorder, NavInteractiveViewBar, NavInteractiveViewText);
                if (InteractiveViewPanel != null) InteractiveViewPanel.Visibility = Visibility.Visible;
                break;
            case "activities and interventions":
            case "activities":
            case "activities_interventions":
            case "workflowview_edge":
            case "workflowview":
                HighlightNav(NavActivitiesInterventionsBorder, NavActivitiesInterventionsBar, NavActivitiesInterventionsText);
                if (WorkflowViewEdgePanel != null) WorkflowViewEdgePanel.Visibility = Visibility.Visible;
                break;
            case "orders":
            case "clin_orders":
                HighlightNav(NavOrdersBorder, NavOrdersBar, NavOrdersText);
                if (OrdersPanel != null) OrdersPanel.Visibility = Visibility.Visible;
                break;
            case "medication_list":
            case "medications":
            case "clin_medication_list":
                HighlightNav(NavMedicationBorder, NavMedicationBar, NavMedicationText);
                if (MedicationsPanel != null) MedicationsPanel.Visibility = Visibility.Visible;
                OpenMedicationPopup();
                break;
            case "notes":
            case "provider_view":
            case "providerview":
            case "clin_provider_view":
                HighlightNav(NavNotesBorder, NavNotesBar, NavNotesText);
                if (ProviderViewPanel != null) ProviderViewPanel.Visibility = Visibility.Visible;
                break;
            case "diagnoses":
            case "diagnosis & problems":
            case "diagnoses and problems":
            case "clin_diagnoses":
                HighlightNav(NavDiagnosesBorder, NavDiagnosesBar, NavDiagnosesText);
                if (DiagnosesPanel != null) DiagnosesPanel.Visibility = Visibility.Visible;
                break;
            case "allergies":
            case "clin_allergies":
                HighlightNav(NavAllergiesBorder, NavAllergiesBar, NavAllergiesText);
                if (AllergiesPanel != null) AllergiesPanel.Visibility = Visibility.Visible;
                break;
            case "histories":
            case "clin_histories":
                HighlightNav(NavHistoriesBorder, NavHistoriesBar, NavHistoriesText);
                if (HistoriesChartPanel != null) HistoriesChartPanel.Visibility = Visibility.Visible;
                break;
            case "results_review":
            case "resultsreview":
            case "clin_results_review":
                HighlightNav(NavResultsReviewBorder, NavResultsReviewBar, NavResultsReviewText);
                if (ResultsReviewPanel != null) ResultsReviewPanel.Visibility = Visibility.Visible;
                break;
            case "documentation":
            case "doc":
            case "clin_documentation":
                HighlightNav(NavDocBorder, NavDocBar, NavDocText);
                if (DocumentationPanel != null)
                {
                    DocumentationPanel.Visibility = Visibility.Visible;
                    if (_selectedReport != null)
                    {
                        DisplayReportInViewer(_selectedReport);
                    }
                }
                break;
            case "form_browser":
            case "formbrowser":
            case "clin_form_browser":
                HighlightNav(NavFormBrowserBorder, NavFormBrowserBar, NavFormBrowserText);
                if (FormBrowserPanel != null) FormBrowserPanel.Visibility = Visibility.Visible;
                break;
            case "growth_chart":
            case "growthchart":
            case "clin_growth_chart":
                HighlightNav(NavGrowthChartBorder, NavGrowthChartBar, NavGrowthChartText);
                if (GrowthChartPanel != null) GrowthChartPanel.Visibility = Visibility.Visible;
                break;
            case "interdisciplinary rounding summary":
            case "rounding summary":
            case "rounding":
                HighlightNav(NavRoundingSummaryBorder, NavRoundingSummaryBar, NavRoundingSummaryText);
                if (RoundingSummaryPanel != null) RoundingSummaryPanel.Visibility = Visibility.Visible;
                break;
            case "mar_summary":
            case "marsummary":
            case "clin_mar_summary":
                HighlightNav(NavMarSummaryBorder, NavMarSummaryBar, NavMarSummaryText);
                if (MarSummaryPanel != null) MarSummaryPanel.Visibility = Visibility.Visible;
                break;
            case "patient information":
            case "patient_info":
            case "patientinfo":
            case "insurance":
            case "clin_patient_info":
                HighlightNav(NavPatientInfoBorder, NavPatientInfoBar, NavPatientInfoText);
                if (InsurancePanel != null) InsurancePanel.Visibility = Visibility.Visible;
                break;
            case "plan of care summary":
            case "plan of care":
            case "plan_of_care":
                HighlightNav(NavPlanOfCareBorder, NavPlanOfCareBar, NavPlanOfCareText);
                if (PlanOfCarePanel != null) PlanOfCarePanel.Visibility = Visibility.Visible;
                break;
            case "reference":
                HighlightNav(NavReferenceBorder, NavReferenceBar, NavReferenceText);
                if (ReferencePanel != null) ReferencePanel.Visibility = Visibility.Visible;
                break;
            case "irf summary":
            case "irf":
                HighlightNav(NavIrfSummaryBorder, NavIrfSummaryBar, NavIrfSummaryText);
                if (IrfSummaryPanel != null) IrfSummaryPanel.Visibility = Visibility.Visible;
                break;
            case "inpatient summary":
            case "inpatient":
                HighlightNav(NavInpatientSummaryBorder, NavInpatientSummaryBar, NavInpatientSummaryText);
                if (InpatientSummaryPanel != null) InpatientSummaryPanel.Visibility = Visibility.Visible;
                break;
            case "historical viewer":
            case "outside_records":
            case "outsiderecords":
            case "clin_outside_records":
                HighlightNav(NavHistoricalViewerBorder, NavHistoricalViewerBar, NavHistoricalViewerText);
                if (OutsideRecordsPanel != null) OutsideRecordsPanel.Visibility = Visibility.Visible;
                break;
            default:
                HighlightNav(NavCarenetNurseSummaryBorder, NavCarenetNurseSummaryBar, NavCarenetNurseSummaryText);
                if (OpNoteProdEdgePanel != null) OpNoteProdEdgePanel.Visibility = Visibility.Visible;
                break;
        }
    }

    // Sidebar navigation switches
    private void ResetSidebarHighlights()
    {
        var transparent = new SolidColorBrush(Colors.Transparent);

        // Reset borders
        if (NavMarBorder != null) NavMarBorder.Background = transparent;
        if (NavCarenetNurseSummaryBorder != null) NavCarenetNurseSummaryBorder.Background = transparent;
        if (NavInteractiveViewBorder != null) NavInteractiveViewBorder.Background = transparent;
        if (NavActivitiesInterventionsBorder != null) NavActivitiesInterventionsBorder.Background = transparent;
        if (NavOrdersBorder != null) NavOrdersBorder.Background = transparent;
        if (NavMedicationBorder != null) NavMedicationBorder.Background = transparent;
        if (NavNotesBorder != null) NavNotesBorder.Background = transparent;
        if (NavDiagnosesBorder != null) NavDiagnosesBorder.Background = transparent;
        if (NavAllergiesBorder != null) NavAllergiesBorder.Background = transparent;
        if (NavHistoriesBorder != null) NavHistoriesBorder.Background = transparent;
        if (NavResultsReviewBorder != null) NavResultsReviewBorder.Background = transparent;
        if (NavDocBorder != null) NavDocBorder.Background = transparent;
        if (NavFormBrowserBorder != null) NavFormBrowserBorder.Background = transparent;
        if (NavGrowthChartBorder != null) NavGrowthChartBorder.Background = transparent;
        if (NavRoundingSummaryBorder != null) NavRoundingSummaryBorder.Background = transparent;
        if (NavMarSummaryBorder != null) NavMarSummaryBorder.Background = transparent;
        if (NavPatientInfoBorder != null) NavPatientInfoBorder.Background = transparent;
        if (NavPlanOfCareBorder != null) NavPlanOfCareBorder.Background = transparent;
        if (NavReferenceBorder != null) NavReferenceBorder.Background = transparent;
        if (NavIrfSummaryBorder != null) NavIrfSummaryBorder.Background = transparent;
        if (NavInpatientSummaryBorder != null) NavInpatientSummaryBorder.Background = transparent;
        if (NavHistoricalViewerBorder != null) NavHistoricalViewerBorder.Background = transparent;

        // Reset cyan accent bars
        if (NavMarBar != null) NavMarBar.Background = transparent;
        if (NavCarenetNurseSummaryBar != null) NavCarenetNurseSummaryBar.Background = transparent;
        if (NavInteractiveViewBar != null) NavInteractiveViewBar.Background = transparent;
        if (NavActivitiesInterventionsBar != null) NavActivitiesInterventionsBar.Background = transparent;
        if (NavOrdersBar != null) NavOrdersBar.Background = transparent;
        if (NavMedicationBar != null) NavMedicationBar.Background = transparent;
        if (NavNotesBar != null) NavNotesBar.Background = transparent;
        if (NavDiagnosesBar != null) NavDiagnosesBar.Background = transparent;
        if (NavAllergiesBar != null) NavAllergiesBar.Background = transparent;
        if (NavHistoriesBar != null) NavHistoriesBar.Background = transparent;
        if (NavResultsReviewBar != null) NavResultsReviewBar.Background = transparent;
        if (NavDocBar != null) NavDocBar.Background = transparent;
        if (NavFormBrowserBar != null) NavFormBrowserBar.Background = transparent;
        if (NavGrowthChartBar != null) NavGrowthChartBar.Background = transparent;
        if (NavRoundingSummaryBar != null) NavRoundingSummaryBar.Background = transparent;
        if (NavMarSummaryBar != null) NavMarSummaryBar.Background = transparent;
        if (NavPatientInfoBar != null) NavPatientInfoBar.Background = transparent;
        if (NavPlanOfCareBar != null) NavPlanOfCareBar.Background = transparent;
        if (NavReferenceBar != null) NavReferenceBar.Background = transparent;
        if (NavIrfSummaryBar != null) NavIrfSummaryBar.Background = transparent;
        if (NavInpatientSummaryBar != null) NavInpatientSummaryBar.Background = transparent;
        if (NavHistoricalViewerBar != null) NavHistoricalViewerBar.Background = transparent;

        // Reset text weights
        if (NavMarText != null) NavMarText.FontWeight = Microsoft.UI.Text.FontWeights.Normal;
        if (NavCarenetNurseSummaryText != null) NavCarenetNurseSummaryText.FontWeight = Microsoft.UI.Text.FontWeights.Normal;
        if (NavInteractiveViewText != null) NavInteractiveViewText.FontWeight = Microsoft.UI.Text.FontWeights.Normal;
        if (NavActivitiesInterventionsText != null) NavActivitiesInterventionsText.FontWeight = Microsoft.UI.Text.FontWeights.Normal;
        if (NavOrdersText != null) NavOrdersText.FontWeight = Microsoft.UI.Text.FontWeights.Normal;
        if (NavMedicationText != null) NavMedicationText.FontWeight = Microsoft.UI.Text.FontWeights.Normal;
        if (NavNotesText != null) NavNotesText.FontWeight = Microsoft.UI.Text.FontWeights.Normal;
        if (NavDiagnosesText != null) NavDiagnosesText.FontWeight = Microsoft.UI.Text.FontWeights.Normal;
        if (NavAllergiesText != null) NavAllergiesText.FontWeight = Microsoft.UI.Text.FontWeights.Normal;
        if (NavHistoriesText != null) NavHistoriesText.FontWeight = Microsoft.UI.Text.FontWeights.Normal;
        if (NavResultsReviewText != null) NavResultsReviewText.FontWeight = Microsoft.UI.Text.FontWeights.Normal;
        if (NavDocText != null) NavDocText.FontWeight = Microsoft.UI.Text.FontWeights.Normal;
        if (NavFormBrowserText != null) NavFormBrowserText.FontWeight = Microsoft.UI.Text.FontWeights.Normal;
        if (NavGrowthChartText != null) NavGrowthChartText.FontWeight = Microsoft.UI.Text.FontWeights.Normal;
        if (NavRoundingSummaryText != null) NavRoundingSummaryText.FontWeight = Microsoft.UI.Text.FontWeights.Normal;
        if (NavMarSummaryText != null) NavMarSummaryText.FontWeight = Microsoft.UI.Text.FontWeights.Normal;
        if (NavPatientInfoText != null) NavPatientInfoText.FontWeight = Microsoft.UI.Text.FontWeights.Normal;
        if (NavPlanOfCareText != null) NavPlanOfCareText.FontWeight = Microsoft.UI.Text.FontWeights.Normal;
        if (NavReferenceText != null) NavReferenceText.FontWeight = Microsoft.UI.Text.FontWeights.Normal;
        if (NavIrfSummaryText != null) NavIrfSummaryText.FontWeight = Microsoft.UI.Text.FontWeights.Normal;
        if (NavInpatientSummaryText != null) NavInpatientSummaryText.FontWeight = Microsoft.UI.Text.FontWeights.Normal;
        if (NavHistoricalViewerText != null) NavHistoricalViewerText.FontWeight = Microsoft.UI.Text.FontWeights.Normal;

        // Collapse all content panels
        if (OpNoteProdEdgePanel != null) OpNoteProdEdgePanel.Visibility = Visibility.Collapsed;
        if (ProviderViewPanel != null) ProviderViewPanel.Visibility = Visibility.Collapsed;
        if (ResultsReviewPanel != null) ResultsReviewPanel.Visibility = Visibility.Collapsed;
        if (OrdersPanel != null) OrdersPanel.Visibility = Visibility.Collapsed;
        if (DocumentationPanel != null) DocumentationPanel.Visibility = Visibility.Collapsed;
        if (OutsideRecordsPanel != null) OutsideRecordsPanel.Visibility = Visibility.Collapsed;
        if (AllergiesPanel != null) AllergiesPanel.Visibility = Visibility.Collapsed;
        if (ClinicalMediaPanel != null) ClinicalMediaPanel.Visibility = Visibility.Collapsed;
        if (DiagnosesPanel != null) DiagnosesPanel.Visibility = Visibility.Collapsed;
        if (FormBrowserPanel != null) FormBrowserPanel.Visibility = Visibility.Collapsed;
        if (GrowthChartPanel != null) GrowthChartPanel.Visibility = Visibility.Collapsed;
        if (InsurancePanel != null) InsurancePanel.Visibility = Visibility.Collapsed;
        if (HistoriesChartPanel != null) HistoriesChartPanel.Visibility = Visibility.Collapsed;
        if (InteractiveViewPanel != null) InteractiveViewPanel.Visibility = Visibility.Collapsed;
        if (MarSummaryPanel != null) MarSummaryPanel.Visibility = Visibility.Collapsed;
        if (MedicationsPanel != null) MedicationsPanel.Visibility = Visibility.Collapsed;
        if (RecommendationsPanel != null) RecommendationsPanel.Visibility = Visibility.Collapsed;
        if (SmartAppValidatorPanel != null) SmartAppValidatorPanel.Visibility = Visibility.Collapsed;
        if (WorkflowViewEdgePanel != null) WorkflowViewEdgePanel.Visibility = Visibility.Collapsed;
        if (RoundingSummaryPanel != null) RoundingSummaryPanel.Visibility = Visibility.Collapsed;
        if (PlanOfCarePanel != null) PlanOfCarePanel.Visibility = Visibility.Collapsed;
        if (ReferencePanel != null) ReferencePanel.Visibility = Visibility.Collapsed;
        if (IrfSummaryPanel != null) IrfSummaryPanel.Visibility = Visibility.Collapsed;
        if (InpatientSummaryPanel != null) InpatientSummaryPanel.Visibility = Visibility.Collapsed;
    }

    private void HighlightNav(Border border, Border bar, TextBlock text)
    {
        ResetSidebarHighlights();
        _activeNavBorder = border;
        border.Background = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 0, 92, 138)); // #005C8A
        bar.Background = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 0, 162, 237));      // #00A2ED Cyan
        text.FontWeight = Microsoft.UI.Text.FontWeights.SemiBold;
        // Auto-collapse if user unpinned the menu
        if (!_isMenuPinned && _isMenuExpanded)
        {
            CollapseMenu();
        }
    }

    // 1. MAR
    private void OnNavMarPressed(object sender, PointerRoutedEventArgs e)
    {
        HighlightNav(NavMarBorder, NavMarBar, NavMarText);
        if (MarSummaryPanel != null) MarSummaryPanel.Visibility = Visibility.Visible;
    }

    // 2. Carenet Nurse Patient Summary (Default active view)
    private void OnNavCarenetNurseSummaryPressed(object sender, PointerRoutedEventArgs e)
    {
        HighlightNav(NavCarenetNurseSummaryBorder, NavCarenetNurseSummaryBar, NavCarenetNurseSummaryText);
        if (OpNoteProdEdgePanel != null) OpNoteProdEdgePanel.Visibility = Visibility.Visible;
    }

    // 3. Interactive View and I&O
    private void OnNavInteractiveViewPressed(object sender, PointerRoutedEventArgs e)
    {
        HighlightNav(NavInteractiveViewBorder, NavInteractiveViewBar, NavInteractiveViewText);
        if (InteractiveViewPanel != null) InteractiveViewPanel.Visibility = Visibility.Visible;
    }

    // 4. Activities and Interventions
    private void OnNavActivitiesInterventionsPressed(object sender, PointerRoutedEventArgs e)
    {
        HighlightNav(NavActivitiesInterventionsBorder, NavActivitiesInterventionsBar, NavActivitiesInterventionsText);
        if (WorkflowViewEdgePanel != null) WorkflowViewEdgePanel.Visibility = Visibility.Visible;
    }

    // 5. Orders (+ Add)
    private void OnNavOrdersPressed(object sender, PointerRoutedEventArgs e)
    {
        HighlightNav(NavOrdersBorder, NavOrdersBar, NavOrdersText);
        if (OrdersPanel != null) OrdersPanel.Visibility = Visibility.Visible;
    }

    private void OnNavOrdersAddPressed(object sender, PointerRoutedEventArgs e)
    {
        e.Handled = true;
        HighlightNav(NavOrdersBorder, NavOrdersBar, NavOrdersText);
        if (OrdersPanel != null) OrdersPanel.Visibility = Visibility.Visible;
    }

    // 6. Medication List (+ Add)
    private void OnNavMedicationPressed(object sender, PointerRoutedEventArgs e)
    {
        HighlightNav(NavMedicationBorder, NavMedicationBar, NavMedicationText);
        if (MedicationsPanel != null) MedicationsPanel.Visibility = Visibility.Visible;
        OpenMedicationPopup();
    }

    private void OnNavMedicationAddPressed(object sender, PointerRoutedEventArgs e)
    {
        e.Handled = true;
        HighlightNav(NavMedicationBorder, NavMedicationBar, NavMedicationText);
        if (MedicationsPanel != null) MedicationsPanel.Visibility = Visibility.Visible;
        OpenMedicationPopup();
    }

    public event EventHandler? MedicationListRequested;

    public void OpenMedicationPopup()
    {
        MedicationListRequested?.Invoke(this, EventArgs.Empty);
    }

    // 7. Notes
    private void OnNavNotesPressed(object sender, PointerRoutedEventArgs e)
    {
        HighlightNav(NavNotesBorder, NavNotesBar, NavNotesText);
        if (ProviderViewPanel != null) ProviderViewPanel.Visibility = Visibility.Visible;
    }

    // 8. Diagnosis & Problems
    private void OnNavDiagnosesPressed(object sender, PointerRoutedEventArgs e)
    {
        HighlightNav(NavDiagnosesBorder, NavDiagnosesBar, NavDiagnosesText);
        if (DiagnosesPanel != null) DiagnosesPanel.Visibility = Visibility.Visible;
    }

    // 9. Allergies (+ Add)
    private void OnNavAllergiesPressed(object sender, PointerRoutedEventArgs e)
    {
        HighlightNav(NavAllergiesBorder, NavAllergiesBar, NavAllergiesText);
        if (AllergiesPanel != null) AllergiesPanel.Visibility = Visibility.Visible;
    }

    private void OnNavAllergiesAddPressed(object sender, PointerRoutedEventArgs e)
    {
        e.Handled = true;
        HighlightNav(NavAllergiesBorder, NavAllergiesBar, NavAllergiesText);
        if (AllergiesPanel != null) AllergiesPanel.Visibility = Visibility.Visible;
    }

    // 10. Histories
    private void OnNavHistoriesPressed(object sender, PointerRoutedEventArgs e)
    {
        HighlightNav(NavHistoriesBorder, NavHistoriesBar, NavHistoriesText);
        if (HistoriesChartPanel != null) HistoriesChartPanel.Visibility = Visibility.Visible;
    }

    // 11. Results Review
    private void OnNavResultsReviewPressed(object sender, PointerRoutedEventArgs e)
    {
        HighlightNav(NavResultsReviewBorder, NavResultsReviewBar, NavResultsReviewText);
        if (ResultsReviewPanel != null) ResultsReviewPanel.Visibility = Visibility.Visible;
    }

    // 12. Documentation (+ Add)
    private void OnNavDocPressed(object sender, PointerRoutedEventArgs e)
    {
        HighlightNav(NavDocBorder, NavDocBar, NavDocText);
        if (DocumentationPanel != null)
        {
            DocumentationPanel.Visibility = Visibility.Visible;
            if (_selectedReport != null)
            {
                DisplayReportInViewer(_selectedReport);
            }
        }
    }

    // 13. Form Browser
    private void OnNavFormBrowserPressed(object sender, PointerRoutedEventArgs e)
    {
        HighlightNav(NavFormBrowserBorder, NavFormBrowserBar, NavFormBrowserText);
        if (FormBrowserPanel != null) FormBrowserPanel.Visibility = Visibility.Visible;
    }

    // 14. Growth Chart
    private void OnNavGrowthChartPressed(object sender, PointerRoutedEventArgs e)
    {
        HighlightNav(NavGrowthChartBorder, NavGrowthChartBar, NavGrowthChartText);
        if (GrowthChartPanel != null) GrowthChartPanel.Visibility = Visibility.Visible;
    }

    // 15. Interdisciplinary Rounding Summary
    private void OnNavRoundingSummaryPressed(object sender, PointerRoutedEventArgs e)
    {
        HighlightNav(NavRoundingSummaryBorder, NavRoundingSummaryBar, NavRoundingSummaryText);
        if (RoundingSummaryPanel != null) RoundingSummaryPanel.Visibility = Visibility.Visible;
    }

    // 16. MAR Summary
    private void OnNavMarSummaryPressed(object sender, PointerRoutedEventArgs e)
    {
        HighlightNav(NavMarSummaryBorder, NavMarSummaryBar, NavMarSummaryText);
        if (MarSummaryPanel != null) MarSummaryPanel.Visibility = Visibility.Visible;
    }

    // 17. Patient Information
    private void OnNavPatientInfoPressed(object sender, PointerRoutedEventArgs e)
    {
        HighlightNav(NavPatientInfoBorder, NavPatientInfoBar, NavPatientInfoText);
        if (InsurancePanel != null) InsurancePanel.Visibility = Visibility.Visible;
    }

    // 18. Plan of Care Summary
    private void OnNavPlanOfCarePressed(object sender, PointerRoutedEventArgs e)
    {
        HighlightNav(NavPlanOfCareBorder, NavPlanOfCareBar, NavPlanOfCareText);
        if (PlanOfCarePanel != null) PlanOfCarePanel.Visibility = Visibility.Visible;
    }

    // 19. Reference
    private void OnNavReferencePressed(object sender, PointerRoutedEventArgs e)
    {
        HighlightNav(NavReferenceBorder, NavReferenceBar, NavReferenceText);
        if (ReferencePanel != null) ReferencePanel.Visibility = Visibility.Visible;
    }

    // 20. IRF Summary
    private void OnNavIrfSummaryPressed(object sender, PointerRoutedEventArgs e)
    {
        HighlightNav(NavIrfSummaryBorder, NavIrfSummaryBar, NavIrfSummaryText);
        if (IrfSummaryPanel != null) IrfSummaryPanel.Visibility = Visibility.Visible;
    }

    // 21. Inpatient Summary
    private void OnNavInpatientSummaryPressed(object sender, PointerRoutedEventArgs e)
    {
        HighlightNav(NavInpatientSummaryBorder, NavInpatientSummaryBar, NavInpatientSummaryText);
        if (InpatientSummaryPanel != null) InpatientSummaryPanel.Visibility = Visibility.Visible;
    }

    // 22. Historical Viewer
    private void OnNavHistoricalViewerPressed(object sender, PointerRoutedEventArgs e)
    {
        HighlightNav(NavHistoricalViewerBorder, NavHistoricalViewerBar, NavHistoricalViewerText);
        if (OutsideRecordsPanel != null) OutsideRecordsPanel.Visibility = Visibility.Visible;
    }

    private void OnNavAddButtonPointerEntered(object sender, PointerRoutedEventArgs e)
    {
        if (sender is Border b)
        {
            b.Background = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(60, 255, 255, 255));
        }
    }

    private void OnNavAddButtonPointerExited(object sender, PointerRoutedEventArgs e)
    {
        if (sender is Border b)
        {
            b.Background = new SolidColorBrush(Colors.Transparent);
        }
    }

    private void OnNavPointerEntered(object sender, PointerRoutedEventArgs e)
    {
        if (sender is Border b && b != _activeNavBorder)
        {
            b.Background = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 19, 77, 116)); // #134D74
        }
    }

    private void OnNavPointerExited(object sender, PointerRoutedEventArgs e)
    {
        if (sender is Border b && b != _activeNavBorder)
        {
            b.Background = new SolidColorBrush(Colors.Transparent);
        }
    }

    private void OnPatientProfileKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key == VirtualKey.M && (Microsoft.UI.Input.InputKeyboardSource.GetKeyStateForCurrentThread(VirtualKey.Control).HasFlag(Windows.UI.Core.CoreVirtualKeyStates.Down)))
        {
            ToggleMenu();
            e.Handled = true;
        }
    }

    public void ToggleMenu()
    {
        if (_isMenuExpanded)
        {
            CollapseMenu();
        }
        else
        {
            ExpandMenu();
        }
    }

    public void CollapseMenu()
    {
        _isMenuExpanded = false;
        if (SidebarColumn != null)
        {
            SidebarColumn.Width = new GridLength(CollapsedWidth);
        }
        if (ExpandedMenuGrid != null) ExpandedMenuGrid.Visibility = Visibility.Collapsed;
        if (CollapsedRailGrid != null) CollapsedRailGrid.Visibility = Visibility.Visible;
    }

    public void ExpandMenu()
    {
        _isMenuExpanded = true;
        if (SidebarColumn != null)
        {
            SidebarColumn.Width = new GridLength(ExpandedWidth);
        }
        if (ExpandedMenuGrid != null) ExpandedMenuGrid.Visibility = Visibility.Visible;
        if (CollapsedRailGrid != null) CollapsedRailGrid.Visibility = Visibility.Collapsed;
    }

    private void OnCollapseButtonPressed(object sender, PointerRoutedEventArgs e)
    {
        CollapseMenu();
        e.Handled = true;
    }

    private void OnExpandButtonPressed(object sender, PointerRoutedEventArgs e)
    {
        ExpandMenu();
        e.Handled = true;
    }

    private void OnCollapsedRailPressed(object sender, PointerRoutedEventArgs e)
    {
        ExpandMenu();
    }

    private void OnPinButtonPressed(object sender, PointerRoutedEventArgs e)
    {
        _isMenuPinned = !_isMenuPinned;
        if (_isMenuPinned)
        {
            if (PinIcon != null)
            {
                PinIcon.Glyph = "\uE718"; // Upright Pin
                PinIcon.Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 255, 59, 105)); // Pink/Red
            }
            if (PinButton != null)
            {
                ToolTipService.SetToolTip(PinButton, "Auto-hide / Pin Menu");
            }
        }
        else
        {
            if (PinIcon != null)
            {
                PinIcon.Glyph = "\uE840"; // Angled pin
                PinIcon.Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 186, 203, 212)); // Subtle gray
            }
            if (PinButton != null)
            {
                ToolTipService.SetToolTip(PinButton, "Click to Pin Menu (Docked)");
            }
            // Auto-collapse when unpinned
            CollapseMenu();
        }
        e.Handled = true;
    }

    private void OnHeaderButtonPointerEntered(object sender, PointerRoutedEventArgs e)
    {
        if (sender is Border b)
        {
            b.Background = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 19, 77, 116));
        }
    }

    private void OnHeaderButtonPointerExited(object sender, PointerRoutedEventArgs e)
    {
        if (sender is Border b)
        {
            b.Background = new SolidColorBrush(Colors.Transparent);
        }
    }
}
