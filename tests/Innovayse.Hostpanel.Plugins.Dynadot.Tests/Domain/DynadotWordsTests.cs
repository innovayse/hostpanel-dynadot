using Hostpanel.Sdk.Plugins.Enums;
using Innovayse.Hostpanel.Plugins.Dynadot.Domain;
using Innovayse.Hostpanel.Plugins.Dynadot.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.Dynadot.Tests.Domain;

/// <summary>Dynadot's words for closed sets are read from explicit tables; an unknown word is not guessed.</summary>
public sealed class DynadotWordsTests
{
    /// <summary>The active word is active, every other documented word is final, an unknown word is nothing.</summary>
    [Fact]
    public void DomainStatus_ReadsTheDocumentedWords()
    {
        Assert.Equal(DynadotDomainStatus.Active, DynadotWords.DomainStatus(" Active "));
        Assert.Equal(DynadotDomainStatus.Failed, DynadotWords.DomainStatus("expired"));
        Assert.Equal(DynadotDomainStatus.Failed, DynadotWords.DomainStatus("Moved (Pull)"));
        Assert.Equal(DynadotDomainStatus.Failed, DynadotWords.DomainStatus("transferaway (listing)"));
        Assert.Null(DynadotWords.DomainStatus("pending"));
        Assert.Null(DynadotWords.DomainStatus(string.Empty));
    }

    /// <summary>The transfer words of the documentation map to a state and anything else is nothing.</summary>
    [Fact]
    public void TransferState_ReadsTheDocumentedWords()
    {
        Assert.Equal(DynadotTransferState.Transferred, DynadotWords.TransferState("Transferred"));
        Assert.Equal(DynadotTransferState.Pending, DynadotWords.TransferState("created"));
        Assert.Equal(DynadotTransferState.Failed, DynadotWords.TransferState("Not Transfered"));
        Assert.Equal(DynadotTransferState.Failed, DynadotWords.TransferState("Cancelled"));
        Assert.Null(DynadotWords.TransferState("Almost"));
    }

    /// <summary>The renewal and privacy words read and write the same table.</summary>
    [Fact]
    public void RenewAndPrivacyWords_RoundTrip()
    {
        foreach (var option in Enum.GetValues<DynadotRenewOption>())
        {
            Assert.Equal(option, DynadotWords.RenewOption(DynadotWords.Word(option)));
        }

        foreach (var privacy in Enum.GetValues<DynadotPrivacy>())
        {
            Assert.Equal(privacy, DynadotWords.Privacy(DynadotWords.Word(privacy)));
        }

        Assert.Equal("donot", DynadotWords.Word(DynadotRenewOption.DoNot));
        Assert.Equal("full", DynadotWords.Word(DynadotPrivacy.Full));
        Assert.Null(DynadotWords.RenewOption("sometimes"));
        Assert.Null(DynadotWords.Privacy("all"));
    }

    /// <summary>A record type word is written and read, and a type without a word is refused.</summary>
    [Fact]
    public void RecordWords_RoundTrip_AndRefuseServiceRecords()
    {
        Assert.Equal("aaaa", DynadotWords.Word(RegistrarDnsRecordType.Aaaa));
        Assert.Equal(RegistrarDnsRecordType.Mx, DynadotWords.RecordType("MX"));
        Assert.Null(DynadotWords.RecordType("caa"));
        Assert.Throws<ArgumentOutOfRangeException>(() => DynadotWords.Word(RegistrarDnsRecordType.Srv));
        Assert.Throws<ArgumentOutOfRangeException>(() => DynadotWords.Word((DynadotRenewOption)99));
        Assert.Throws<ArgumentOutOfRangeException>(() => DynadotWords.Word((DynadotPrivacy)99));
    }
}
