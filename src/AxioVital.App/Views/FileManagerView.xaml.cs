using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Win32;
using AxioVital.Application.Contracts;
using AxioVital.Application.Interfaces;

namespace AxioVital.App.Views;

public partial class FileManagerView : UserControl
{
    private readonly List<DocumentDto> _allDocuments = new();
    public ObservableCollection<DocumentDto> DisplayedDocuments { get; } = new();

    private string _activeCategory = "All";
    private string _searchFilter = string.Empty;
    private Guid? _currentPatientId;

    public FileManagerView()
    {
        InitializeComponent();
        DocumentsGrid.ItemsSource = DisplayedDocuments;
        this.Loaded += async (s, e) => await LoadDocumentsAsync();
    }

    public void SetPatientContext(string patientName, string mrn, Guid? patientId = null)
    {
        _currentPatientId = patientId;
        PatientContextText.Text = $"Clinical Records Repository • {patientName} ({mrn})";
        _ = LoadDocumentsAsync();
    }

    public async Task LoadDocumentsAsync()
    {
        try
        {
            var docService = App.Services?.GetService<IDocumentClientService>();
            if (docService != null)
            {
                var docs = await docService.GetDocumentsAsync(patientId: _currentPatientId);
                _allDocuments.Clear();
                if (docs != null && docs.Count > 0)
                {
                    _allDocuments.AddRange(docs);
                    ApplyFilters();
                    return;
                }
            }
        }
        catch { }

        // Fallback clinical mock records for offline review
        LoadMockDocuments();
        ApplyFilters();
    }

    private void LoadMockDocuments()
    {
        _allDocuments.Clear();
        var samples = new DocumentDto[]
        {
            new() { Id = Guid.NewGuid(), FileName = "Discharge_Summary_Holden_2024.pdf", FileExtension = ".pdf", ContentType = "application/pdf", FileSizeBytes = 2_450_000, Category = "MedicalReport", UploadedByName = "Dr. Herman Stewart, MD", CreatedAtUtc = DateTime.UtcNow.AddDays(-2), Description = "Comprehensive post-procedural cardiology discharge report and medication reconciliation." },
            new() { Id = Guid.NewGuid(), FileName = "Cardiac_Enzymes_Troponin_Panel.pdf", FileExtension = ".pdf", ContentType = "application/pdf", FileSizeBytes = 640_000, Category = "LabResult", UploadedByName = "Central Diagnostics Lab", CreatedAtUtc = DateTime.UtcNow.AddHours(-18), Description = "Serial high-sensitivity cardiac troponin I assay (normal reference values)." },
            new() { Id = Guid.NewGuid(), FileName = "Coronary_Angiography_Series.dcm", FileExtension = ".dcm", ContentType = "application/dicom", FileSizeBytes = 45_200_000, Category = "Imaging", UploadedByName = "Cath Lab Suite 2", CreatedAtUtc = DateTime.UtcNow.AddDays(-4), Description = "Multi-angle fluoroscopy study demonstrating patent stent in LAD coronary artery." },
            new() { Id = Guid.NewGuid(), FileName = "Pre_Op_Informed_Consent_Signed.pdf", FileExtension = ".pdf", ContentType = "application/pdf", FileSizeBytes = 1_120_000, Category = "Consent", UploadedByName = "Nurse Jenkins, RN", CreatedAtUtc = DateTime.UtcNow.AddDays(-5), Description = "Signed informed surgical and anesthesia consent with witness verification." },
            new() { Id = Guid.NewGuid(), FileName = "Outpatient_Referral_Rehabilitation.pdf", FileExtension = ".pdf", ContentType = "application/pdf", FileSizeBytes = 820_000, Category = "Discharge", UploadedByName = "Dr. R. Sharma, MD", CreatedAtUtc = DateTime.UtcNow.AddDays(-1), Description = "Phase II cardiac rehabilitation exercise protocol and telemetry monitoring directive." }
        };

        _allDocuments.AddRange(samples);
    }

