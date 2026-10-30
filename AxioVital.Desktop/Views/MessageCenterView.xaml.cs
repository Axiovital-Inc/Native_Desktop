using AxioVital.Desktop.Models;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace AxioVital.Desktop.Views;

public sealed partial class MessageCenterView : UserControl
{
    public event EventHandler<string>? PatientSelected;

    private readonly ObservableCollection<MessageCenterItem> _messageItems = new();
    private MessageCenterItem? _selectedItem;

    public MessageCenterView()
    {
        this.InitializeComponent();
        InitializeMessageData();
        MessageCenterItemsControl.ItemsSource = _messageItems;
        this.KeyDown += OnMessageCenterKeyDown;
    }

    private void OnMessageCenterKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key == Windows.System.VirtualKey.Escape && MessageDetailsModalOverlay.Visibility == Visibility.Visible)
        {
            CloseModal();
            e.Handled = true;
        }
    }

    private void InitializeMessageData()
    {
        _messageItems.Clear();

        var sampleList = new List<MessageCenterItem>
        {
            new MessageCenterItem
            {
                PatientName = "JAMES, WILLIAM",
                PlanName = "CBC with Differential",
                Action = "Plan",
                DetailsDate = "05/28/17 08:30...",
                DetailsDesc = "Routine blood test",
                Comment = "AXIO, MD",
                OriginatorName = "AXIO, MD",
                CreateDate = "05/28/2017 08:30",
                StopDate = "05/28/2017 08:30",
                StopType = "Physician Stop",
                Status = "Open",
                RowBackground = "#FFFFFF",
                MRN = "1000245601",
                AxioId = "AXSL06-WJ261",
                Gender = "Male",
                DOB = "04/12/1974 (52Y)",
                Weight = "78.4 kg (05/20/2026)",
                Height = "180 cm",
                BloodType = "A+",
                HealthLife = "Yes",
                Allergies = "Penicillin, Sulfa",
                From = "System",
                To = "Axiovital Admin",
                Subject = "Clinical Note Ready for Review - CBC with Differential",
                MessageBody = "The clinical note for patient JAMES, WILLIAM (MRN: 1000245601) is ready to review and sign in AxioNote. Please click the link below or use the Clinical menu > AxioNote - Edge Platform from the top toolbar to launch the platform."
            },
            new MessageCenterItem
            {
                PatientName = "JAMES, WILLIAM",
                PlanName = "Comprehensive Metabolic Panel",
                Action = "Plan",
                DetailsDate = "05/28/17 08:30...",
                DetailsDesc = "Kidney & liver function",
                Comment = "AXIO, MD",
                OriginatorName = "AXIO, MD",
                CreateDate = "05/28/2017 08:30",
                StopDate = "05/28/2017 08:30",
                StopType = "Physician Stop",
                Status = "Open",
                RowBackground = "#F4F8FA",
                MRN = "1000245601",
                AxioId = "AXSL06-WJ261",
                Gender = "Male",
                DOB = "04/12/1974 (52Y)",
                Weight = "78.4 kg (05/20/2026)",
                Height = "180 cm",
                BloodType = "A+",
                HealthLife = "Yes",
                Allergies = "Penicillin, Sulfa",
                From = "System",
                To = "Axiovital Admin",
                Subject = "Critical Lab Review - Comprehensive Metabolic Panel",
                MessageBody = "Comprehensive Metabolic Panel results for patient JAMES, WILLIAM (MRN: 1000245601) have been finalized by core pathology. Serum Electrolytes, BUN, and Creatinine are within expected post-operative margins."
            },
            new MessageCenterItem
            {
                PatientName = "PATEL, RAHUL",
                PlanName = "MRI Brain W/O Contrast",
                Action = "Plan",
                DetailsDate = "05/28/17 09:15...",
                DetailsDesc = "Headache evaluation",
                Comment = "AXIO, MD",
                OriginatorName = "AXIO, MD",
                CreateDate = "05/28/2017 09:15",
                StopDate = "05/28/2017 09:15",
                StopType = "Physician Stop",
                Status = "Open",
                RowBackground = "#FFFFFF",
                MRN = "1000245602",
                AxioId = "AXSL06-RP189",
                Gender = "Male",
                DOB = "09/18/1982 (44Y)",
                Weight = "72.1 kg (05/18/2026)",
                Height = "175 cm",
                BloodType = "B+",
                HealthLife = "Yes",
                Allergies = "No Known Allergies",
                From = "System",
                To = "Axiovital Admin",
                Subject = "Diagnostic Imaging Order - MRI Brain W/O Contrast",
                MessageBody = "Diagnostic imaging requisition for PATEL, RAHUL (MRN: 1000245602) has been confirmed for Neurological evaluation. Neuroimaging sequence completed; preliminary radiologist impressions ready in AxioNote."
            },
            new MessageCenterItem
            {
                PatientName = "PATEL, RAHUL",
                PlanName = "Referral to City Neuro Hospital",
                Action = "Referral",
                DetailsDate = "05/28/17 09:15...",
                DetailsDesc = "Transfer for advanced neuro care",
                Comment = "AXIO, MD",
                OriginatorName = "AXIO, MD",
                CreateDate = "05/28/2017 09:15",
                StopDate = "05/28/2017 09:15",
                StopType = "Physician Stop",
                Status = "Open",
                RowBackground = "#F4F8FA",
                MRN = "1000245602",
                AxioId = "AXSL06-RP189",
                Gender = "Male",
                DOB = "09/18/1982 (44Y)",
                Weight = "72.1 kg (05/18/2026)",
                Height = "175 cm",
                BloodType = "B+",
                HealthLife = "Yes",
                Allergies = "No Known Allergies",
                From = "System",
                To = "Axiovital Admin",
                Subject = "Specialist Referral Dispatch - City Neuro Hospital",
                MessageBody = "External clinical transfer documentation for patient PATEL, RAHUL (MRN: 1000245602) to City Neuro Hospital has been prepared. Please verify medical records summary before dispatching."
            },
            new MessageCenterItem
            {
                PatientName = "JOHNSON, MARIA",
                PlanName = "PT Evaluation",
                Action = "Plan",
                DetailsDate = "05/28/17 10:00...",
                DetailsDesc = "Post-op rehab",
                Comment = "AXIO, MD",
                OriginatorName = "AXIO, MD",
                CreateDate = "05/28/2017 10:00",
                StopDate = "05/28/2017 10:00",
                StopType = "Physician Stop",
                Status = "Open",
                RowBackground = "#FFFFFF",
                MRN = "1000245603",
                AxioId = "AXSL06-MJ304",
                Gender = "Female",
                DOB = "11/03/1968 (58Y)",
                Weight = "64.0 kg (05/22/2026)",
                Height = "162 cm",
                BloodType = "O+",
                HealthLife = "Yes",
                Allergies = "Latex, Aspirin",
                From = "System",
                To = "Axiovital Admin",
                Subject = "Physical Therapy Evaluation - Post-Op Rehab",
                MessageBody = "Physical therapy intake assessment for JOHNSON, MARIA (MRN: 1000245603) requires physician endorsement. Patient was evaluated for post-operative orthopedic recovery and mobility regimen."
            },
            new MessageCenterItem
            {
                PatientName = "JOHNSON, MARIA",
                PlanName = "Referral to St. Mary Regional Medical",
                Action = "Referral",
                DetailsDate = "05/28/17 10:00...",
                DetailsDesc = "Transfer for specialty pain mgmt",
                Comment = "AXIO, MD",
                OriginatorName = "AXIO, MD",
                CreateDate = "05/28/2017 10:00",
                StopDate = "05/28/2017 10:00",
                StopType = "Physician Stop",
                Status = "Open",
                RowBackground = "#F4F8FA",
                MRN = "1000245603",
                AxioId = "AXSL06-MJ304",
                Gender = "Female",
                DOB = "11/03/1968 (58Y)",
                Weight = "64.0 kg (05/22/2026)",
                Height = "162 cm",
                BloodType = "O+",
                HealthLife = "Yes",
                Allergies = "Latex, Aspirin",
                From = "System",
                To = "Axiovital Admin",
                Subject = "Inter-Facility Referral - St. Mary Regional Medical",
                MessageBody = "Referral documentation for JOHNSON, MARIA (MRN: 1000245603) to St. Mary Regional Medical has been processed for specialized pain management consultation."
            },
            new MessageCenterItem
            {
                PatientName = "LEE, DAVID",
                PlanName = "Chest X-Ray",
                Action = "Plan",
                DetailsDate = "05/28/17 10:30...",
                DetailsDesc = "Cough and fever",
                Comment = "AXIO, MD",
                OriginatorName = "AXIO, MD",
                CreateDate = "05/28/2017 10:30",
                StopDate = "05/28/2017 10:30",
                StopType = "Physician Stop",
                Status = "Open",
                RowBackground = "#FFFFFF",
                MRN = "1000245604",
                AxioId = "AXSL06-DL412",
                Gender = "Male",
                DOB = "03/25/1990 (36Y)",
                Weight = "81.5 kg (05/19/2026)",
                Height = "183 cm",
                BloodType = "AB+",
                HealthLife = "Yes",
                Allergies = "Codeine",
                From = "System",
                To = "Axiovital Admin",
                Subject = "Radiology Requisition Signed - Chest X-Ray 2 Views",
                MessageBody = "Chest X-Ray completed for LEE, DAVID (MRN: 1000245604). Bilateral lung fields assessed for acute infiltrates. Radiologist impression is available for sign-off in AxioNote."
            },
            new MessageCenterItem
            {
                PatientName = "LEE, DAVID",
                PlanName = "Sputum Culture",
                Action = "Plan",
                DetailsDate = "05/28/17 10:30...",
                DetailsDesc = "Infection workup",
                Comment = "AXIO, MD",
                OriginatorName = "AXIO, MD",
                CreateDate = "05/28/2017 10:30",
                StopDate = "05/28/2017 10:30",
                StopType = "Physician Stop",
                Status = "Open",
                RowBackground = "#F4F8FA",
                MRN = "1000245604",
                AxioId = "AXSL06-DL412",
                Gender = "Male",
                DOB = "03/25/1990 (36Y)",
                Weight = "81.5 kg (05/19/2026)",
                Height = "183 cm",
                BloodType = "AB+",
                HealthLife = "Yes",
                Allergies = "Codeine",
                From = "System",
                To = "Axiovital Admin",
                Subject = "Microbiology Specimen Report - Sputum Culture",
                MessageBody = "Microbiology department received sputum specimen for LEE, DAVID (MRN: 1000245604). Gram stain results available; antimicrobial sensitivities pending 48-hr culture."
            },
            new MessageCenterItem
            {
                PatientName = "GARCIA, LUCIA",
                PlanName = "Echocardiogram",
                Action = "Plan",
                DetailsDate = "05/28/17 11:00...",
                DetailsDesc = "Cardiac evaluation",
                Comment = "AXIO, MD",
                OriginatorName = "AXIO, MD",
                CreateDate = "05/28/2017 11:00",
                StopDate = "05/28/2017 11:00",
                StopType = "Physician Stop",
                Status = "Open",
                RowBackground = "#FFFFFF",
                MRN = "1000245605",
                AxioId = "AXSL06-LG520",
                Gender = "Female",
                DOB = "07/14/1979 (47Y)",
                Weight = "59.2 kg (05/21/2026)",
                Height = "158 cm",
                BloodType = "A-",
                HealthLife = "Yes",
                Allergies = "Iodine Contrast",
                From = "System",
                To = "Axiovital Admin",
                Subject = "Cardiology Study - Echocardiogram Transthoracic",
                MessageBody = "Transthoracic echocardiogram for GARCIA, LUCIA (MRN: 1000245605) has been archived. Calculated LVEF 60-65% with normal chamber sizes. Review diagnostic report in AxioNote."
            },
            new MessageCenterItem
            {
                PatientName = "GARCIA, LUCIA",
                PlanName = "Referral to Metro Heart Institute",
                Action = "Referral",
                DetailsDate = "05/28/17 11:00...",
                DetailsDesc = "Transfer for cardiac surgery eval",
                Comment = "AXIO, MD",
                OriginatorName = "AXIO, MD",
                CreateDate = "05/28/2017 11:00",
                StopDate = "05/28/2017 11:00",
                StopType = "Physician Stop",
                Status = "Open",
                RowBackground = "#F4F8FA",
                MRN = "1000245605",
                AxioId = "AXSL06-LG520",
                Gender = "Female",
                DOB = "07/14/1979 (47Y)",
                Weight = "59.2 kg (05/21/2026)",
                Height = "158 cm",
                BloodType = "A-",
                HealthLife = "Yes",
                Allergies = "Iodine Contrast",
                From = "System",
                To = "Axiovital Admin",
                Subject = "Cardiovascular Referral - Metro Heart Institute",
                MessageBody = "Comprehensive cardiac consultation packet for GARCIA, LUCIA (MRN: 1000245605) transferred to Metro Heart Institute. Follow-up coordination confirmed."
            },
            new MessageCenterItem
            {
                PatientName = "KIM, JAMES",
                PlanName = "Hemoglobin A1C",
                Action = "Plan",
                DetailsDate = "05/28/17 11:30...",
                DetailsDesc = "Diabetes monitoring",
                Comment = "AXIO, MD",
                OriginatorName = "AXIO, MD",
                CreateDate = "05/28/2017 11:30",
                StopDate = "05/28/2017 11:30",
                StopType = "Physician Stop",
                Status = "Open",
                RowBackground = "#FFFFFF",
                MRN = "1000245606",
                AxioId = "AXSL06-JK633",
                Gender = "Male",
                DOB = "12/05/1965 (61Y)",
                Weight = "85.0 kg (05/15/2026)",
                Height = "172 cm",
                BloodType = "O-",
                HealthLife = "Yes",
                Allergies = "Sulfa drugs",
                From = "System",
                To = "Axiovital Admin",
                Subject = "Endocrinology Lab Result - Hemoglobin A1C (6.8%)",
                MessageBody = "Glycemic control assessment completed for KIM, JAMES (MRN: 1000245606). HbA1c is 6.8% (Target < 7.0%). Routine 3-month re-evaluation order is ready for co-signature."
            },
            new MessageCenterItem
            {
                PatientName = "KIM, JAMES",
                PlanName = "Diabetes Education",
                Action = "Plan",
                DetailsDate = "05/28/17 11:30...",
                DetailsDesc = "Patient education",
                Comment = "AXIO, MD",
                OriginatorName = "AXIO, MD",
                CreateDate = "05/28/2017 11:30",
                StopDate = "05/28/2017 11:30",
                StopType = "Physician Stop",
                Status = "Open",
                RowBackground = "#F4F8FA",
                MRN = "1000245606",
                AxioId = "AXSL06-JK633",
                Gender = "Male",
                DOB = "12/05/1965 (61Y)",
                Weight = "85.0 kg (05/15/2026)",
                Height = "172 cm",
                BloodType = "O-",
                HealthLife = "Yes",
                Allergies = "Sulfa drugs",
                From = "System",
                To = "Axiovital Admin",
                Subject = "Education Encounter - Diabetes Management",
                MessageBody = "Nurse educator documented diabetes nutritional education and glucose meter training for KIM, JAMES (MRN: 1000245606). Patient verified understanding of hypoglycemia protocol."
            },
            new MessageCenterItem
            {
                PatientName = "BROWN, ELIZABETH",
                PlanName = "Urinalysis",
                Action = "Plan",
                DetailsDate = "05/28/17 12:00...",
                DetailsDesc = "UTI symptoms",
                Comment = "AXIO, MD",
                OriginatorName = "AXIO, MD",
                CreateDate = "05/28/2017 12:00",
                StopDate = "05/28/2017 12:00",
                StopType = "Physician Stop",
                Status = "Open",
                RowBackground = "#FFFFFF",
                MRN = "1000245607",
                AxioId = "AXSL06-EB744",
                Gender = "Female",
                DOB = "08/21/1985 (41Y)",
                Weight = "68.5 kg (05/24/2026)",
                Height = "167 cm",
                BloodType = "B-",
                HealthLife = "Yes",
                Allergies = "Ciprofloxacin",
                From = "System",
                To = "Axiovital Admin",
                Subject = "Urinalysis Diagnostic Summary",
                MessageBody = "Urinalysis panel for BROWN, ELIZABETH (MRN: 1000245607) shows elevated leukocyte esterase and trace protein. Urgency protocol activated for attending provider review."
            },
            new MessageCenterItem
            {
                PatientName = "BROWN, ELIZABETH",
                PlanName = "Urine Culture",
                Action = "Plan",
                DetailsDate = "05/28/17 12:00...",
                DetailsDesc = "Confirm infection",
                Comment = "AXIO, MD",
                OriginatorName = "AXIO, MD",
                CreateDate = "05/28/2017 12:00",
                StopDate = "05/28/2017 12:00",
                StopType = "Physician Stop",
                Status = "Open",
                RowBackground = "#F4F8FA",
                MRN = "1000245607",
                AxioId = "AXSL06-EB744",
                Gender = "Female",
                DOB = "08/21/1985 (41Y)",
                Weight = "68.5 kg (05/24/2026)",
                Height = "167 cm",
                BloodType = "B-",
                HealthLife = "Yes",
                Allergies = "Ciprofloxacin",
                From = "System",
                To = "Axiovital Admin",
                Subject = "Urine Culture & Sensitivity Initial Isolation",
                MessageBody = "Urine Culture preliminary isolation for BROWN, ELIZABETH (MRN: 1000245607) identified >100,000 CFU/mL E. coli. Sensitivity panel to Nitrofurantoin and Ceftriaxone pending final read."
            },
            new MessageCenterItem
            {
                PatientName = "THOMAS, MICHAEL",
                PlanName = "CT Abdomen & Pelvis",
                Action = "Plan",
                DetailsDate = "05/28/17 12:30...",
                DetailsDesc = "Abdominal pain",
                Comment = "AXIO, MD",
                OriginatorName = "AXIO, MD",
                CreateDate = "05/28/2017 12:30",
                StopDate = "05/28/2017 12:30",
                StopType = "Physician Stop",
                Status = "Open",
                RowBackground = "#FFFFFF",
                MRN = "1000245608",
                AxioId = "AXSL06-MT855",
                Gender = "Male",
                DOB = "05/11/1971 (55Y)",
                Weight = "92.3 kg (05/23/2026)",
                Height = "178 cm",
                BloodType = "A+",
                HealthLife = "Yes",
                Allergies = "No Known Allergies",
                From = "System",
                To = "Axiovital Admin",
                Subject = "STAT Imaging Result - CT Abdomen & Pelvis w/ Contrast",
                MessageBody = "STAT CT Abdomen and Pelvis completed for THOMAS, MICHAEL (MRN: 1000245608). Appendiceal inflammation noted without perforation. Surgical on-call team alerted."
            },
            new MessageCenterItem
            {
                PatientName = "THOMAS, MICHAEL",
                PlanName = "Referral to General Surgical Center",
                Action = "Referral",
                DetailsDate = "05/28/17 12:30...",
                DetailsDesc = "Transfer for emergency surgery",
                Comment = "AXIO, MD",
                OriginatorName = "AXIO, MD",
                CreateDate = "05/28/2017 12:30",
                StopDate = "05/28/2017 12:30",
                StopType = "Physician Stop",
                Status = "Open",
                RowBackground = "#F4F8FA",
                MRN = "1000245608",
                AxioId = "AXSL06-MT855",
                Gender = "Male",
                DOB = "05/11/1971 (55Y)",
                Weight = "92.3 kg (05/23/2026)",
                Height = "178 cm",
                BloodType = "A+",
                HealthLife = "Yes",
                Allergies = "No Known Allergies",
                From = "System",
                To = "Axiovital Admin",
                Subject = "Urgent Surgical Consult - General Surgical Center",
                MessageBody = "Immediate surgical referral dispatched for THOMAS, MICHAEL (MRN: 1000245608). Operative consent and pre-op clearance forms ready for bedside signing."
            },
            new MessageCenterItem
            {
                PatientName = "ANDERSON, SUSAN",
                PlanName = "Lipid Panel",
                Action = "Plan",
                DetailsDate = "05/28/17 13:00...",
                DetailsDesc = "Cholesterol check",
                Comment = "AXIO, MD",
                OriginatorName = "AXIO, MD",
                CreateDate = "05/28/2017 13:00",
                StopDate = "05/28/2017 13:00",
                StopType = "Physician Stop",
                Status = "Open",
                RowBackground = "#FFFFFF",
                MRN = "1000245609",
                AxioId = "AXSL06-SA966",
                Gender = "Female",
                DOB = "02/19/1959 (67Y)",
                Weight = "70.1 kg (05/17/2026)",
                Height = "160 cm",
                BloodType = "O+",
                HealthLife = "Yes",
                Allergies = "Statins (Myalgia)",
                From = "System",
                To = "Axiovital Admin",
                Subject = "Cardiometabolic Risk Panel - Lipid Results",
                MessageBody = "Comprehensive lipid profile for ANDERSON, SUSAN (MRN: 1000245609) received. Triglycerides: 145 mg/dL, Total Cholesterol: 210 mg/dL, HDL: 52 mg/dL, LDL: 129 mg/dL."
            },
            new MessageCenterItem
            {
                PatientName = "ANDERSON, SUSAN",
                PlanName = "Nutrition Consult",
                Action = "Plan",
                DetailsDate = "05/28/17 13:00...",
                DetailsDesc = "Dietary counseling",
                Comment = "AXIO, MD",
                OriginatorName = "AXIO, MD",
                CreateDate = "05/28/2017 13:00",
                StopDate = "05/28/2017 13:00",
                StopType = "Physician Stop",
                Status = "Open",
                RowBackground = "#F4F8FA",
                MRN = "1000245609",
                AxioId = "AXSL06-SA966",
                Gender = "Female",
                DOB = "02/19/1959 (67Y)",
                Weight = "70.1 kg (05/17/2026)",
                Height = "160 cm",
                BloodType = "O+",
                HealthLife = "Yes",
                Allergies = "Statins (Myalgia)",
                From = "System",
                To = "Axiovital Admin",
                Subject = "Dietitian Referral - Nutritional Consult",
                MessageBody = "Clinical nutrition consult request confirmed for ANDERSON, SUSAN (MRN: 1000245609) regarding Mediterranean diet and cardiovascular risk reduction."
            },
            new MessageCenterItem
            {
                PatientName = "MILLER, ROBERT",
                PlanName = "Pulmonary Function Test",
                Action = "Plan",
                DetailsDate = "05/28/17 13:30...",
                DetailsDesc = "COPD evaluation",
                Comment = "AXIO, MD",
                OriginatorName = "AXIO, MD",
                CreateDate = "05/28/2017 13:30",
                StopDate = "05/28/2017 13:30",
                StopType = "Physician Stop",
                Status = "Open",
                RowBackground = "#FFFFFF",
                MRN = "1000245610",
                AxioId = "AXSL06-RM077",
                Gender = "Male",
                DOB = "10/30/1952 (74Y)",
                Weight = "75.8 kg (05/12/2026)",
                Height = "174 cm",
                BloodType = "B+",
                HealthLife = "Yes",
                Allergies = "Penicillin",
                From = "System",
                To = "Axiovital Admin",
                Subject = "Spirometry & Diffusion Capacity - PFT Report",
                MessageBody = "Pulmonary Function Test completed for MILLER, ROBERT (MRN: 1000245610). Moderate airflow obstruction noted (FEV1 62% predicted). Inhaler maintenance regimen documented in AxioNote."
            },
            new MessageCenterItem
            {
                PatientName = "MILLER, ROBERT",
                PlanName = "Referral to Pulmonary Care Hospital",
                Action = "Referral",
                DetailsDate = "05/28/17 13:30...",
                DetailsDesc = "Transfer for advanced COPD care",
                Comment = "AXIO, MD",
                OriginatorName = "AXIO, MD",
                CreateDate = "05/28/2017 13:30",
                StopDate = "05/28/2017 13:30",
                StopType = "Physician Stop",
                Status = "Open",
                RowBackground = "#F4F8FA",
                MRN = "1000245610",
                AxioId = "AXSL06-RM077",
                Gender = "Male",
                DOB = "10/30/1952 (74Y)",
                Weight = "75.8 kg (05/12/2026)",
                Height = "174 cm",
                BloodType = "B+",
                HealthLife = "Yes",
                Allergies = "Penicillin",
                From = "System",
                To = "Axiovital Admin",
                Subject = "Pulmonary Specialty Transfer - Summary Record",
                MessageBody = "Specialized pulmonology transfer order generated for MILLER, ROBERT (MRN: 1000245610). Outpatient pulmonary rehab and oxygen titration history attached."
            },
            new MessageCenterItem
            {
                PatientName = "DAVIS, PATRICIA",
                PlanName = "DEXA Scan",
                Action = "Plan",
                DetailsDate = "05/28/17 14:00...",
                DetailsDesc = "Bone density",
                Comment = "AXIO, MD",
                OriginatorName = "AXIO, MD",
                CreateDate = "05/28/2017 14:00",
                StopDate = "05/28/2017 14:00",
                StopType = "Physician Stop",
                Status = "Open",
                RowBackground = "#FFFFFF",
                MRN = "1000245611",
                AxioId = "AXSL06-PD188",
                Gender = "Female",
                DOB = "06/08/1948 (78Y)",
                Weight = "54.5 kg (05/14/2026)",
                Height = "155 cm",
                BloodType = "A+",
                HealthLife = "Yes",
                Allergies = "Bisphosphonates",
                From = "System",
                To = "Axiovital Admin",
                Subject = "Bone Densitometry Report - DEXA Lumbar & Hip",
                MessageBody = "Dual-energy X-ray absorptiometry completed for DAVIS, PATRICIA (MRN: 1000245611). Femoral neck T-score: -2.7. Osteoporosis management guidelines and fracture risk calculation appended."
            }
        };

        foreach (var item in sampleList)
        {
            _messageItems.Add(item);
        }
    }

    public void ShowMessageFor(MessageCenterItem item)
    {
        if (item == null) return;
        _selectedItem = item;

        ModalWindowTitleText.Text = $"General Messages: {item.PatientName}";
        ModalPatientNameText.Text = item.PatientName;
        ModalMrnText.Text = string.IsNullOrEmpty(item.MRN) ? "1000245601" : item.MRN;
        ModalAxioIdText.Text = string.IsNullOrEmpty(item.AxioId) ? "AXSL06-WJ261" : item.AxioId;
        ModalGenderText.Text = string.IsNullOrEmpty(item.Gender) ? "Male" : item.Gender;
        ModalAllergiesText.Text = string.IsNullOrEmpty(item.Allergies) ? "No Known Allergies" : item.Allergies;
        ModalDobText.Text = string.IsNullOrEmpty(item.DOB) ? "04/12/1974 (52Y)" : item.DOB;
        ModalWeightText.Text = string.IsNullOrEmpty(item.Weight) ? "78.4 kg (05/20/2026)" : item.Weight;
        ModalHeightText.Text = string.IsNullOrEmpty(item.Height) ? "180 cm" : item.Height;
        ModalBloodTypeText.Text = string.IsNullOrEmpty(item.BloodType) ? "A+" : item.BloodType;
        ModalHealthLifeText.Text = string.IsNullOrEmpty(item.HealthLife) ? "Yes" : item.HealthLife;

        ModalFromText.Text = string.IsNullOrEmpty(item.From) ? "System" : item.From;
        ModalToText.Text = string.IsNullOrEmpty(item.To) ? "Axiovital Admin" : item.To;
        ModalSubjectText.Text = string.IsNullOrEmpty(item.Subject) ? $"Clinical Note Ready for Review - {item.PlanName}" : item.Subject;
        ModalDateTimeText.Text = string.IsNullOrEmpty(item.CreateDate) ? "05/28/2017 08:30" : item.CreateDate;

        ModalContentText.Text = string.IsNullOrEmpty(item.MessageBody)
            ? $"The clinical note for patient {item.PatientName} (MRN: {item.MRN}) is ready to review and sign in AxioNote. Please click the link below or use the Clinical menu > AxioNote - Edge Platform from the top toolbar to launch the platform."
            : item.MessageBody;

        MessageDetailsModalOverlay.Visibility = Visibility.Visible;
    }

    public void CloseModal()
    {
        MessageDetailsModalOverlay.Visibility = Visibility.Collapsed;
    }

    private void OnMessageRowPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        if (sender is FrameworkElement fe && fe.DataContext is MessageCenterItem item)
        {
            ShowMessageFor(item);
        }
    }

    private void OnMessageRowTapped(object sender, TappedRoutedEventArgs e)
    {
        if (sender is FrameworkElement fe && fe.DataContext is MessageCenterItem item)
        {
            ShowMessageFor(item);
        }
    }

    private void OnOpenActionToolbarClicked(object sender, PointerRoutedEventArgs e)
    {
        var target = _selectedItem ?? _messageItems.FirstOrDefault();
        if (target != null)
        {
            ShowMessageFor(target);
        }
    }

    private void OnCloseModalClicked(object sender, RoutedEventArgs e)
    {
        CloseModal();
    }

    private void OnModalBackdropPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        if (ReferenceEquals(e.OriginalSource, MessageDetailsModalOverlay))
        {
            CloseModal();
            e.Handled = true;
        }
    }

    private void OnModalDialogContentPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        e.Handled = true;
    }

    private void OnViewProfileClicked(object sender, RoutedEventArgs e)
    {
        if (_selectedItem != null)
        {
            CloseModal();
            PatientSelected?.Invoke(this, _selectedItem.PatientName);
        }
    }

    private void OnToolbarPreviousClicked(object sender, RoutedEventArgs e)
    {
        if (_selectedItem != null)
        {
            int idx = _messageItems.IndexOf(_selectedItem);
            if (idx > 0)
            {
                ShowMessageFor(_messageItems[idx - 1]);
            }
        }
    }

    private void OnToolbarNextClicked(object sender, RoutedEventArgs e)
    {
        if (_selectedItem != null)
        {
            int idx = _messageItems.IndexOf(_selectedItem);
            if (idx < _messageItems.Count - 1)
            {
                ShowMessageFor(_messageItems[idx + 1]);
            }
        }
    }

    private void OnToolbarDeleteClicked(object sender, RoutedEventArgs e)
    {
        if (_selectedItem != null)
        {
            int idx = _messageItems.IndexOf(_selectedItem);
            _messageItems.Remove(_selectedItem);

            if (_messageItems.Count > 0)
            {
                int nextIdx = Math.Min(idx, _messageItems.Count - 1);
                ShowMessageFor(_messageItems[nextIdx]);
            }
            else
            {
                CloseModal();
            }
        }
    }

    private void OnToolbarForwardClicked(object sender, RoutedEventArgs e)
    {
        // Keep modal open or forward notification
    }

    private void OnToolbarPrintClicked(object sender, RoutedEventArgs e)
    {
        // Print message simulation
    }

    private void OnToolbarMarkUnreadClicked(object sender, RoutedEventArgs e)
    {
        if (_selectedItem != null)
        {
            _selectedItem.Status = "Unread";
        }
    }

    private void OnToolbarCommunicateClicked(object sender, RoutedEventArgs e)
    {
    }

    private void OnToolbarAddClicked(object sender, RoutedEventArgs e)
    {
    }

    private void OnLaunchAxioNoteClicked(object sender, RoutedEventArgs e)
    {
        // Launch AxioNote or switch to Patient Profile
        if (_selectedItem != null)
        {
            CloseModal();
            PatientSelected?.Invoke(this, _selectedItem.PatientName);
        }
    }
}
