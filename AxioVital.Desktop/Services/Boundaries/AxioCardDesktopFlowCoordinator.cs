using AxioVital.Desktop.Models.Contracts.Boundaries;

namespace AxioVital.Desktop.Services.Boundaries;

/// <summary>
/// Implements the desktop-side state flow:
/// CARD NOT PRESENT → CARD DETECTED → CARD READ → CARD SESSION → CARD AUTHENTICATION → DEVICE TRUST → NEXT AUTHENTICATION STEP
/// 
/// CRITICAL: The desktop must not independently grant authorization.
/// It coordinates verification steps and terminates on any failure.
/// </summary>
public sealed class AxioCardDesktopFlowCoordinator : IAxioCardDesktopFlowCoordinator
{
    private readonly IAxioCardClient _cardClient;
    private readonly ISecureSessionClient _sessionClient;
    private readonly IDesktopCardAuthenticationClient _authClient;
    private readonly IDesktopDeviceTrustClient _deviceTrustClient;

    public AxioCardDesktopState CurrentState { get; private set; } = AxioCardDesktopState.CardNotPresent;
    public string? CurrentCardId { get; private set; }
    public string? CurrentSessionId { get; private set; }
    public string? CurrentDeviceId { get; private set; }

    public AxioCardDesktopFlowCoordinator(
        IAxioCardClient cardClient,
        ISecureSessionClient sessionClient,
        IDesktopCardAuthenticationClient authClient,
        IDesktopDeviceTrustClient deviceTrustClient)
    {
        _cardClient = cardClient ?? throw new ArgumentNullException(nameof(cardClient));
        _sessionClient = sessionClient ?? throw new ArgumentNullException(nameof(sessionClient));
        _authClient = authClient ?? throw new ArgumentNullException(nameof(authClient));
        _deviceTrustClient = deviceTrustClient ?? throw new ArgumentNullException(nameof(deviceTrustClient));
    }

    public async Task<DesktopFlowStepResult> DetectCardAsync(CancellationToken cancellationToken = default)
    {
        if (CurrentState != AxioCardDesktopState.CardNotPresent && CurrentState != AxioCardDesktopState.Failed)
        {
            throw new InvalidOperationException($"Cannot detect card while in '{CurrentState}' state. Reset the flow first.");
        }

        var isAttached = await _cardClient.IsCardAttachedAsync(cancellationToken);
        if (isAttached)
        {
            CurrentState = AxioCardDesktopState.CardDetected;
            return new DesktopFlowStepResult(CurrentState, true, "Card detected on reader.");
        }

        CurrentState = AxioCardDesktopState.CardNotPresent;
        return new DesktopFlowStepResult(CurrentState, false, "No AxioCard detected on reader.");
    }

    public async Task<DesktopFlowStepResult> ReadCardAsync(CancellationToken cancellationToken = default)
    {
        if (CurrentState != AxioCardDesktopState.CardDetected)
        {
            throw new InvalidOperationException(
                $"Cannot read card in state '{CurrentState}'. Flow requires '{AxioCardDesktopState.CardDetected}'.");
        }

        var readResult = await _cardClient.ReadCardDataAsync(cancellationToken);
        if (readResult.IsPresent && !string.IsNullOrWhiteSpace(readResult.CardSerialNumber))
        {
            CurrentState = AxioCardDesktopState.CardRead;
            CurrentCardId = readResult.CardSerialNumber;
            return new DesktopFlowStepResult(CurrentState, true, "Card read successfully.", CurrentCardId);
        }

        CurrentState = AxioCardDesktopState.Failed;
        return new DesktopFlowStepResult(
            CurrentState,
            false,
            readResult.ErrorMessage ?? "Failed to read AxioCard data.",
            readResult.CardSerialNumber);
    }

