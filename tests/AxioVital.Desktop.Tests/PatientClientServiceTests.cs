using AxioVital.Desktop.Models.Contracts;
using AxioVital.Desktop.Services;
using FluentAssertions;
using Moq;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace AxioVital.Desktop.Tests;

public class PatientClientServiceTests
{
    private readonly Mock<IApiClient> _mockApiClient;
    private readonly PatientClientService _patientService;

    public PatientClientServiceTests()
    {
        _mockApiClient = new Mock<IApiClient>();
        _patientService = new PatientClientService(_mockApiClient.Object);
    }

    [Fact]
    public async Task GetPatientsAsync_CallsApiEndpoint_AndReturnsPatientList()
    {
        var patients = new List<PatientDto>
        {
            new() { Id = Guid.NewGuid(), FirstName = "John", LastName = "Doe", MedicalRecordNumber = "AVX-123456" },
            new() { Id = Guid.NewGuid(), FirstName = "Jane", LastName = "Smith", MedicalRecordNumber = "AVX-654321" }
        };

        _mockApiClient
            .Setup(c => c.GetAsync<List<PatientDto>>(It.Is<string>(s => s.StartsWith("api/v1/patients")), It.IsAny<CancellationToken>()))
            .ReturnsAsync(patients);

        var result = await _patientService.GetPatientsAsync();

        result.Should().NotBeNull();
        result.Should().HaveCount(2);
        result[0].FullName.Should().Be("John Doe");
        result[1].FullName.Should().Be("Jane Smith");
    }

    [Fact]
    public async Task GetPatientByIdAsync_QueriesEndpointWithId_AndReturnsPatient()
    {
        var patientId = Guid.NewGuid();
        var patient = new PatientDto
        {
            Id = patientId,
            FirstName = "Marcus",
            LastName = "Brody",
            MedicalRecordNumber = "AVX-998877",
            Department = "Emergency"
        };

        _mockApiClient
            .Setup(c => c.GetAsync<PatientDto>($"api/v1/patients/{patientId}", It.IsAny<CancellationToken>()))
            .ReturnsAsync(patient);

        var result = await _patientService.GetPatientByIdAsync(patientId);

        result.Should().NotBeNull();
        result!.Id.Should().Be(patientId);
        result.FirstName.Should().Be("Marcus");
        result.Department.Should().Be("Emergency");
    }

    [Fact]
    public async Task CreatePatientAsync_PostsCreateRequest_AndReturnsCreatedPatient()
    {
        var createRequest = new PatientCreateRequest
        {
            FirstName = "Eleanor",
            LastName = "Vance",
            DateOfBirth = new DateTime(1989, 2, 14, 0, 0, 0, DateTimeKind.Utc),
            Gender = "Female",
            PhoneNumber = "555-222-3333"
        };

        var createdPatient = new PatientDto
        {
            Id = Guid.NewGuid(),
            FirstName = "Eleanor",
            LastName = "Vance",
            MedicalRecordNumber = "AVX-112233",
            DateOfBirth = createRequest.DateOfBirth,
            Gender = "Female",
            PhoneNumber = "555-222-3333"
        };

        _mockApiClient
            .Setup(c => c.PostAsync<PatientCreateRequest, PatientDto>("api/v1/patients", createRequest, It.IsAny<CancellationToken>()))
            .ReturnsAsync(createdPatient);

        var result = await _patientService.CreatePatientAsync(createRequest);

        result.Should().NotBeNull();
        result!.FullName.Should().Be("Eleanor Vance");
        result.MedicalRecordNumber.Should().Be("AVX-112233");
    }

    [Fact]
    public async Task GetPatientsAsync_WhenApiReturnsNull_ReturnsEmptyListWithoutCrashing()
    {
        _mockApiClient
            .Setup(c => c.GetAsync<List<PatientDto>>(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((List<PatientDto>?)null);

        var result = await _patientService.GetPatientsAsync();

        result.Should().NotBeNull();
        result.Should().BeEmpty();
    }

    [Fact]
    public async Task UpdatePatientAsync_PatchesPatient_AndReturnsUpdatedPatient()
    {
        var patientId = Guid.NewGuid();
        var updateRequest = new PatientUpdateRequest
        {
            FirstName = "Eleanor",
            LastName = "Vance-Updated",
            Department = "Cardiology"
        };

        var updatedPatient = new PatientDto
        {
            Id = patientId,
            FirstName = "Eleanor",
            LastName = "Vance-Updated",
            MedicalRecordNumber = "AVX-112233",
            Department = "Cardiology"
        };

        _mockApiClient
            .Setup(c => c.PatchAsync<PatientUpdateRequest, PatientDto>($"api/v1/patients/{patientId}", updateRequest, It.IsAny<CancellationToken>()))
            .ReturnsAsync(updatedPatient);

        var result = await _patientService.UpdatePatientAsync(patientId, updateRequest);

        result.Should().NotBeNull();
        result!.LastName.Should().Be("Vance-Updated");
        result.Department.Should().Be("Cardiology");
    }

    [Fact]
    public async Task UpdatePatientAsync_WhenApiFails_ReturnsNull()
    {
        var patientId = Guid.NewGuid();
        var updateRequest = new PatientUpdateRequest { FirstName = "Marcus" };

        _mockApiClient
            .Setup(c => c.PatchAsync<PatientUpdateRequest, PatientDto>(It.IsAny<string>(), updateRequest, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("Server error"));

        var result = await _patientService.UpdatePatientAsync(patientId, updateRequest);

        result.Should().BeNull();
    }
}
