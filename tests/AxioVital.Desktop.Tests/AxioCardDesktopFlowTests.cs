using AxioVital.Desktop.Models.Contracts.Boundaries;
using AxioVital.Desktop.Services.Boundaries;
using FluentAssertions;
using Moq;
using Xunit;

namespace AxioVital.Desktop.Tests;

/// <summary>
/// Unit tests for Phase 2 Desktop Flow:
/// CARD NOT PRESENT → CARD DETECTED → CARD READ → CARD SESSION → CARD AUTHENTICATION → DEVICE TRUST → NEXT AUTHENTICATION STEP
/// </summary>
public class AxioCardDesktopFlowTests
{
    private readonly Mock<IAxioCardClient> _mockCardClient = new();
    private readonly Mock<ISecureSessionClient> _mockSessionClient = new();
    private readonly Mock<IDesktopCardAuthenticationClient> _mockAuthClient = new();
    private readonly Mock<IDesktopDeviceTrustClient> _mockTrustClient = new();

    private AxioCardDesktopFlowCoordinator CreateCoordinator()
    {
        return new AxioCardDesktopFlowCoordinator(
            _mockCardClient.Object,
            _mockSessionClient.Object,
            _mockAuthClient.Object,
            _mockTrustClient.Object);
    }

    [Fact]
    public void InitialState_ShouldBeCardNotPresent()
    {
        var coordinator = CreateCoordinator();
        coordinator.CurrentState.Should().Be(AxioCardDesktopState.CardNotPresent);
        coordinator.CurrentCardId.Should().BeNull();
        coordinator.CurrentSessionId.Should().BeNull();
        coordinator.CurrentDeviceId.Should().BeNull();
    }