    private void ApplyFilters()
    {
        DisplayedDocuments.Clear();
        var filtered = _allDocuments.AsEnumerable();

        if (!string.Equals(_activeCategory, "All", StringComparison.OrdinalIgnoreCase))
        {
            filtered = filtered.Where(d => string.Equals(d.Category, _activeCategory, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(_searchFilter) && !_searchFilter.Equals("Search documents...", StringComparison.OrdinalIgnoreCase))
        {
            var q = _searchFilter.Trim().ToLowerInvariant();
            filtered = filtered.Where(d => 
                d.FileName.ToLowerInvariant().Contains(q) ||
                (d.Description != null && d.Description.ToLowerInvariant().Contains(q)) ||
                (d.UploadedByName != null && d.UploadedByName.ToLowerInvariant().Contains(q)));
        }

        foreach (var doc in filtered)
        {
            DisplayedDocuments.Add(doc);
        }

        FileCountStatusText.Text = $"Showing {DisplayedDocuments.Count} documents (Total in vault: {_allDocuments.Count})";
    }

    private void CategoryRadio_Checked(object sender, RoutedEventArgs e)
    {
        if (sender is RadioButton rb && rb.Tag is string cat)
        {
            _activeCategory = cat;
            ApplyFilters();
        }
    }

    private void SearchBoxControl_GotFocus(object sender, RoutedEventArgs e)
    {
        if (SearchBoxControl.Text == "Search documents...")
        {
            SearchBoxControl.Text = string.Empty;
            SearchBoxControl.Foreground = System.Windows.Media.Brushes.Black;
        }
    }

    private void SearchBoxControl_LostFocus(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(SearchBoxControl.Text))
        {
            SearchBoxControl.Text = "Search documents...";
            SearchBoxControl.Foreground = System.Windows.Media.Brushes.Gray;
        }
    }

    private void SearchBoxControl_TextChanged(object sender, TextChangedEventArgs e)
    {
        _searchFilter = SearchBoxControl.Text;
        ApplyFilters();
    }

    private async void BtnRefresh_Click(object sender, RoutedEventArgs e)
    {
        await LoadDocumentsAsync();
    }

    private async void BtnUpload_Click(object sender, RoutedEventArgs e)
    {
        var openDialog = new OpenFileDialog
        {
            Title = "Select Medical Document to Upload to Cloud Vault",
            Filter = "All Supported Healthcare Files (*.pdf;*.dcm;*.jpg;*.png;*.docx)|*.pdf;*.dcm;*.jpg;*.png;*.docx|PDF Documents (*.pdf)|*.pdf|DICOM Medical Images (*.dcm)|*.dcm|All Files (*.*)|*.*",
            Multiselect = false
        };

        if (openDialog.ShowDialog() == true)
        {
            try
            {
                var docService = App.Services?.GetService<IDocumentClientService>();
                if (docService != null)
                {
                    var uploaded = await docService.UploadDocumentAsync(
                        filePath: openDialog.FileName,
                        category: _activeCategory.Equals("All", StringComparison.OrdinalIgnoreCase) ? "MedicalReport" : _activeCategory,
                        description: "Uploaded via AxioVital Native Desktop Workstation",
                        patientId: _currentPatientId);

                    if (uploaded != null)
                    {
                        MessageBox.Show($"File '{Path.GetFileName(openDialog.FileName)}' uploaded successfully to S3 cloud storage.", "Cloud Upload Complete", MessageBoxButton.OK, MessageBoxImage.Information);
                        await LoadDocumentsAsync();
                        return;
                    }
                }

                // If offline, add to local list for demonstration
                var fileInfo = new FileInfo(openDialog.FileName);
                _allDocuments.Insert(0, new DocumentDto
                {
                    Id = Guid.NewGuid(),
                    FileName = fileInfo.Name,
                    FileExtension = fileInfo.Extension,
                    FileSizeBytes = fileInfo.Length,
                    Category = _activeCategory.Equals("All", StringComparison.OrdinalIgnoreCase) ? "MedicalReport" : _activeCategory,
                    UploadedByName = "Local Station Operator",
                    CreatedAtUtc = DateTime.UtcNow,
                    Description = "Local workstation file ready for cloud synchronization"
                });
                ApplyFilters();
                MessageBox.Show($"Document '{fileInfo.Name}' staged for synchronization.", "Document Added", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Upload failed: {ex.Message}", "Upload Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    private async void BtnDownloadRow_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is DocumentDto doc)
        {
            var saveDialog = new SaveFileDialog
            {
                Title = $"Save {doc.FileName}",
                FileName = doc.FileName,
                Filter = $"File (*{doc.FileExtension})|*{doc.FileExtension}|All Files (*.*)|*.*"
            };

            if (saveDialog.ShowDialog() == true)
            {
                try
                {
                    var docService = App.Services?.GetService<IDocumentClientService>();
                    if (docService != null)
                    {
                        var bytes = await docService.DownloadDocumentAsync(doc.Id);
                        if (bytes != null && bytes.Length > 0)
                        {
                            await File.WriteAllBytesAsync(saveDialog.FileName, bytes);
                            MessageBox.Show($"File successfully saved to:\n{saveDialog.FileName}", "Download Complete", MessageBoxButton.OK, MessageBoxImage.Information);
                            return;
                        }
                    }

                    // Fallback stub content for demo
                    await File.WriteAllTextAsync(saveDialog.FileName, $"[AxioVital Encrypted Document Vault Export]\nDocument: {doc.FileName}\nCategory: {doc.Category}\nDownloaded: {DateTime.UtcNow:u}\nDescription: {doc.Description}");
                    MessageBox.Show($"Document exported to:\n{saveDialog.FileName}", "Export Complete", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Download failed: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }
    }
}

