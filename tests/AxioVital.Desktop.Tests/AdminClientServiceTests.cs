using AxioVital.Desktop.Models.Contracts;
using AxioVital.Desktop.Services;
using FluentAssertions;
using Moq;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace AxioVital.Desktop.Tests;

public class AdminClientServiceTests
{
    private readonly Mock<IApiClient> _mockApiClient;
    private readonly AdminClientService _adminService;

    public AdminClientServiceTests()
    {
        _mockApiClient = new Mock<IApiClient>();
        _adminService = new AdminClientService(_mockApiClient.Object);
    }

    [Fact]
    public async Task GetSecurityEventsAsync_ReturnsEventsList()
    {
        var events = new List<SecurityEventDto>
        {
            new()
            {
                Id = Guid.NewGuid(),
                EventType = "LOGINSUCCESS",
                ActorEmail = "admin@axiovital.local",
                TimestampUtc = DateTime.UtcNow
            }
        };

        _mockApiClient
            .Setup(c => c.GetAsync<List<SecurityEventDto>>(It.Is<string>(s => s.Contains("api/v1/admin/security-events")), It.IsAny<CancellationToken>()))
            .ReturnsAsync(events);

        var result = await _adminService.GetSecurityEventsAsync();

        result.Should().NotBeNull();
        result.Should().HaveCount(1);
        result[0].EventType.Should().Be("LOGINSUCCESS");
        result[0].ActorEmail.Should().Be("admin@axiovital.local");
    }

    [Fact]
    public async Task GetSecurityEventsAsync_WhenApiReturnsNull_ReturnsEmptyList()
    {
        _mockApiClient
            .Setup(c => c.GetAsync<List<SecurityEventDto>>(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((List<SecurityEventDto>?)null);

        var result = await _adminService.GetSecurityEventsAsync();

        result.Should().NotBeNull();
        result.Should().BeEmpty();
    }

    [Fact]
    public async Task GetSecurityEventsAsync_WhenExceptionThrown_ReturnsEmptyList()
    {
        _mockApiClient
            .Setup(c => c.GetAsync<List<SecurityEventDto>>(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("Forbidden"));

        var result = await _adminService.GetSecurityEventsAsync();

        result.Should().NotBeNull();
        result.Should().BeEmpty();
    }
}

