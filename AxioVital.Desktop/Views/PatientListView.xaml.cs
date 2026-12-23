using AxioVital.Desktop.Models.Contracts;
using AxioVital.Desktop.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;

namespace AxioVital.Desktop.Views;

public class PatientSelectedEventArgs : EventArgs
{
    public string PatientName { get; set; } = string.Empty;
    public PatientDto? Patient { get; set; }
}

public class PatientListItemModel : INotifyPropertyChanged
{
    public PatientDto? OriginalPatientDto { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Mrn { get; set; } = string.Empty;
    public string Fin { get; set; } = string.Empty;
    public string Age { get; set; } = string.Empty;
    public string Dob { get; set; } = string.Empty;
    public string Admitted { get; set; } = string.Empty;
    public string AdmittingPhysician { get; set; } = string.Empty;
    public string VisitReason { get; set; } = string.Empty;
    public string PrimaryCarePhysician { get; set; } = string.Empty;
    public string Category { get; set; } = "all_hospital";

    private SolidColorBrush _backgroundColorBrush = new(Colors.White);
    public SolidColorBrush BackgroundColorBrush
    {
        get => _backgroundColorBrush;
        set
        {
            if (_backgroundColorBrush != value)
            {
                _backgroundColorBrush = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(BackgroundColorBrush)));
            }
        }
    }

    public SolidColorBrush DefaultColorBrush { get; set; } = new(Colors.White);

    public event PropertyChangedEventHandler? PropertyChanged;
}

public sealed partial class PatientListView : UserControl
{
    public event EventHandler<PatientSelectedEventArgs>? PatientSelected;
    public event EventHandler? NewPatientRequested;

    public ObservableCollection<PatientDto> Patients { get; } = new();
    public ObservableCollection<PatientListItemModel> DisplayPatients { get; } = new();

    private readonly List<PatientListItemModel> _allMasterPatients = new();
    private string _activeTabTag = "all_hospital";

    private static readonly SolidColorBrush EvenRowBrush = new(Colors.White);
    private static readonly SolidColorBrush OddRowBrush = new(ColorHelper.FromArgb(255, 237, 243, 248));
    private static readonly SolidColorBrush HoverRowBrush = new(ColorHelper.FromArgb(255, 208, 228, 245));

    public PatientListView()
    {
        this.InitializeComponent();
        PatientsItemsControl.ItemsSource = DisplayPatients;
        InitializeStandardCernerPatients();
        this.Loaded += async (s, e) => await LoadPatientsAsync();
    }

