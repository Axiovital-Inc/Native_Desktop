using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AxioVital.Application.Contracts;
using AxioVital.Application.Interfaces;
using AxioVital.Infrastructure.Services;
using FluentAssertions;
using Moq;
using Xunit;

namespace AxioVital.Tests;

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
    public async Task GetPatientsAsync_ReturnsListFromApi()
    {
        // Arrange
        var mockPatients = new List<PatientDto>
        {
            new() { Id = Guid.NewGuid(), FirstName = "James", LastName = "Holden", MedicalRecordNumber = "MRN-1001" },
            new() { Id = Guid.NewGuid(), FirstName = "Naomi", LastName = "Nagata", MedicalRecordNumber = "MRN-1002" }
        };

        _mockApiClient
            .Setup(c => c.GetAsync<List<PatientDto>>("api/v1/patients?limit=100", It.IsAny<CancellationToken>()))
            .ReturnsAsync(mockPatients);

        // Act
        var result = await _patientService.GetPatientsAsync();

        // Assert
        result.Should().HaveCount(2);
        result[0].FullName.Should().Be("James Holden");
        result[1].FullName.Should().Be("Naomi Nagata");
    }

    [Fact]
    public async Task CreatePatientAsync_SendsRequestAndReturnsPatient()
    {
        // Arrange
        var createReq = new PatientCreateRequest
        {
            FirstName = "Amos",
            LastName = "Burton",
            MedicalRecordNumber = "MRN-1003",
            DateOfBirth = new DateTime(1980, 5, 20)
        };

        var expectedDto = new PatientDto
        {
            Id = Guid.NewGuid(),
            FirstName = "Amos",
            LastName = "Burton",
            MedicalRecordNumber = "MRN-1003",
            DateOfBirth = createReq.DateOfBirth
        };

        _mockApiClient
            .Setup(c => c.PostAsync<PatientCreateRequest, PatientDto>("api/v1/patients", createReq, It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedDto);

        // Act
        var result = await _patientService.CreatePatientAsync(createReq);

        // Assert
        result.Should().NotBeNull();
        result!.FullName.Should().Be("Amos Burton");
        result.MedicalRecordNumber.Should().Be("MRN-1003");
    }
}

