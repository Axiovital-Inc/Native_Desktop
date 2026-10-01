using AxioVital.Desktop.Models.Contracts.Boundaries;
using AxioVital.Desktop.Services.Boundaries;
using FluentAssertions;
using Xunit;

namespace AxioVital.Desktop.Tests;

public class ClientArchitectureBoundariesTests
{
    [Fact]
    public async Task AxioCardClient_ThrowsNotImplemented_WithUnspecifiedNotice()
    {
        IAxioCardClient client = new AxioCardClientPlaceholder();

        var ex1 = await Assert.ThrowsAsync<NotImplementedException>(() => client.IsCardAttachedAsync());
        ex1.Message.Should().StartWith("UNSPECIFIED — PHYSICAL AXIOCARD PROTOCOL NOT PROVIDED");

        var ex2 = await Assert.ThrowsAsync<NotImplementedException>(() => client.ReadCardDataAsync());
        ex2.Message.Should().StartWith("UNSPECIFIED — PHYSICAL AXIOCARD PROTOCOL NOT PROVIDED");
    }

    [Fact]
    public async Task SecureSessionClient_ThrowsNotImplemented_WithUnspecifiedNotice()
    {
        ISecureSessionClient client = new SecureSessionClientPlaceholder();

        var ex1 = await Assert.ThrowsAsync<NotImplementedException>(() => client.EstablishSessionAsync("CARD-12345"));
        ex1.Message.Should().StartWith("UNSPECIFIED — IMPLEMENTATION REQUIRED LATER");

        var ex2 = await Assert.ThrowsAsync<NotImplementedException>(() => client.CloseSessionAsync("SES-12345"));
        ex2.Message.Should().StartWith("UNSPECIFIED — IMPLEMENTATION REQUIRED LATER");
    }

    [Fact]
    public async Task TerminalVerificationClient_ThrowsNotImplemented_WithUnspecifiedNotice()
    {
        ITerminalVerificationClient client = new TerminalVerificationClientPlaceholder();

        var ex1 = await Assert.ThrowsAsync<NotImplementedException>(() => client.VerifyTerminalSessionAsync("TERM-001"));
        ex1.Message.Should().StartWith("UNSPECIFIED — IMPLEMENTATION REQUIRED LATER");

        var proof = new TerminalVerificationProof("TERM-001", "AXO-7K4R2F-A00001", "proof-bytes", "PIN", DateTime.UtcNow);
        var ex2 = await Assert.ThrowsAsync<NotImplementedException>(() => client.SubmitMfaProofAsync(proof));
        ex2.Message.Should().StartWith("UNSPECIFIED — IMPLEMENTATION REQUIRED LATER");
    }

    [Fact]
    public async Task FederatedDataClient_ThrowsNotImplemented_WithUnspecifiedNotice()
    {
        IFederatedDataClient client = new FederatedDataClientPlaceholder();

        var query = new ClientFederatedQuery("Q-1", "PAT-001", "Encounter", "Hospital", DateTime.UtcNow);
        var ex = await Assert.ThrowsAsync<NotImplementedException>(() => client.InitiateFederatedQueryAsync(query));
        ex.Message.Should().StartWith("UNSPECIFIED — IMPLEMENTATION REQUIRED LATER");
    }

    [Fact]
    public async Task SecureConnectionClient_ThrowsNotImplemented_WithUnspecifiedNotice()
    {
        ISecureConnectionClient client = new SecureConnectionClientPlaceholder();

        var ex1 = await Assert.ThrowsAsync<NotImplementedException>(() => client.ValidateTlsConnectionAsync("https://edge.axiovital.internal"));
        ex1.Message.Should().StartWith("UNSPECIFIED — IMPLEMENTATION REQUIRED LATER");

        var ex2 = await Assert.ThrowsAsync<NotImplementedException>(() => client.SendSecureRequestAsync("https://edge.axiovital.internal", "payload"));
        ex2.Message.Should().StartWith("UNSPECIFIED — IMPLEMENTATION REQUIRED LATER");
    }

    [Fact]
    public async Task BlockchainReceiptConsumer_ThrowsNotImplemented_WithUnspecifiedNotice()
    {
        IBlockchainReceiptConsumer consumer = new BlockchainReceiptConsumerPlaceholder();

        var receipt = new ClientAuditReceipt("REC-001", "0xabc123", "sha256:hash", 1000, DateTime.UtcNow, true);
        var ex = await Assert.ThrowsAsync<NotImplementedException>(() => consumer.ProcessAnchorReceiptAsync(receipt));
        ex.Message.Should().StartWith("UNSPECIFIED — IMPLEMENTATION REQUIRED LATER");
    }

    [Fact]
    public void ArchitectureSeparation_NoDatabaseDirectAccessOrBackendAuthorizationInDesktop()
    {
        // Assert that desktop assembly does not reference EntityFrameworkCore, Npgsql, etc.
        var referencedAssemblies = typeof(AxioCardClientPlaceholder).Assembly.GetReferencedAssemblies();
        referencedAssemblies.Should().NotContain(a => a.Name != null && a.Name.Contains("EntityFrameworkCore", StringComparison.OrdinalIgnoreCase));
        referencedAssemblies.Should().NotContain(a => a.Name != null && a.Name.Contains("Npgsql", StringComparison.OrdinalIgnoreCase));
    }
}
