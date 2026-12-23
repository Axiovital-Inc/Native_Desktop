using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;

namespace AxioVital.Desktop.Views;

/// <summary>
/// Provider View / Patient Dashboard view replicating classic Cerner Millennium clinical interface.
/// </summary>
public sealed partial class PatientDashboardView : UserControl
{
    private bool _isGraphsExpanded = false;
    private bool _graphsInitialized = false;

    public PatientDashboardView()
    {
        this.InitializeComponent();
        this.Loaded += OnDashboardLoaded;
    }

    private void OnDashboardLoaded(object sender, RoutedEventArgs e)
    {
        if (!_graphsInitialized)
        {
            InitializeAllGraphs();
            _graphsInitialized = true;
        }
    }

    private void OnGraphsOfVitalsHeaderClicked(object sender, PointerRoutedEventArgs e)
    {
        ToggleGraphsOfVitals();
    }

    private void OnToggleGraphsClicked(object sender, RoutedEventArgs e)
    {
        ToggleGraphsOfVitals();
    }

    private void ToggleGraphsOfVitals()
    {
        _isGraphsExpanded = !_isGraphsExpanded;
        GraphsOfVitalsPanel.Visibility = _isGraphsExpanded ? Visibility.Visible : Visibility.Collapsed;
        GraphsChevronIcon.Glyph = _isGraphsExpanded ? "\uE70E" : "\uE70D";
        GraphsTogglePromptText.Text = _isGraphsExpanded ? "Click to collapse" : "Click to expand";

        if (_isGraphsExpanded && !_graphsInitialized)
        {
            InitializeAllGraphs();
            _graphsInitialized = true;
        }
    }

    private void OnShowTelemetryGraphsClicked(object sender, RoutedEventArgs e)
    {
        TelemetryGraphsContainer.Visibility = Visibility.Visible;
        ClinicalVitalsGraphsContainer.Visibility = Visibility.Collapsed;
        BtnTelemetryMode.FontWeight = Microsoft.UI.Text.FontWeights.Bold;
        BtnClinicalVitalsMode.FontWeight = Microsoft.UI.Text.FontWeights.Normal;
    }

    private void OnShowClinicalVitalsClicked(object sender, RoutedEventArgs e)
    {
        TelemetryGraphsContainer.Visibility = Visibility.Collapsed;
        ClinicalVitalsGraphsContainer.Visibility = Visibility.Visible;
        BtnTelemetryMode.FontWeight = Microsoft.UI.Text.FontWeights.Normal;
        BtnClinicalVitalsMode.FontWeight = Microsoft.UI.Text.FontWeights.Bold;
    }

    private static SolidColorBrush MakeSolidBrush(byte r, byte g, byte b) =>
        new SolidColorBrush(Windows.UI.Color.FromArgb(255, r, g, b));

    private static LinearGradientBrush MakeGradientBrush(byte r, byte g, byte b)
    {
        var brush = new LinearGradientBrush { StartPoint = new Windows.Foundation.Point(0, 0), EndPoint = new Windows.Foundation.Point(0, 1) };
        brush.GradientStops.Add(new GradientStop { Color = Windows.UI.Color.FromArgb(60, r, g, b), Offset = 0.0 });
        brush.GradientStops.Add(new GradientStop { Color = Windows.UI.Color.FromArgb(4, r, g, b), Offset = 1.0 });
        return brush;
    }

