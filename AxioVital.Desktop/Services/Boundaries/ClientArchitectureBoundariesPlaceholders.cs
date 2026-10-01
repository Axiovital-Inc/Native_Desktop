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
/// UNSPECIFIED — PHYSICAL AXIOCARD PROTOCOL NOT PROVIDED.
/// </summary>
public sealed class AxioCardClientPlaceholder : IAxioCardClient
{
    public Task<bool> IsCardAttachedAsync(CancellationToken cancellationToken = default) =>
        throw new NotImplementedException("UNSPECIFIED — PHYSICAL AXIOCARD PROTOCOL NOT PROVIDED: Client AxioCard presence detection");

    public Task<CardReadClientDto> ReadCardDataAsync(CancellationToken cancellationToken = default) =>
        throw new NotImplementedException("UNSPECIFIED — PHYSICAL AXIOCARD PROTOCOL NOT PROVIDED: Client AxioCard reading");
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
public sealed class SecureSessionClientPlaceholder : ISecureSessionClient
{
    public Task<string> EstablishSessionAsync(string cardSerialNumber, CancellationToken cancellationToken = default) =>
        throw new NotImplementedException("UNSPECIFIED — IMPLEMENTATION REQUIRED LATER: Client Secure Session establishment");

    public Task CloseSessionAsync(string sessionId, CancellationToken cancellationToken = default) =>
        throw new NotImplementedException("UNSPECIFIED — IMPLEMENTATION REQUIRED LATER: Client Secure Session termination");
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
public sealed class DesktopCardAuthenticationClientPlaceholder : IDesktopCardAuthenticationClient
{
    public Task<CardAuthenticationClientResult> AuthenticateCardAsync(
        string cardId,
        string sessionId,
        string proof,
        CancellationToken cancellationToken = default) =>
        throw new NotImplementedException("UNSPECIFIED — IMPLEMENTATION REQUIRED LATER: Client Card Authentication protocol");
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
public sealed class DesktopDeviceTrustClientPlaceholder : IDesktopDeviceTrustClient
{
    public Task<DeviceTrustClientEvaluation> EvaluateDeviceTrustAsync(
        string deviceId,
        CancellationToken cancellationToken = default) =>
        throw new NotImplementedException("UNSPECIFIED — IMPLEMENTATION REQUIRED LATER: Client Device Trust evaluation");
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
public sealed class TerminalVerificationClientPlaceholder : ITerminalVerificationClient
{
    public Task<bool> VerifyTerminalSessionAsync(string terminalId, CancellationToken cancellationToken = default) =>
        throw new NotImplementedException("UNSPECIFIED — IMPLEMENTATION REQUIRED LATER: Desktop / Terminal verification");

    public Task<bool> SubmitMfaProofAsync(TerminalVerificationProof proof, CancellationToken cancellationToken = default) =>
        throw new NotImplementedException("UNSPECIFIED — IMPLEMENTATION REQUIRED LATER: Desktop MFA/PIN proof submission");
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
public sealed class FederatedDataClientPlaceholder : IFederatedDataClient
{
    public Task<string> InitiateFederatedQueryAsync(ClientFederatedQuery query, CancellationToken cancellationToken = default) =>
        throw new NotImplementedException("UNSPECIFIED — IMPLEMENTATION REQUIRED LATER: Client federated query initiation");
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
public sealed class SecureConnectionClientPlaceholder : ISecureConnectionClient
{
    public Task<bool> ValidateTlsConnectionAsync(string endpointUri, CancellationToken cancellationToken = default) =>
        throw new NotImplementedException("UNSPECIFIED — IMPLEMENTATION REQUIRED LATER: Client TLS 1.3 connection validation");

    public Task<string> SendSecureRequestAsync(string endpointUri, string payload, CancellationToken cancellationToken = default) =>
        throw new NotImplementedException("UNSPECIFIED — IMPLEMENTATION REQUIRED LATER: Client encrypted transport transmission");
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
public sealed class BlockchainReceiptConsumerPlaceholder : IBlockchainReceiptConsumer
{
    public Task<bool> ProcessAnchorReceiptAsync(ClientAuditReceipt receipt, CancellationToken cancellationToken = default) =>
        throw new NotImplementedException("UNSPECIFIED — IMPLEMENTATION REQUIRED LATER: Desktop blockchain receipt processing");
}