    [Fact]
    public async Task DetectCard_WhenCardAbsent_StaysInCardNotPresent_AndReturnsFailure()
    {
        _mockCardClient.Setup(c => c.IsCardAttachedAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var coordinator = CreateCoordinator();
        var result = await coordinator.DetectCardAsync();

        result.IsSuccess.Should().BeFalse();
        result.State.Should().Be(AxioCardDesktopState.CardNotPresent);
        coordinator.CurrentState.Should().Be(AxioCardDesktopState.CardNotPresent);
    }

    [Fact]
    public async Task DetectCard_WhenCardPresent_TransitionsToCardDetected()
    {
        _mockCardClient.Setup(c => c.IsCardAttachedAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var coordinator = CreateCoordinator();
        var result = await coordinator.DetectCardAsync();

        result.IsSuccess.Should().BeTrue();
        result.State.Should().Be(AxioCardDesktopState.CardDetected);
        coordinator.CurrentState.Should().Be(AxioCardDesktopState.CardDetected);
    }

    [Fact]
    public async Task ReadCard_WhenSuccessful_TransitionsToCardRead()
    {
        _mockCardClient.Setup(c => c.IsCardAttachedAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _mockCardClient.Setup(c => c.ReadCardDataAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CardReadClientDto("CARD-SN-12345", true, null, DateTime.UtcNow));

        var coordinator = CreateCoordinator();
        await coordinator.DetectCardAsync();
        var result = await coordinator.ReadCardAsync();

        result.IsSuccess.Should().BeTrue();
        result.State.Should().Be(AxioCardDesktopState.CardRead);
        result.CardIdentifier.Should().Be("CARD-SN-12345");
        coordinator.CurrentCardId.Should().Be("CARD-SN-12345");
    }

    [Fact]
    public async Task ReadCard_WhenFailed_TransitionsToFailed()
    {
        _mockCardClient.Setup(c => c.IsCardAttachedAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _mockCardClient.Setup(c => c.ReadCardDataAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CardReadClientDto(string.Empty, false, null, DateTime.UtcNow, "Physical read error"));

        var coordinator = CreateCoordinator();
        await coordinator.DetectCardAsync();
        var result = await coordinator.ReadCardAsync();

        result.IsSuccess.Should().BeFalse();
        result.State.Should().Be(AxioCardDesktopState.Failed);
        coordinator.CurrentState.Should().Be(AxioCardDesktopState.Failed);
    }

    [Fact]
    public async Task EstablishSession_WhenSuccessful_TransitionsToCardSession()
    {
        _mockCardClient.Setup(c => c.IsCardAttachedAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _mockCardClient.Setup(c => c.ReadCardDataAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CardReadClientDto("CARD-SN-12345", true, null, DateTime.UtcNow));
        _mockSessionClient.Setup(s => s.EstablishSessionAsync("CARD-SN-12345", It.IsAny<CancellationToken>()))
            .ReturnsAsync("SES-998877");

        var coordinator = CreateCoordinator();
        await coordinator.DetectCardAsync();
        await coordinator.ReadCardAsync();
        var result = await coordinator.EstablishSessionAsync();

        result.IsSuccess.Should().BeTrue();
        result.State.Should().Be(AxioCardDesktopState.CardSession);
        result.SessionId.Should().Be("SES-998877");
        coordinator.CurrentSessionId.Should().Be("SES-998877");
    }

    [Fact]
    public async Task EstablishSession_WhenFailed_TransitionsToFailed()
    {
        _mockCardClient.Setup(c => c.IsCardAttachedAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _mockCardClient.Setup(c => c.ReadCardDataAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CardReadClientDto("CARD-SN-12345", true, null, DateTime.UtcNow));
        _mockSessionClient.Setup(s => s.EstablishSessionAsync("CARD-SN-12345", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Session handshake failed."));

        var coordinator = CreateCoordinator();
        await coordinator.DetectCardAsync();
        await coordinator.ReadCardAsync();
        var result = await coordinator.EstablishSessionAsync();

        result.IsSuccess.Should().BeFalse();
        result.State.Should().Be(AxioCardDesktopState.Failed);
        coordinator.CurrentState.Should().Be(AxioCardDesktopState.Failed);
    }

    [Fact]
    public async Task AuthenticateCard_WhenFailed_TransitionsToFailed_AndNeverProceedsToDeviceTrust()
    {
        _mockCardClient.Setup(c => c.IsCardAttachedAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _mockCardClient.Setup(c => c.ReadCardDataAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CardReadClientDto("CARD-SN-12345", true, null, DateTime.UtcNow));
        _mockSessionClient.Setup(s => s.EstablishSessionAsync("CARD-SN-12345", It.IsAny<CancellationToken>()))
            .ReturnsAsync("SES-998877");
        _mockAuthClient.Setup(a => a.AuthenticateCardAsync("CARD-SN-12345", "SES-998877", "WRONG_PROOF", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CardAuthenticationClientResult(false, "CARD-SN-12345", "SES-998877", "Invalid card cryptographic challenge", DateTime.UtcNow));

        var coordinator = CreateCoordinator();
        await coordinator.DetectCardAsync();
        await coordinator.ReadCardAsync();
        await coordinator.EstablishSessionAsync();
        var result = await coordinator.AuthenticateCardAsync("WRONG_PROOF");

        result.IsSuccess.Should().BeFalse();
        result.State.Should().Be(AxioCardDesktopState.Failed);
        coordinator.CurrentState.Should().Be(AxioCardDesktopState.Failed);

        // Verify Device Trust is never called on authentication failure
        _mockTrustClient.Verify(t => t.EvaluateDeviceTrustAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task AuthenticateCard_WhenSuccessful_TransitionsToCardAuthentication()
    {
        _mockCardClient.Setup(c => c.IsCardAttachedAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _mockCardClient.Setup(c => c.ReadCardDataAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CardReadClientDto("CARD-SN-12345", true, null, DateTime.UtcNow));
        _mockSessionClient.Setup(s => s.EstablishSessionAsync("CARD-SN-12345", It.IsAny<CancellationToken>()))
            .ReturnsAsync("SES-998877");
        _mockAuthClient.Setup(a => a.AuthenticateCardAsync("CARD-SN-12345", "SES-998877", "VALID_PROOF", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CardAuthenticationClientResult(true, "CARD-SN-12345", "SES-998877", null, DateTime.UtcNow));

        var coordinator = CreateCoordinator();
        await coordinator.DetectCardAsync();
        await coordinator.ReadCardAsync();
        await coordinator.EstablishSessionAsync();
        var result = await coordinator.AuthenticateCardAsync("VALID_PROOF");

        result.IsSuccess.Should().BeTrue();
        result.State.Should().Be(AxioCardDesktopState.CardAuthentication);
        coordinator.CurrentState.Should().Be(AxioCardDesktopState.CardAuthentication);
    }

    [Fact]
    public async Task EvaluateDeviceTrust_WhenFailed_TransitionsToFailed_AndNeverProceedsToNextStep()
    {
        _mockCardClient.Setup(c => c.IsCardAttachedAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _mockCardClient.Setup(c => c.ReadCardDataAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CardReadClientDto("CARD-SN-12345", true, null, DateTime.UtcNow));
        _mockSessionClient.Setup(s => s.EstablishSessionAsync("CARD-SN-12345", It.IsAny<CancellationToken>()))
            .ReturnsAsync("SES-998877");
        _mockAuthClient.Setup(a => a.AuthenticateCardAsync("CARD-SN-12345", "SES-998877", "VALID_PROOF", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CardAuthenticationClientResult(true, "CARD-SN-12345", "SES-998877", null, DateTime.UtcNow));
        _mockTrustClient.Setup(t => t.EvaluateDeviceTrustAsync("DEV-UNTRUSTED", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DeviceTrustClientEvaluation(false, "DEV-UNTRUSTED", "REVOKED", "TPM certificate revoked", DateTime.UtcNow));

        var coordinator = CreateCoordinator();
        await coordinator.DetectCardAsync();
        await coordinator.ReadCardAsync();
        await coordinator.EstablishSessionAsync();
        await coordinator.AuthenticateCardAsync("VALID_PROOF");
        var result = await coordinator.EvaluateDeviceTrustAsync("DEV-UNTRUSTED");

        result.IsSuccess.Should().BeFalse();
        result.State.Should().Be(AxioCardDesktopState.Failed);
        coordinator.CurrentState.Should().Be(AxioCardDesktopState.Failed);

        // Attempting to advance from Failed throws InvalidOperationException
        var act = () => coordinator.TransitionToNextAuthenticationStepAsync();
        await act.Should().ThrowAsync<InvalidOperationException>();
    }

    [Fact]
    public async Task FullFlow_Success_ReachesNextAuthenticationStep()
    {
        _mockCardClient.Setup(c => c.IsCardAttachedAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _mockCardClient.Setup(c => c.ReadCardDataAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CardReadClientDto("CARD-SN-12345", true, null, DateTime.UtcNow));
        _mockSessionClient.Setup(s => s.EstablishSessionAsync("CARD-SN-12345", It.IsAny<CancellationToken>()))
            .ReturnsAsync("SES-998877");
        _mockAuthClient.Setup(a => a.AuthenticateCardAsync("CARD-SN-12345", "SES-998877", "VALID_PROOF", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CardAuthenticationClientResult(true, "CARD-SN-12345", "SES-998877", null, DateTime.UtcNow));
        _mockTrustClient.Setup(t => t.EvaluateDeviceTrustAsync("DEV-TRUSTED-01", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DeviceTrustClientEvaluation(true, "DEV-TRUSTED-01", "HARDWARE_TPM_VERIFIED", null, DateTime.UtcNow));

        var coordinator = CreateCoordinator();

        // 1. Detect
        var r1 = await coordinator.DetectCardAsync();
        r1.State.Should().Be(AxioCardDesktopState.CardDetected);

        // 2. Read
        var r2 = await coordinator.ReadCardAsync();
        r2.State.Should().Be(AxioCardDesktopState.CardRead);

        // 3. Session
        var r3 = await coordinator.EstablishSessionAsync();
        r3.State.Should().Be(AxioCardDesktopState.CardSession);

        // 4. Authenticate
        var r4 = await coordinator.AuthenticateCardAsync("VALID_PROOF");
        r4.State.Should().Be(AxioCardDesktopState.CardAuthentication);

        // 5. Device Trust
        var r5 = await coordinator.EvaluateDeviceTrustAsync("DEV-TRUSTED-01");
        r5.State.Should().Be(AxioCardDesktopState.DeviceTrust);

        // 6. Next Step
        var r6 = await coordinator.TransitionToNextAuthenticationStepAsync();
        r6.State.Should().Be(AxioCardDesktopState.NextAuthenticationStep);
        coordinator.CurrentState.Should().Be(AxioCardDesktopState.NextAuthenticationStep);
    }

    [Fact]
    public async Task InvalidStateTransitions_ShouldThrowInvalidOperationException()
    {
        var coordinator = CreateCoordinator();

        // Reading before detecting card throws
        var actRead = () => coordinator.ReadCardAsync();
        await actRead.Should().ThrowAsync<InvalidOperationException>();

        // Session before read throws
        var actSession = () => coordinator.EstablishSessionAsync();
        await actSession.Should().ThrowAsync<InvalidOperationException>();

        // Authenticate before session throws
        var actAuth = () => coordinator.AuthenticateCardAsync("PROOF");
        await actAuth.Should().ThrowAsync<InvalidOperationException>();

        // Device trust before auth throws
        var actTrust = () => coordinator.EvaluateDeviceTrustAsync("DEV-01");
        await actTrust.Should().ThrowAsync<InvalidOperationException>();

        // Next step before device trust throws
        var actNext = () => coordinator.TransitionToNextAuthenticationStepAsync();
        await actNext.Should().ThrowAsync<InvalidOperationException>();
    }

    [Fact]
    public async Task ResetFlow_ResetsToCardNotPresent()
    {
        _mockCardClient.Setup(c => c.IsCardAttachedAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        var coordinator = CreateCoordinator();
        await coordinator.DetectCardAsync();
        coordinator.CurrentState.Should().Be(AxioCardDesktopState.CardDetected);

        await coordinator.ResetFlowAsync();
        coordinator.CurrentState.Should().Be(AxioCardDesktopState.CardNotPresent);
        coordinator.CurrentCardId.Should().BeNull();
        coordinator.CurrentSessionId.Should().BeNull();
        coordinator.CurrentDeviceId.Should().BeNull();
    }
}
