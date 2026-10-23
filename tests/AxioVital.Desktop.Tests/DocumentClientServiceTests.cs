using AxioVital.Desktop.Models.Contracts;
using AxioVital.Desktop.Services;
using FluentAssertions;
using Moq;
using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace AxioVital.Desktop.Tests;

public class DocumentClientServiceTests
{
    private readonly Mock<IApiClient> _mockApiClient;
    private readonly DocumentClientService _documentService;

    public DocumentClientServiceTests()
    {
        _mockApiClient = new Mock<IApiClient>();
        _documentService = new DocumentClientService(_mockApiClient.Object);
    }

    [Fact]
    public async Task GetDocumentsAsync_QueriesDocumentsEndpoint_AndReturnsDocumentList()
    {
        var patientId = Guid.NewGuid();
        var documents = new List<DocumentDto>
        {
            new()
            {
                Id = Guid.NewGuid(),
                PatientId = patientId,
                FileName = "Operative_Report.pdf",
                ContentType = "application/pdf",
                Category = "Clinical",
                FileSizeBytes = 1024
            },
            new()
            {
                Id = Guid.NewGuid(),
                PatientId = patientId,
                FileName = "Chest_XRay.dcm",
                ContentType = "application/dicom",
                Category = "Radiology",
                FileSizeBytes = 20480
            }
        };

        _mockApiClient
            .Setup(c => c.GetAsync<List<DocumentDto>>(It.Is<string>(s => s.Contains("api/documents")), It.IsAny<CancellationToken>()))
            .ReturnsAsync(documents);

        var result = await _documentService.GetDocumentsAsync(patientId: patientId, category: "Clinical");

        result.Should().NotBeNull();
        result.Should().HaveCount(2);
        result[0].FileName.Should().Be("Operative_Report.pdf");
        result[1].FileName.Should().Be("Chest_XRay.dcm");
    }

    [Fact]
    public async Task DownloadDocumentAsync_CallsDownloadEndpoint_AndReturnsBytes()
    {
        var docId = Guid.NewGuid();
        var expectedBytes = new byte[] { 0x25, 0x50, 0x44, 0x46 }; // %PDF

        _mockApiClient
            .Setup(c => c.GetByteArrayAsync($"api/documents/{docId}/download", It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedBytes);

        var result = await _documentService.DownloadDocumentAsync(docId);

        result.Should().NotBeNull();
        result.Should().BeEquivalentTo(expectedBytes);
    }

    [Fact]
    public async Task DeleteDocumentAsync_CallsDeleteEndpoint_AndReturnsTrue()
    {
        var docId = Guid.NewGuid();

        _mockApiClient
            .Setup(c => c.DeleteAsync($"api/documents/{docId}", It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var result = await _documentService.DeleteDocumentAsync(docId);

        result.Should().BeTrue();
    }

    [Fact]
    public async Task UploadDocumentAsync_WhenFileDoesNotExist_ReturnsNull()
    {
        var nonExistentPath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.txt");

        var result = await _documentService.UploadDocumentAsync(nonExistentPath, "Clinical");

        result.Should().BeNull();
    }

    [Fact]
    public async Task UploadDocumentAsync_WhenFileExists_PostsMultipartContent()
    {
        var tempFile = Path.Combine(Path.GetTempPath(), $"axio_test_upload_{Guid.NewGuid():N}.txt");
        await File.WriteAllTextAsync(tempFile, "Sample clinical content");

        try
        {
            var expectedDto = new DocumentDto
            {
                Id = Guid.NewGuid(),
                FileName = Path.GetFileName(tempFile),
                ContentType = "text/plain",
                Category = "Clinical",
                FileSizeBytes = 23
            };

            _mockApiClient
                .Setup(c => c.PostMultipartAsync<DocumentDto>("api/documents/upload", It.IsAny<MultipartFormDataContent>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(expectedDto);

            var result = await _documentService.UploadDocumentAsync(tempFile, "Clinical", "Test note");

            result.Should().NotBeNull();
            result!.FileName.Should().Be(Path.GetFileName(tempFile));
            result.Category.Should().Be("Clinical");
        }
        finally
        {
            if (File.Exists(tempFile))
            {
                File.Delete(tempFile);
            }
        }
    }
}