    private void InitializeStandardCernerPatients()
    {
        _allMasterPatients.Clear();

        // Exact Cerner patients matching Image 1
        var baseline = new List<PatientListItemModel>
        {
            new() { Name = "TEST, ANDY", Mrn = "64000200", Fin = "1200290126", Age = "41 years", Dob = "02/26/76", Admitted = "06/14/17 15:10 CDT", AdmittingPhysician = "CERNER, CERNER", VisitReason = "test AD", PrimaryCarePhysician = "CERNER, CERNER", Category = "all_hospital" },
            new() { Name = "GENLEDGER, ORX", Mrn = "64002459", Fin = "1200290037", Age = "47 years", Dob = "06/06/70", Admitted = "06/08/17 12:18 CDT", AdmittingPhysician = "CERNER, CERNER", VisitReason = "SURGERY", PrimaryCarePhysician = "CERNER, CERNER", Category = "hospital_medicine" },
            new() { Name = "TESTLD, SIMS", Mrn = "64002387", Fin = "1200289924", Age = "25 years", Dob = "05/24/92", Admitted = "06/05/17 21:49 CDT", AdmittingPhysician = "Sims, MD, Shane Michael", VisitReason = "labor", PrimaryCarePhysician = "Sims, MD, Shane Michael", Category = "all_hospital" },
            new() { Name = "TESTLD, GNAM", Mrn = "64002384", Fin = "1200289921", Age = "25 years", Dob = "05/24/92", Admitted = "06/05/17 21:40 CDT", AdmittingPhysician = "Gnam III, MD, Edward Charles", VisitReason = "labor", PrimaryCarePhysician = "Gnam III, MD, Edward Charles", Category = "all_hospital" },
            new() { Name = "TEST, BOY OBADMIT", Mrn = "64001912", Fin = "1200289831", Age = "5 weeks", Dob = "05/11/17", Admitted = "05/11/17 08:30 CDT", AdmittingPhysician = "O'MaraTEST MD, Patrick Wright", VisitReason = "weight check", PrimaryCarePhysician = "O'MaraTEST MD, Patrick Wright", Category = "internal_medicine" },
            new() { Name = "PERIOP, FOUR", Mrn = "64002282", Fin = "1200289797", Age = "68 years", Dob = "05/09/49", Admitted = "06/01/17 09:04 CDT", AdmittingPhysician = "McCraney MD, William Owen", VisitReason = "surgery", PrimaryCarePhysician = "McCraney MD, William Owen", Category = "hospital_medicine" },
            new() { Name = "TESTPHARM, OFMEDICARE", Mrn = "64002168", Fin = "1200289559", Age = "87 years", Dob = "05/25/30", Admitted = "05/25/17 14:38 CDT", AdmittingPhysician = "Qu MD, Guangzhi A", VisitReason = "chemo", PrimaryCarePhysician = "Qu MD, Guangzhi A", Category = "dr_sanders" },
            new() { Name = "PHARMDRC, SEVENYEAR", Mrn = "64002041", Fin = "1200289309", Age = "7 years", Dob = "05/22/10", Admitted = "05/22/17 16:53 CDT", AdmittingPhysician = "Sanders MD, Michael Lawrence", VisitReason = "pain", PrimaryCarePhysician = "Sanders MD, Michael Lawrence", Category = "dr_sanders" },
            new() { Name = "PHARMDRC, SIXMONTH", Mrn = "64002040", Fin = "1200289299", Age = "7 months", Dob = "11/21/16", Admitted = "05/22/17 16:26 CDT", AdmittingPhysician = "Loper III, MD, William Eugene", VisitReason = "CROUP", PrimaryCarePhysician = "Loper III, MD, William Eugene", Category = "infectious_disease" },
            new() { Name = "PHARMDRC, THREE", Mrn = "64002037", Fin = "1200289289", Age = "3 years", Dob = "05/21/14", Admitted = "05/22/17 15:40 CDT", AdmittingPhysician = "Loper III, MD, William Eugene", VisitReason = "PNEUMONIA", PrimaryCarePhysician = "Loper III, MD, William Eugene", Category = "infectious_disease" },
            new() { Name = "PHARMDRC, HDSIXTEEN", Mrn = "64002032", Fin = "1200289280", Age = "16 years", Dob = "05/21/01", Admitted = "05/22/17 15:17 CDT", AdmittingPhysician = "Yelverton Jr, MD, Richard Leroy", VisitReason = "RLQ PAIN", PrimaryCarePhysician = "Yelverton Jr, MD, Richard Leroy", Category = "hospital_medicine" },
            new() { Name = "TEST, JAMES", Mrn = "64001683", Fin = "1200289243", Age = "39 years", Dob = "12/04/77", Admitted = "05/19/17 13:47 CDT", AdmittingPhysician = "Donelson MD, Shirley S", VisitReason = "egd", PrimaryCarePhysician = "Donelson MD, Shirley S", Category = "internal_medicine" },
            new() { Name = "TEST, MEDICAREHMO", Mrn = "64001939", Fin = "1200289241", Age = "58 years", Dob = "09/24/58", Admitted = "05/18/17 11:20 CDT", AdmittingPhysician = "Fredericks MD, Ruth Kellum", VisitReason = "Infusion", PrimaryCarePhysician = "Fredericks MD, Ruth Kellum", Category = "hospital_medicine" },
            new() { Name = "TEST, JAMES (COLONOSCOPY)", Mrn = "64001683", Fin = "1200289220", Age = "39 years", Dob = "12/04/77", Admitted = "05/17/17 09:15 CDT", AdmittingPhysician = "Donelson MD, Shirley S", VisitReason = "colonoscopy", PrimaryCarePhysician = "Sulser MD, Ralph Elwyn", Category = "internal_medicine" },
            new() { Name = "SURGERY, MEDSURGNORTH", Mrn = "64001972", Fin = "1200289195", Age = "54 years", Dob = "04/14/63", Admitted = "05/16/17 18:40 CDT", AdmittingPhysician = "Sulser MD, Ralph Elwyn", VisitReason = "pain", PrimaryCarePhysician = "Sulser MD, Ralph Elwyn", Category = "all_hospital" },
            new() { Name = "TESTRNMGR, PATONE", Mrn = "64001899", Fin = "1200289080", Age = "37 years", Dob = "05/10/80", Admitted = "05/10/17 16:54 CDT", AdmittingPhysician = "JonesTEST MD, James Spencer", VisitReason = "PNEUMONIA", PrimaryCarePhysician = "Anderson MD, Robert Kirkpatrick", Category = "infectious_disease" },
            new() { Name = "ICTEST, CAUTIFOUR DONOTUSE", Mrn = "64001851", Fin = "1200289006", Age = "37 years", Dob = "05/05/80", Admitted = "05/03/17 12:59 CDT", AdmittingPhysician = "Sanders MD, Michael Lawrence", VisitReason = "SHORT OF BREATH", PrimaryCarePhysician = "Sanders MD, Michael Lawrence", Category = "dr_sanders" },
            new() { Name = "TEST, TIMGMED", Mrn = "64001826", Fin = "1200288966", Age = "49 years", Dob = "01/01/68", Admitted = "05/02/17 09:32 CDT", AdmittingPhysician = "WeeksTEST Jr, MD, Ernest Stephens", VisitReason = "rectal bleeding", PrimaryCarePhysician = "Crawford MD, Kristen Cox", Category = "internal_medicine" },
            new() { Name = "OMNICELL JONES Sr, ADT TEST ONE", Mrn = "64001817", Fin = "1200288918", Age = "41 years", Dob = "08/09/75", Admitted = "04/27/17 11:14 CDT", AdmittingPhysician = "Johnson Jr, MD, Sidney Albert", VisitReason = "THROAT CANCER", PrimaryCarePhysician = "Smith MD, Bridget Mechele", Category = "infectious_disease" },
            new() { Name = "CLAIMS, PEGGY", Mrn = "64001369", Fin = "1200288917", Age = "84 years", Dob = "05/05/33", Admitted = "04/26/17 14:00 CDT", AdmittingPhysician = "WeeksTEST Jr, MD, Ernest Stephens", VisitReason = "sick", PrimaryCarePhysician = "WeeksTEST Jr, MD, Ernest Stephens", Category = "hospital_medicine" },
            new() { Name = "BOTTOMLINE, WKE", Mrn = "64001799", Fin = "1200288891", Age = "33 years", Dob = "06/07/84", Admitted = "04/27/17 08:21 CDT", AdmittingPhysician = "LayneTEST MD, Scott Christopher", VisitReason = "asd", PrimaryCarePhysician = "LayneTEST MD, Scott Christopher", Category = "hospital_medicine" },
            new() { Name = "TEST, CAMREN", Mrn = "64000024", Fin = "1200288786", Age = "14 years", Dob = "03/08/03", Admitted = "04/20/17 10:15 CDT", AdmittingPhysician = "Sanders MD, Michael Lawrence", VisitReason = "Blood draw", PrimaryCarePhysician = "CERNER, CERNER", Category = "dr_sanders" },
            new() { Name = "TEST, ABIGAYLE", Mrn = "64001393", Fin = "1200288408", Age = "25 years", Dob = "04/21/92", Admitted = "04/18/17 16:30 CDT", AdmittingPhysician = "PattersonTEST, MD, Steven Joel", VisitReason = "surgery", PrimaryCarePhysician = "PattersonTEST, MD, Steven Joel", Category = "hospital_medicine" },
            new() { Name = "TRANQUILITY, SUE", Mrn = "64001391", Fin = "1200288388", Age = "43 years", Dob = "03/25/74", Admitted = "04/15/17 11:45 CDT", AdmittingPhysician = "Sanders MD, Michael Lawrence", VisitReason = "BREAST CANCER", PrimaryCarePhysician = "Sanders MD, Michael Lawrence", Category = "dr_sanders" },
            new() { Name = "UNITTESTTWO, ANSLEY", Mrn = "64001267", Fin = "1200288293", Age = "18 years", Dob = "09/15/98", Admitted = "04/12/17 09:20 CDT", AdmittingPhysician = "Jackson MD, William Dotie", VisitReason = "surgery", PrimaryCarePhysician = "Jackson MD, William Dotie", Category = "all_hospital" }
        };

        _allMasterPatients.AddRange(baseline);
        ApplyCategoryFilter();
    }