    private void InitializeAllGraphs()
    {
        // ==========================================
        // 8 TELEMETRY GRAPHS (MATCHING IMAGE 1 EXACTLY)
        // ==========================================

        // 1. HTTP(S) DNS Lookup Time (0 to 60)
        string c1Curve = "M 0,35 C 15,35 30,105 50,105 C 70,105 80,45 100,45 C 120,45 130,95 150,95 C 170,95 180,40 200,40 C 220,40 230,85 250,85 C 270,85 285,15 300,15 C 320,15 330,75 350,75 C 370,75 385,25 400,25 C 420,25 430,70 450,70 C 470,70 485,35 500,35 C 520,35 535,65 550,65";
        GraphDnsLookup.Configure(
            "HTTP(S) DNS Lookup Time",
            "Measures domain name resolution latency in milliseconds.",
            "60", "45", "30", "15", "0",
            MakeSolidBrush(30, 136, 229),
            MakeGradientBrush(30, 136, 229),
            c1Curve,
            c1Curve + " L 550,114 L 0,114 Z");

        // 2. HTTP(S) Connection Duration (0 to 360)
        string c2Curve = "M 0,20 L 150,20 C 170,20 180,10 200,10 L 300,10 C 320,10 330,20 350,20 L 400,20 C 420,20 430,10 450,10 L 550,10";
        GraphConnDuration.Configure(
            "HTTP(S) Connection Duration",
            "TCP connection handshake duration in milliseconds.",
            "360", "270", "180", "90", "0",
            MakeSolidBrush(15, 108, 189),
            MakeGradientBrush(15, 108, 189),
            c2Curve,
            c2Curve + " L 550,114 L 0,114 Z");

        // 3. HTTP(S) Secure Connection Duration (0 to 260)
        string c3Curve = "M 0,24 L 150,24 C 170,24 180,12 200,12 L 300,12 C 320,12 330,24 350,24 L 400,24 C 420,24 430,12 450,12 L 550,12";
        GraphSecureConn.Configure(
            "HTTP(S) Secure Connection Duration",
            "TLS/SSL negotiation handshake latency.",
            "260", "195", "130", "65", "0",
            MakeSolidBrush(0, 130, 114),
            MakeGradientBrush(0, 130, 114),
            c3Curve,
            c3Curve + " L 550,114 L 0,114 Z");

        // 4. HTTP(S) Request Duration (0 to 1800)
        string c4Curve = "M 0,30 C 20,40 30,108 50,108 L 80,108 C 100,108 115,36 130,36 C 145,36 160,108 180,108 L 190,108 C 210,108 225,18 245,18 C 265,18 275,108 295,108 L 305,108 C 325,108 340,30 355,30 C 370,30 385,108 400,108 L 410,108 C 430,108 440,12 455,12 C 470,12 485,108 500,108 L 510,108 C 525,108 535,36 550,36";
        GraphReqDuration.Configure(
            "HTTP(S) Request Duration",
            "HTTP request transmission duration in milliseconds.",
            "1800", "1350", "900", "450", "0",
            MakeSolidBrush(209, 52, 56),
            MakeGradientBrush(209, 52, 56),
            c4Curve,
            c4Curve + " L 550,114 L 0,114 Z");

        // 5. HTTP(S) Response Duration (0 to 1)
        string c5Curve = "M 0,106 L 25,106 C 35,106 45,12 55,12 C 65,12 75,106 85,106 L 270,106 C 280,106 290,12 300,12 C 310,12 320,106 330,106 L 415,106 C 425,106 435,12 445,12 C 455,12 465,106 475,106 L 550,106";
        GraphRespDuration.Configure(
            "HTTP(S) Response Duration",
            "Response processing duration in seconds.",
            "1", "0.75", "0.5", "0.25", "0",
            MakeSolidBrush(217, 119, 6),
            MakeGradientBrush(217, 119, 6),
            c5Curve,
            c5Curve + " L 550,114 L 0,114 Z");

        // 6. HTTP(S) Total Duration (0 to 2200 with tooltip at 08:50)
        string c6Curve = "M 0,36 C 20,45 35,95 55,95 L 80,95 C 100,95 115,32 130,32 C 145,32 160,95 180,95 L 190,95 C 210,95 225,14 245,14 C 265,14 275,95 295,95 L 305,95 C 325,95 340,28 355,28 C 370,28 385,95 400,95 L 410,95 C 430,95 440,14 455,14 C 470,14 485,95 500,95 C 515,95 530,36 550,36";
        GraphTotalDuration.Configure(
            "HTTP(S) Total Duration",
            "Cumulative round-trip duration in milliseconds.",
            "2200", "1650", "1100", "550", "0",
            MakeSolidBrush(124, 58, 237),
            MakeGradientBrush(124, 58, 237),
            c6Curve,
            c6Curve + " L 550,114 L 0,114 Z",
            hasTooltipMarker: true,
            tooltipTime: "08:50",
            tooltipValue: "total : 600");

        // 7. HTTP(S) Response Status Code (0 to 1)
        string c7Curve = "M 0,12 L 550,12";
        GraphStatusCode.Configure(
            "HTTP(S) Response Status Code",
            "HTTP 200 OK success ratio.",
            "1", "0.75", "0.5", "0.25", "0",
            MakeSolidBrush(22, 163, 74),
            MakeGradientBrush(22, 163, 74),
            c7Curve,
            c7Curve + " L 550,114 L 0,114 Z");

        // 8. HTTP(S) Success Rate (0 to 100)
        string c8Curve = "M 0,12 L 550,12";
        GraphSuccessRate.Configure(
            "HTTP(S) Success Rate",
            "Overall request completion success rate percentage.",
            "100", "75", "50", "25", "0",
            MakeSolidBrush(22, 163, 74),
            MakeGradientBrush(22, 163, 74),
            c8Curve,
            c8Curve + " L 550,114 L 0,114 Z");

        // ==========================================
        // 8 CLINICAL PATIENT VITALS
        // ==========================================
        string cv1 = "M 0,60 C 20,40 30,70 50,55 C 70,35 80,65 100,50 C 120,40 130,75 150,55 C 170,30 180,60 200,45 C 220,35 230,70 250,50 C 270,30 280,65 300,40 C 320,35 330,75 350,55 C 370,40 380,65 400,48 C 420,30 430,70 450,52 C 470,35 480,60 500,45 C 520,35 535,55 550,50";
        GraphHeartRate.Configure("Heart Rate (BPM)", "Continuous cardiac pulse monitor.", "120", "90", "75", "60", "0", MakeSolidBrush(220, 38, 38), MakeGradientBrush(220, 38, 38), cv1, cv1 + " L 550,114 L 0,114 Z");

        string cv2 = "M 0,30 L 150,30 C 170,30 180,24 200,24 L 300,24 C 320,24 330,30 350,30 L 550,30";
        GraphBloodPressure.Configure("Blood Pressure (Systolic mmHg)", "Arterial non-invasive blood pressure.", "160", "120", "90", "60", "0", MakeSolidBrush(15, 108, 189), MakeGradientBrush(15, 108, 189), cv2, cv2 + " L 550,114 L 0,114 Z");

        string cv3 = "M 0,14 L 180,14 C 200,14 210,18 230,18 L 320,18 C 340,18 350,14 370,14 L 550,14";
        GraphSpO2.Configure("Oxygen Saturation SpO2 (%)", "Pulse oximetry peripheral saturation.", "100", "95", "90", "85", "0", MakeSolidBrush(2, 132, 199), MakeGradientBrush(2, 132, 199), cv3, cv3 + " L 550,114 L 0,114 Z");

        string cv4 = "M 0,55 C 25,25 35,85 60,55 C 85,25 95,85 120,55 C 145,25 155,85 180,55 C 205,25 215,85 240,55 C 265,25 275,85 300,55 C 325,25 335,85 360,55 C 385,25 395,85 420,55 C 445,25 455,85 480,55 C 505,25 515,85 550,55";
        GraphRespRate.Configure("Respiratory Rate (br/min)", "Continuous thoracic impedance breath tracking.", "30", "24", "18", "12", "0", MakeSolidBrush(0, 130, 114), MakeGradientBrush(0, 130, 114), cv4, cv4 + " L 550,114 L 0,114 Z");

        string cv5 = "M 0,38 L 220,38 C 240,38 250,34 270,34 L 380,34 C 400,34 410,38 430,38 L 550,38";
        GraphTemperature.Configure("Body Temperature (°F)", "Core tympanic & skin temperature sensor.", "102", "100", "98.6", "96", "0", MakeSolidBrush(217, 119, 6), MakeGradientBrush(217, 119, 6), cv5, cv5 + " L 550,114 L 0,114 Z");

        string cv6 = "M 0,60 C 40,40 60,80 100,60 C 140,35 160,85 200,55 C 240,30 260,75 300,50 C 340,35 360,80 400,60 C 440,30 460,75 500,50 C 520,40 535,60 550,55";
        GraphBloodGlucose.Configure("Blood Glucose POC (mmol/L)", "Point-of-care capillary glucose.", "12", "9", "6", "3", "0", MakeSolidBrush(124, 58, 237), MakeGradientBrush(124, 58, 237), cv6, cv6 + " L 550,114 L 0,114 Z");

        string cv7 = "M 0,55 C 20,35 30,75 50,55 C 70,30 80,65 100,50 C 120,35 130,75 150,55 C 170,25 180,60 200,45 C 220,30 230,70 250,50 C 270,25 280,65 300,40 C 320,30 330,75 350,55 C 370,35 380,65 400,48 C 420,25 430,70 450,52 C 470,30 480,60 500,45 C 520,30 535,55 550,50";
        GraphPulseRate.Configure("Pulse Rate (bpm)", "Peripheral arterial pulse rate monitor.", "120", "90", "75", "60", "0", MakeSolidBrush(22, 163, 74), MakeGradientBrush(22, 163, 74), cv7, cv7 + " L 550,114 L 0,114 Z");

        string cv8 = "M 0,40 L 160,40 C 180,40 190,32 210,32 L 310,32 C 330,32 340,40 360,40 L 550,40";
        GraphMapPressure.Configure("Mean Arterial Pressure MAP (mmHg)", "Calculated organ perfusion pressure index.", "120", "100", "80", "60", "0", MakeSolidBrush(22, 163, 74), MakeGradientBrush(22, 163, 74), cv8, cv8 + " L 550,114 L 0,114 Z");
    }
}
