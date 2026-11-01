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

public class SecondaryClinicalClientServicesTests
{
    private readonly Mock<IApiClient> _mockApiClient = new();

    // ────────────────────── BedClientService Tests ──────────────────────
    [Fact]
    public async Task BedClientService_TransferBedAsync_DispatchesPostWithResponse()
    {
        var patientId = Guid.NewGuid();
        var request = new CreateBedTransferRequest
        {
            PatientId = patientId,
            ToDepartment = "Cardiology",
            ToWard = "Ward 4B",
            PerformedBy = "Dr. Adams"
        };

        var expectedDto = new BedTransferDto
        {
            Id = Guid.NewGuid(),
            PatientId = patientId,
            PatientName = "John Smith",
            ToDepartment = "Cardiology",
            ToWard = "Ward 4B"
        };

        _mockApiClient
            .Setup(c => c.PostWithResponseAsync<CreateBedTransferRequest, BedTransferDto>(
                "api/v1/beds/transfers",
                request,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(ApiResponse<BedTransferDto>.Success(expectedDto, 201));

        var sut = new BedClientService(_mockApiClient.Object);
        var result = await sut.TransferBedAsync(request);

        result.Should().NotBeNull();
        result.IsSuccess.Should().BeTrue();
        result.StatusCode.Should().Be(201);
        result.Data.Should().NotBeNull();
        result.Data!.PatientName.Should().Be("John Smith");
        result.Data.ToDepartment.Should().Be("Cardiology");
    }

    [Fact]
    public async Task BedClientService_GetBedsAsync_FormatsQueryCorrectly()
    {
        var beds = new List<BedDto>
        {
            new() { Id = Guid.NewGuid(), BedNumber = "B-101", Department = "Cardiology", Ward = "Ward 4B", Status = "Available" },
            new() { Id = Guid.NewGuid(), BedNumber = "B-102", Department = "Cardiology", Ward = "Ward 4B", Status = "Occupied" }
        };

        _mockApiClient
            .Setup(c => c.GetAsync<List<BedDto>>(
                It.Is<string>(s => s.Contains("department=Cardiology") && s.Contains("status=Available")),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(beds);

        var sut = new BedClientService(_mockApiClient.Object);
        var result = await sut.GetBedsAsync(department: "Cardiology", status: "Available");

        result.Should().NotBeNull();
        result.Should().HaveCount(2);
        result[0].BedNumber.Should().Be("B-101");
    }

    // ────────────────────── AppointmentClientService Tests ──────────────────────
    [Fact]
    public async Task AppointmentClientService_RescheduleAppointmentAsync_DispatchesPatchWithResponse()
    {
        var apptId = Guid.NewGuid();
        var newStart = DateTime.UtcNow.AddDays(2);
        var newEnd = newStart.AddMinutes(30);

        var req = new RescheduleAppointmentRequest
        {
            NewStartUtc = newStart,
            NewEndUtc = newEnd,
            Reason = "Patient schedule conflict"
        };

        var expectedDto = new AppointmentDto
        {
            Id = apptId,
            PatientName = "Alice Wonder",
            ScheduledStartUtc = newStart,
            ScheduledEndUtc = newEnd,
            Status = "Rescheduled"
        };

        _mockApiClient
            .Setup(c => c.PatchWithResponseAsync<RescheduleAppointmentRequest, AppointmentDto>(
                $"api/v1/appointments/{apptId}/reschedule",
                req,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(ApiResponse<AppointmentDto>.Success(expectedDto, 200));

        var sut = new AppointmentClientService(_mockApiClient.Object);
        var result = await sut.RescheduleAppointmentAsync(apptId, req);

        result.Should().NotBeNull();
        result.IsSuccess.Should().BeTrue();
        result.Data.Should().NotBeNull();
        result.Data!.Status.Should().Be("Rescheduled");
        result.Data.ScheduledStartUtc.Should().Be(newStart);
    }

    [Fact]
    public async Task AppointmentClientService_GetRescheduleRequestsAsync_ReturnsList()
    {
        var requests = new List<AppointmentRescheduleRequestDto>
        {
            new() { Id = Guid.NewGuid(), RequestNumber = "RESCH-001", PatientName = "Rahul Patel", Status = "Pending" }
        };

        _mockApiClient
            .Setup(c => c.GetAsync<List<AppointmentRescheduleRequestDto>>(
                "api/v1/appointments/reschedule-requests?status=Pending",
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(requests);

        var sut = new AppointmentClientService(_mockApiClient.Object);
        var result = await sut.GetRescheduleRequestsAsync(status: "Pending");

        result.Should().NotBeNull();
        result.Should().HaveCount(1);
        result[0].RequestNumber.Should().Be("RESCH-001");
    }

    // ────────────────────── CarePathwayClientService Tests ──────────────────────
    [Fact]
    public async Task CarePathwayClientService_GetCasesAndUpdateStatus_Flow()
    {
        var caseId = Guid.NewGuid();
        var cases = new List<CarePathwayCaseDto>
        {
            new() { Id = caseId, AccessionNumber = "XR-21-001", PatientName = "Chloe", Status = "Ordered" }
        };

        _mockApiClient
            .Setup(c => c.GetAsync<List<CarePathwayCaseDto>>(
                It.Is<string>(s => s.StartsWith("api/v1/clinical/pathways")),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(cases);

        var updateReq = new UpdateCarePathwayStatusRequest { Status = "Completed" };
        var updatedDto = new CarePathwayCaseDto { Id = caseId, AccessionNumber = "XR-21-001", Status = "Completed" };

        _mockApiClient
            .Setup(c => c.PatchWithResponseAsync<UpdateCarePathwayStatusRequest, CarePathwayCaseDto>(
                $"api/v1/clinical/pathways/{caseId}/status",
                updateReq,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(ApiResponse<CarePathwayCaseDto>.Success(updatedDto, 200));

        var sut = new CarePathwayClientService(_mockApiClient.Object);

        var retrieved = await sut.GetCarePathwayCasesAsync();
        retrieved.Should().HaveCount(1);
        retrieved[0].Status.Should().Be("Ordered");

        var updateResult = await sut.UpdateCaseStatusAsync(caseId, updateReq);
        updateResult.IsSuccess.Should().BeTrue();
        updateResult.Data!.Status.Should().Be("Completed");
    }

    // ────────────────────── QualityMeasureClientService Tests ──────────────────────
    [Fact]
    public async Task QualityMeasureClientService_GetAttendancesAndAgeSummary()
    {
        var attendances = new List<QualityMeasureAttendanceDto>
        {
            new() { Id = Guid.NewGuid(), AttendanceNumber = "759556", Gender = "Female", AgeBand = "18-35", Diagnosis1 = "Assault" },
            new() { Id = Guid.NewGuid(), AttendanceNumber = "759562", Gender = "Male", AgeBand = "36-50", Diagnosis1 = "Laceration" }
        };

        _mockApiClient
            .Setup(c => c.GetAsync<List<QualityMeasureAttendanceDto>>(
                "api/v1/clinical/quality-measures/attendances?limit=100&offset=0",
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(attendances);

        var summaries = new List<AgeBandSummaryDto>
        {
            new() { AgeBand = "18-35", FemaleCount = 1, MaleCount = 0 },
            new() { AgeBand = "36-50", FemaleCount = 0, MaleCount = 1 }
        };

        _mockApiClient
            .Setup(c => c.GetAsync<List<AgeBandSummaryDto>>(
                "api/v1/clinical/quality-measures/age-band-summary",
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(summaries);

        var sut = new QualityMeasureClientService(_mockApiClient.Object);

        var attResult = await sut.GetAttendancesAsync(limit: 100, offset: 0);
        attResult.Should().HaveCount(2);

        var sumResult = await sut.GetAgeBandSummaryAsync();
        sumResult.Should().HaveCount(2);
        sumResult[0].TotalCount.Should().Be(1);
    }
}