    public async Task LoadPatientsAsync()
    {
        try
        {
            var patientService = App.Services?.GetService<IPatientClientService>();
            if (patientService == null) return;

            var list = await patientService.GetPatientsAsync();
            Patients.Clear();

            if (list != null && list.Count > 0)
            {
                foreach (var p in list)
                {
                    Patients.Add(p);
                }

                // Add or update backend patients to top of Master List
                foreach (var p in list)
                {
                    var existing = _allMasterPatients.FirstOrDefault(x => x.Mrn == p.MedicalRecordNumber || (x.OriginalPatientDto != null && x.OriginalPatientDto.Id == p.Id));
                    if (existing == null)
                    {
                        var formattedName = $"{p.LastName.ToUpperInvariant()}, {p.FirstName.ToUpperInvariant()}".Trim().Trim(',');
                        if (string.IsNullOrWhiteSpace(formattedName)) formattedName = p.FullName.ToUpperInvariant();

                        var ageStr = p.Age > 0 ? $"{p.Age} years" : "Unknown";
                        var dobStr = p.DateOfBirth == default ? "" : p.DateOfBirth.ToString("MM/dd/yy");
                        var admStr = p.CreatedAtUtc == default ? DateTime.Now.ToString("MM/dd/yy HH:mm CDT") : p.CreatedAtUtc.ToString("MM/dd/yy HH:mm CDT");

                        _allMasterPatients.Insert(0, new PatientListItemModel
                        {
                            OriginalPatientDto = p,
                            Name = formattedName,
                            Mrn = string.IsNullOrWhiteSpace(p.MedicalRecordNumber) ? "64002500" : p.MedicalRecordNumber,
                            Fin = $"12002{Math.Abs(p.Id.GetHashCode()) % 90000 + 10000}",
                            Age = ageStr,
                            Dob = dobStr,
                            Admitted = admStr,
                            AdmittingPhysician = string.IsNullOrWhiteSpace(p.AttendingPhysician) ? "CERNER, CERNER" : p.AttendingPhysician,
                            VisitReason = string.IsNullOrWhiteSpace(p.Department) ? "Inpatient Admission" : p.Department,
                            PrimaryCarePhysician = string.IsNullOrWhiteSpace(p.AttendingPhysician) ? "CERNER, CERNER" : p.AttendingPhysician,
                            Category = "all_hospital"
                        });
                    }
                    else
                    {
                        existing.OriginalPatientDto = p;
                    }
                }
            }

            ApplyCategoryFilter();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[PatientListView] Error loading patients: {ex.Message}");
            ApplyCategoryFilter();
        }
    }

