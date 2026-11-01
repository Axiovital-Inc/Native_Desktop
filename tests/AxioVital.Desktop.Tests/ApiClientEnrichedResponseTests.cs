using AxioVital.Desktop.Services;
using FluentAssertions;
using Moq;
using Moq.Protected;
using System;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace AxioVital.Desktop.Tests;

public class ApiClientEnrichedResponseTests
{
    private class TestDto
    {
        public string Name { get; set; } = string.Empty;
        public int Value { get; set; }
    }

    private static (ApiClient Client, Mock<HttpMessageHandler> HandlerMock) CreateClientWithMockHandler(HttpResponseMessage response)
    {
        var handlerMock = new Mock<HttpMessageHandler>(MockBehavior.Strict);
        handlerMock
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(response);

        var httpClient = new HttpClient(handlerMock.Object)
        {
            BaseAddress = new Uri("https://api.quantaforze.com/")
        };

        var factoryMock = new Mock<IHttpClientFactory>();
        factoryMock.Setup(f => f.CreateClient("AxioVitalApi")).Returns(httpClient);

        var client = new ApiClient(factoryMock.Object);
        return (client, handlerMock);
    }

    [Fact]
    public async Task GetWithResponseAsync_Success200_ReturnsSuccessApiResponse()
    {
        var json = "{\"name\":\"Bed A-101\",\"value\":42}";
        var httpResponse = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };

        var (client, _) = CreateClientWithMockHandler(httpResponse);

        var result = await client.GetWithResponseAsync<TestDto>("api/v1/test");

        result.Should().NotBeNull();
        result.IsSuccess.Should().BeTrue();
        result.StatusCode.Should().Be(200);
        result.Data.Should().NotBeNull();
        result.Data!.Name.Should().Be("Bed A-101");
        result.Data.Value.Should().Be(42);
        result.ErrorMessage.Should().BeNull();
    }

    [Fact]
    public async Task PostWithResponseAsync_BadRequest400_ParsesProblemDetailsAndValidationErrors()
    {
        var json = @"{
            ""title"": ""One or more validation errors occurred."",
            ""status"": 400,
            ""detail"": ""Patient transfer target is invalid."",
            ""errors"": {
                ""ToWard"": [""The ToWard field is required."", ""Ward must exist in department.""],
                ""PatientId"": [""Patient must be in active admitted status.""]
            }
        }";

        var httpResponse = new HttpResponseMessage(HttpStatusCode.BadRequest)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };

        var (client, _) = CreateClientWithMockHandler(httpResponse);

        var result = await client.PostWithResponseAsync<object, TestDto>("api/v1/beds/transfers", new { });

        result.Should().NotBeNull();
        result.IsSuccess.Should().BeFalse();
        result.StatusCode.Should().Be(400);
        result.ErrorMessage.Should().Be("Patient transfer target is invalid.");
        result.ValidationErrors.Should().NotBeNull();
        result.ValidationErrors!.Should().ContainKey("ToWard");
        result.ValidationErrors!["ToWard"].Should().HaveCount(2);
        result.ValidationErrors!.Should().ContainKey("PatientId");
    }

    [Fact]
    public async Task GetWithResponseAsync_Unauthorized401_FiresEventAndReturnsFailure()
    {
        var httpResponse = new HttpResponseMessage(HttpStatusCode.Unauthorized);
        var (client, _) = CreateClientWithMockHandler(httpResponse);

        bool eventFired = false;
        client.UnauthorizedResponseReceived += (s, e) => eventFired = true;

        var result = await client.GetWithResponseAsync<TestDto>("api/v1/secure-data");

        result.Should().NotBeNull();
        result.IsSuccess.Should().BeFalse();
        result.StatusCode.Should().Be(401);
        result.ErrorMessage.Should().Contain("session expired");
        eventFired.Should().BeTrue();
    }

    [Fact]
    public async Task GetWithResponseAsync_InternalServerError_SanitizesStackTraces()
    {
        var json = @"{
            ""detail"": ""System.ThrowHelper.ThrowArgumentNullException at AxioVital.Domain.Entities.Bed.Update() line 45""
        }";

        var httpResponse = new HttpResponseMessage(HttpStatusCode.InternalServerError)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };

        var (client, _) = CreateClientWithMockHandler(httpResponse);

        var result = await client.GetWithResponseAsync<TestDto>("api/v1/faulty");

        result.Should().NotBeNull();
        result.IsSuccess.Should().BeFalse();
        result.StatusCode.Should().Be(500);
        result.ErrorMessage.Should().NotContain("System.ThrowHelper");
        result.ErrorMessage.Should().Contain("unexpected error");
    }
}

