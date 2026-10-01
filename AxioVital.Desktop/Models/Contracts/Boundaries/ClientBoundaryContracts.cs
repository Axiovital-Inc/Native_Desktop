namespace AxioVital.Desktop.Models.Contracts.Boundaries;

/// <summary>
/// Authoritative desktop state flow for AxioCard &amp; Device Trust:
/// CARD NOT PRESENT → CARD DETECTED → CARD READ → CARD SESSION → CARD AUTHENTICATION → DEVICE TRUST → NEXT AUTHENTICATION STEP
/// </summary>
public enum AxioCardDesktopState
{
    CardNotPresent = 0,
    CardDetected = 1,
    CardRead = 2,
    CardSession = 3,
    CardAuthentication = 4,
    DeviceTrust = 5,
    NextAuthenticationStep = 6,
    Failed = 7
}

/// <summary>
/// Result from client-side card read mechanism.
/// </summary>
public record CardReadClientDto(
    string CardSerialNumber,
    bool IsPresent,
    string? ProtocolSessionId,
    DateTime ReadTimestampUtc,
    string? ErrorMessage = null);

/// <summary>
/// Client card authentication result.
/// </summary>
public record CardAuthenticationClientResult(
    bool IsAuthenticated,
    string CardId,
    string SessionId,
    string? FailureReason,
    DateTime TimestampUtc);

/// <summary>
/// Client device trust evaluation result.
/// </summary>
public record DeviceTrustClientEvaluation(
    bool IsTrusted,
    string DeviceId,
    string TrustLevel,
    string? FailureReason,
    DateTime EvaluatedUtc);

/// <summary>
/// Outcome of an atomic step in the desktop flow.
/// </summary>
public record DesktopFlowStepResult(
    AxioCardDesktopState State,
    bool IsSuccess,
    string Message,
    string? CardIdentifier = null,
    string? SessionId = null,
    string? DeviceId = null);

/// <summary>
/// Proof submitted for Desktop/Terminal verification (MFA / PIN).
/// </summary>
public record TerminalVerificationProof(
    string TerminalId,
    string OperatorId,
    string FactorProof,
    string ProofType,
    DateTime CreatedUtc);

/// <summary>
/// Federated data query envelope initiated from the desktop terminal.
/// </summary>
public record ClientFederatedQuery(
    string QueryId,
    string PatientId,
    string ResourceType,
    string TargetScope,
    DateTime RequestedUtc);

/// <summary>
/// Immutable audit receipt received by desktop terminal upon completion of security flow and blockchain anchor.
/// </summary>
public record ClientAuditReceipt(
    string ReceiptId,
    string TransactionHash,
    string PayloadDigest,
    long BlockNumber,
    DateTime AnchoredUtc,
    bool IsVerified);