    private void ApplyCategoryFilter()
    {
        DisplayPatients.Clear();

        IEnumerable<PatientListItemModel> filtered;
        if (_activeTabTag == "all_hospital")
        {
            filtered = _allMasterPatients;
        }
        else
        {
            filtered = _allMasterPatients.Where(p => p.Category == _activeTabTag || p.Category == "all_hospital");
        }

        int index = 0;
        foreach (var item in filtered)
        {
            var brush = (index % 2 == 0) ? EvenRowBrush : OddRowBrush;
            item.DefaultColorBrush = brush;
            item.BackgroundColorBrush = brush;
            DisplayPatients.Add(item);
            index++;
        }

        if (TotalPatientsText != null)
        {
            TotalPatientsText.Text = $"All Patients: {DisplayPatients.Count}";
        }
    }

    private void OnTabPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        if (sender is not Border clickedTab || clickedTab.Tag is not string tag) return;

        _activeTabTag = tag;

        // Reset all tab styles
        ResetTabStyle(TabStDominicHospital, TabStDominicHospitalText, false, "#E8EEF5", "#CBD5E1", "#334155");
        ResetTabStyle(TabInfectiousDisease, TabInfectiousDiseaseText, false, "#D5E4F2", "#A5B8CC", "#1E3A8A");
        ResetTabStyle(TabHospitalMedicine, TabHospitalMedicineText, false, "#E8EEF5", "#CBD5E1", "#334155");
        ResetTabStyle(TabInternalMedicine, TabInternalMedicineText, false, "#E8EEF5", "#CBD5E1", "#334155");
        ResetTabStyle(TabDrSanders, TabDrSandersText, false, "#E8EEF5", "#CBD5E1", "#334155");