    public async Task<DesktopFlowStepResult> EstablishSessionAsync(CancellationToken cancellationToken = default)
    {
        if (CurrentState != AxioCardDesktopState.CardRead)
        {
            throw new InvalidOperationException(
                $"Cannot establish session in state '{CurrentState}'. Flow requires '{AxioCardDesktopState.CardRead}'.");
        }

        try
        {
            var sessionId = await _sessionClient.EstablishSessionAsync(CurrentCardId!, cancellationToken);
            if (!string.IsNullOrWhiteSpace(sessionId))
            {
                CurrentState = AxioCardDesktopState.CardSession;
                CurrentSessionId = sessionId;
                return new DesktopFlowStepResult(CurrentState, true, "Secure card session established.", CurrentCardId, CurrentSessionId);
            }

            CurrentState = AxioCardDesktopState.Failed;
            return new DesktopFlowStepResult(CurrentState, false, "Session establishment returned empty session ID.", CurrentCardId);
        }
        catch (Exception ex)
        {
            CurrentState = AxioCardDesktopState.Failed;
            return new DesktopFlowStepResult(CurrentState, false, $"Session establishment failed: {ex.Message}", CurrentCardId);
        }
    }

    public async Task<DesktopFlowStepResult> AuthenticateCardAsync(string proof, CancellationToken cancellationToken = default)
    {
        if (CurrentState != AxioCardDesktopState.CardSession)
        {
            throw new InvalidOperationException(
                $"Cannot authenticate card in state '{CurrentState}'. Flow requires '{AxioCardDesktopState.CardSession}'.");
        }

        var authResult = await _authClient.AuthenticateCardAsync(CurrentCardId!, CurrentSessionId!, proof, cancellationToken);
        if (authResult.IsAuthenticated)
        {
            CurrentState = AxioCardDesktopState.CardAuthentication;
            return new DesktopFlowStepResult(CurrentState, true, "Card authenticated successfully.", CurrentCardId, CurrentSessionId);
        }

        // CRITICAL: Do NOT continue to Device Trust after failed Card Authentication.
        CurrentState = AxioCardDesktopState.Failed;
        return new DesktopFlowStepResult(
            CurrentState,
            false,
            authResult.FailureReason ?? "Card authentication failed.",
            CurrentCardId,
            CurrentSessionId);
    }

    public async Task<DesktopFlowStepResult> EvaluateDeviceTrustAsync(string deviceId, CancellationToken cancellationToken = default)
    {
        if (CurrentState != AxioCardDesktopState.CardAuthentication)
        {
            throw new InvalidOperationException(
                $"Cannot evaluate device trust in state '{CurrentState}'. Flow requires '{AxioCardDesktopState.CardAuthentication}'.");
        }

        var trustResult = await _deviceTrustClient.EvaluateDeviceTrustAsync(deviceId, cancellationToken);
        if (trustResult.IsTrusted)
        {
            CurrentState = AxioCardDesktopState.DeviceTrust;
            CurrentDeviceId = deviceId;
            return new DesktopFlowStepResult(CurrentState, true, "Device trust confirmed.", CurrentCardId, CurrentSessionId, CurrentDeviceId);
        }

        CurrentState = AxioCardDesktopState.Failed;
        return new DesktopFlowStepResult(
            CurrentState,
            false,
            trustResult.FailureReason ?? "Device posture failed trust evaluation.",
            CurrentCardId,
            CurrentSessionId,
            deviceId);
    }

    public Task<DesktopFlowStepResult> TransitionToNextAuthenticationStepAsync(CancellationToken cancellationToken = default)
    {
        if (CurrentState != AxioCardDesktopState.DeviceTrust)
        {
            throw new InvalidOperationException(
                $"Cannot transition to next step in state '{CurrentState}'. Flow requires '{AxioCardDesktopState.DeviceTrust}'.");
        }

        CurrentState = AxioCardDesktopState.NextAuthenticationStep;
        return Task.FromResult(new DesktopFlowStepResult(
            CurrentState,
            true,
            "Proceeding to terminal MFA / PIN verification.",
            CurrentCardId,
            CurrentSessionId,
            CurrentDeviceId));
    }

    public Task ResetFlowAsync(CancellationToken cancellationToken = default)
    {
        CurrentState = AxioCardDesktopState.CardNotPresent;
        CurrentCardId = null;
        CurrentSessionId = null;
        CurrentDeviceId = null;
        return Task.CompletedTask;
    }
}
