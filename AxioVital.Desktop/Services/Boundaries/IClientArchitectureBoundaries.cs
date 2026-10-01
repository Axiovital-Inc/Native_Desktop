using AxioVital.Desktop.Models.Contracts.Boundaries;

namespace AxioVital.Desktop.Services.Boundaries;

/// <summary>
/// UNSPECIFIED:
/// Client AxioCard Reader Boundary
/// 
/// KNOWN FROM ARCHITECTURE:
/// Desktop communicates with AxioCard hardware and card read mechanism at the edge layer.
/// 
/// NOT SPECIFIED:
/// PC/SC smartcard reader drivers, USB HID communication protocols.
/// 
/// IMPLEMENTATION STATUS:
/// Interface/placeholder only
/// </summary>
public interface IAxioCardClient
{
    Task<bool> IsCardAttachedAsync(CancellationToken cancellationToken = default);
    Task<CardReadClientDto> ReadCardDataAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// UNSPECIFIED:
/// Client Secure Session Service
/// 
/// KNOWN FROM ARCHITECTURE:
/// Establishes secure edge session between terminal, card, and HINA.
/// 
/// NOT SPECIFIED:
/// Local cryptographic key exchange protocol and session ticket format.
/// 
/// IMPLEMENTATION STATUS:
/// Interface/placeholder only
/// </summary>
public interface ISecureSessionClient
{
    Task<string> EstablishSessionAsync(string cardSerialNumber, CancellationToken cancellationToken = default);
    Task CloseSessionAsync(string sessionId, CancellationToken cancellationToken = default);
}

/// <summary>
/// UNSPECIFIED:
/// Client Card Authentication Protocol
/// 
/// KNOWN FROM ARCHITECTURE:
/// Evaluates card cryptographic proof downstream of Secure Session &amp; C01.
/// 
/// NOT SPECIFIED:
/// C01 algorithm parameters, mutual challenge exchange.
/// 
/// IMPLEMENTATION STATUS:
/// Interface/placeholder only
/// </summary>
public interface IDesktopCardAuthenticationClient
{
    Task<CardAuthenticationClientResult> AuthenticateCardAsync(
        string cardId,
        string sessionId,
        string proof,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// UNSPECIFIED:
/// Client Device Trust Evaluation Protocol
/// 
/// KNOWN FROM ARCHITECTURE:
/// Evaluates workstation posture upon Card Authentication PASS.
/// 
/// NOT SPECIFIED:
/// TPM attestation commands, device health checks.
/// 
/// IMPLEMENTATION STATUS:
/// Interface/placeholder only
/// </summary>
public interface IDesktopDeviceTrustClient
{
    Task<DeviceTrustClientEvaluation> EvaluateDeviceTrustAsync(
        string deviceId,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Desktop Flow Coordinator orchestrating the state machine:
/// CARD NOT PRESENT → CARD DETECTED → CARD READ → CARD SESSION → CARD AUTHENTICATION → DEVICE TRUST → NEXT AUTHENTICATION STEP
/// 
/// CRITICAL: The desktop must not independently grant authorization.
/// </summary>
public interface IAxioCardDesktopFlowCoordinator
{
    AxioCardDesktopState CurrentState { get; }
    string? CurrentCardId { get; }
    string? CurrentSessionId { get; }
    string? CurrentDeviceId { get; }

    Task<DesktopFlowStepResult> DetectCardAsync(CancellationToken cancellationToken = default);
    Task<DesktopFlowStepResult> ReadCardAsync(CancellationToken cancellationToken = default);
    Task<DesktopFlowStepResult> EstablishSessionAsync(CancellationToken cancellationToken = default);
    Task<DesktopFlowStepResult> AuthenticateCardAsync(string proof, CancellationToken cancellationToken = default);
    Task<DesktopFlowStepResult> EvaluateDeviceTrustAsync(string deviceId, CancellationToken cancellationToken = default);
    Task<DesktopFlowStepResult> TransitionToNextAuthenticationStepAsync(CancellationToken cancellationToken = default);
    Task ResetFlowAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// UNSPECIFIED:
/// Desktop / Terminal Verification &amp; MFA Client
/// 
/// KNOWN FROM ARCHITECTURE:
/// Performs terminal session verification and coordinates MFA / PIN / verification engine.
/// 
/// NOT SPECIFIED:
/// Windows Hello / TPM integration, local biometric capture API.
/// 
/// IMPLEMENTATION STATUS:
/// Interface/placeholder only
/// </summary>
public interface ITerminalVerificationClient
{
    Task<bool> VerifyTerminalSessionAsync(string terminalId, CancellationToken cancellationToken = default);
    Task<bool> SubmitMfaProofAsync(TerminalVerificationProof proof, CancellationToken cancellationToken = default);
}

/// <summary>
/// UNSPECIFIED:
/// Client Federated Data Query Dispatcher
/// 
/// KNOWN FROM ARCHITECTURE:
/// Emits federated requests for data downstream from access token generation.
/// 
/// NOT SPECIFIED:
/// Client-side query serialization format and local cache strategy.
/// 
/// IMPLEMENTATION STATUS:
/// Interface/placeholder only
/// </summary>
public interface IFederatedDataClient
{
    Task<string> InitiateFederatedQueryAsync(ClientFederatedQuery query, CancellationToken cancellationToken = default);
}

/// <summary>
/// UNSPECIFIED:
/// Client Secure Connection (TLS 1.3 Transport)
/// 
/// KNOWN FROM ARCHITECTURE:
/// Connects desktop terminal to AxioVital AWS Edge using TLS 1.3, Certificate Validation, and Encrypted Transport.
/// 
/// NOT SPECIFIED:
/// Edge gateway endpoints, client certificate installation protocols, retry policies.
/// 
/// IMPLEMENTATION STATUS:
/// Interface/placeholder only
/// </summary>
public interface ISecureConnectionClient
{
    Task<bool> ValidateTlsConnectionAsync(string endpointUri, CancellationToken cancellationToken = default);
    Task<string> SendSecureRequestAsync(string endpointUri, string payload, CancellationToken cancellationToken = default);
}

/// <summary>
/// UNSPECIFIED:
/// Desktop Blockchain Receipt Consumer
/// 
/// KNOWN FROM ARCHITECTURE:
/// Receives immutable audit anchor receipts returning from the cloud security flow + blockchain ledger.
/// 
/// NOT SPECIFIED:
/// Local receipt storage format, offline verification against public blockchain light clients.
/// 
/// IMPLEMENTATION STATUS:
/// Interface/placeholder only
/// </summary>
public interface IBlockchainReceiptConsumer
{
    Task<bool> ProcessAnchorReceiptAsync(ClientAuditReceipt receipt, CancellationToken cancellationToken = default);
}