        // Activate clicked tab
        clickedTab.Background = new SolidColorBrush(Colors.White);
        clickedTab.BorderBrush = new SolidColorBrush(ColorHelper.FromArgb(255, 148, 163, 184));
        clickedTab.BorderThickness = new Thickness(1, 1, 1, 0);

        if (clickedTab.Child is TextBlock tb)
        {
            tb.FontWeight = Microsoft.UI.Text.FontWeights.Bold;
            tb.Foreground = new SolidColorBrush(ColorHelper.FromArgb(255, 17, 24, 39));
        }

        // Update Subheader Breadcrumb text matching Image 1
        if (CurrentListTitleText != null)
        {
            CurrentListTitleText.Text = tag switch
            {
                "infectious_disease" => "St. Dominic Infectious Disease - St Dominic Hospital",
                "hospital_medicine" => "St. Dominic Hospital Medicine - St Dominic Hospital",
                "internal_medicine" => "Internal Medicine Group - St Dominic Hospital",
                "dr_sanders" => "Dr. Sanders Custom List - St Dominic Hospital",
                _ => "All Patients - St Dominic Hospital"
            };
        }

        ApplyCategoryFilter();
    }

    private static void ResetTabStyle(Border? border, TextBlock? textBlock, bool isActive, string bgHex, string borderHex, string fgHex)
    {
        if (border == null || textBlock == null) return;
        border.Background = new SolidColorBrush(ParseColor(bgHex));
        border.BorderBrush = new SolidColorBrush(ParseColor(borderHex));
        border.BorderThickness = new Thickness(1, 1, 1, 1);
        textBlock.FontWeight = isActive ? Microsoft.UI.Text.FontWeights.Bold : Microsoft.UI.Text.FontWeights.Normal;
        textBlock.Foreground = new SolidColorBrush(ParseColor(fgHex));
    }

    private static Windows.UI.Color ParseColor(string hex)
    {
        hex = hex.Replace("#", "");
        byte a = 255;
        int pos = 0;
        if (hex.Length == 8)
        {
            a = Convert.ToByte(hex.Substring(pos, 2), 16);
            pos += 2;
        }
        byte r = Convert.ToByte(hex.Substring(pos, 2), 16);
        byte g = Convert.ToByte(hex.Substring(pos + 2, 2), 16);
        byte b = Convert.ToByte(hex.Substring(pos + 4, 2), 16);
        return ColorHelper.FromArgb(a, r, g, b);
    }

    private void OnRowPointerEntered(object sender, PointerRoutedEventArgs e)
    {
        if (sender is FrameworkElement fe && fe.DataContext is PatientListItemModel item)
        {
            item.BackgroundColorBrush = HoverRowBrush;
        }
    }

    private void OnRowPointerExited(object sender, PointerRoutedEventArgs e)
    {
        if (sender is FrameworkElement fe && fe.DataContext is PatientListItemModel item)
        {
            item.BackgroundColorBrush = item.DefaultColorBrush;
        }
    }

    private void OnRowPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        if (sender is FrameworkElement fe && fe.DataContext is PatientListItemModel item)
        {
            SelectPatientItem(item);
        }
    }

    private void OnPatientNamePointerPressed(object sender, PointerRoutedEventArgs e)
    {
        if (sender is FrameworkElement fe && fe.DataContext is PatientListItemModel item)
        {
            SelectPatientItem(item);
        }
    }

    private void SelectPatientItem(PatientListItemModel item)
    {
        PatientSelected?.Invoke(this, new PatientSelectedEventArgs
        {
            PatientName = item.Name,
            Patient = item.OriginalPatientDto
        });
    }

    private async void OnRefreshClick(object sender, RoutedEventArgs e)
    {
        await LoadPatientsAsync();
    }

    private void OnNewPatientClick(object sender, RoutedEventArgs e)
    {
        NewPatientRequested?.Invoke(this, EventArgs.Empty);
    }
}
