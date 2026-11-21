using System.Net;
using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.Dynadot.Domain;
using Innovayse.Hostpanel.Plugins.Dynadot.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.Dynadot.Tests.Application;

/// <summary>The key, the secret, the code and the contact never reach a result, a log or a message.</summary>
public sealed class DynadotSecretHandlingTests
{
    /// <summary>The domain the tests work on.</summary>
    private const string Name = "example.com";

    /// <summary>The authorization code the transfer tests send.</summary>
    private const string Code = "AUTH-SECRET-77";

    /// <summary>What must never be printed: the credentials, the code and the personal data of the contact.</summary>
    private static readonly string[] Secrets =
    [
        DynadotHarness.Key,
        DynadotHarness.Secret,
        Code,
        "AUTH-CODE-1234",
        "jane.doe@example.test",
        "5550100123",
        "1 Example Street",
    ];

    /// <summary>Asserts that a text holds none of the secrets.</summary>
    /// <param name="text">The text.</param>
    private static void AssertClean(string text)
    {
        foreach (var secret in Secrets)
        {
            Assert.DoesNotContain(secret, text, StringComparison.Ordinal);
        }
    }

    /// <summary>Everything the plugin writes to its log in the course of the operations is free of secrets.</summary>
    [Fact]
    public async Task TheLog_AfterEveryKindOfOperation_HoldsNoSecret()
    {
        var harness = new DynadotHarness();
        harness.Hold(Name);
        harness.Server.Taken.Add("taken.com");
        var contact = DynadotHarness.Contact();

        await harness.Plugin.RegisterAsync(
            new RegistrarRegisterContext(harness.Connection(), "taken.com", 1, false, false, [], contact),
            CancellationToken.None);
        await harness.Plugin.TransferAsync(
            new RegistrarTransferContext(harness.Connection(), "arriving.com", Code, true, contact),
            CancellationToken.None);
        await harness.Plugin.GetEppCodeAsync(harness.ContextOf(Name), CancellationToken.None);
        await harness.Plugin.SetContactAsync(
            new RegistrarContactContext(harness.Connection(), harness.DomainOf(Name), contact),
            CancellationToken.None);
        await harness.Plugin.TestConnectionAsync(
            new RegistrarTestConnectionContext(harness.Connection() with { ApiKey = "wrong" }),
            CancellationToken.None);

        Assert.All(harness.Logger.Entries, entry => AssertClean(entry.Message));
    }

    /// <summary>The address of every request is free of secrets, whatever the call is.</summary>
    [Fact]
    public async Task TheAddresses_OfEveryRequest_HoldNoSecret()
    {
        var harness = new DynadotHarness();
        harness.Hold(Name);

        await harness.Plugin.GetEppCodeAsync(harness.ContextOf(Name), CancellationToken.None);
        await harness.Plugin.TransferAsync(
            new RegistrarTransferContext(harness.Connection(), "arriving.com", Code, true, DynadotHarness.Contact()),
            CancellationToken.None);
        await harness.Plugin.SetContactAsync(
            new RegistrarContactContext(harness.Connection(), harness.DomainOf(Name), DynadotHarness.Contact()),
            CancellationToken.None);

        Assert.All(harness.Server.Requests, request => AssertClean(request.Host + request.PathAndQuery));
    }

    /// <summary>The results print without the code and the contact.</summary>
    [Fact]
    public async Task TheResults_PrintedAsText_HoldNoSecret()
    {
        var harness = new DynadotHarness();
        harness.Hold(Name);

        var epp = await harness.Plugin.GetEppCodeAsync(harness.ContextOf(Name), CancellationToken.None);
        var contact = await harness.Plugin.GetContactAsync(harness.ContextOf(Name), CancellationToken.None);

        Assert.Equal("AUTH-CODE-1234", epp.Value?.Code);
        RegistrarContract.AssertHidesSecrets(epp, "AUTH-CODE-1234");
        AssertClean(epp.ToString());
        Assert.DoesNotContain("max@example.test", contact.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain("Mustermann", contact.ToString(), StringComparison.Ordinal);
    }

    /// <summary>The printed transfer order and the printed connection hide the code, the key and the secret.</summary>
    [Fact]
    public void TheInternalRecords_PrintedAsText_HoldNoSecret()
    {
        var name = DynadotDomainName.TryParse(Name) ?? throw new InvalidOperationException("Not a domain name.");
        var transfer = new DynadotTransfer(
            name,
            Code,
            true,
            DynadotContacts.RolesOf(DynadotHarness.Contact(), RegistrarRoleContacts.None));

        AssertClean(transfer.ToString());
        AssertClean(DynadotHarness.CheckedConnection().ToString());
        AssertClean(new DynadotHarness().Connection().ToString());
    }

    /// <summary>The exception of an unusable answer names neither the body, nor the address, nor a secret.</summary>
    [Fact]
    public async Task TheExceptions_OfAnUnusableAnswer_HoldNoSecret()
    {
        var harness = new DynadotHarness();
        harness.Hold(Name);
        harness.Server.Fail = HttpStatusCode.InternalServerError;
        var contact = DynadotHarness.Contact();

        var thrown = await Assert.ThrowsAsync<DynadotApiException>(
            () => harness.Plugin.TransferAsync(
                new RegistrarTransferContext(harness.Connection(), "arriving.com", Code, true, contact),
                CancellationToken.None));

        AssertClean(thrown.Message);
        Assert.DoesNotContain("arriving.com", thrown.Message, StringComparison.Ordinal);
        Assert.Null(thrown.InnerException);
    }
}
