using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.Dynadot.Domain;

namespace Innovayse.Hostpanel.Plugins.Dynadot.Tests.Domain;

/// <summary>Which DNS records the plugin writes and when two records are the same.</summary>
public sealed class DynadotDnsRecordsTests
{
    /// <summary>The plugin writes the six types it can express and not a service record.</summary>
    [Fact]
    public void IsSupported_OnlyTheSixTypes()
    {
        var supported = Enum.GetValues<RegistrarDnsRecordType>().Where(DynadotDnsRecords.IsSupported).ToList();

        Assert.Equal(6, supported.Count);
        Assert.DoesNotContain(RegistrarDnsRecordType.Srv, supported);
    }

    /// <summary>A record needs a valid name, a value, a priority for a mail exchanger and no apex NS.</summary>
    [Fact]
    public void IsAcceptable_ChecksNameValuePriorityAndApexDelegation()
    {
        var a = new RegistrarDnsRecord(null, RegistrarDnsRecordType.A, "www", "192.0.2.1", 300, null);
        var mx = new RegistrarDnsRecord(null, RegistrarDnsRecordType.Mx, "@", "mail.example.net", 300, 10);

        Assert.True(DynadotDnsRecords.IsAcceptable(a));
        Assert.True(DynadotDnsRecords.IsAcceptable(mx));
        Assert.False(DynadotDnsRecords.IsAcceptable(a with { Value = " " }));
        Assert.False(DynadotDnsRecords.IsAcceptable(a with { Host = "a b" }));
        Assert.False(DynadotDnsRecords.IsAcceptable(a with { Ttl = -1 }));
        Assert.False(DynadotDnsRecords.IsAcceptable(mx with { Priority = null }));
        Assert.False(DynadotDnsRecords.IsAcceptable(mx with { Priority = 70000 }));
        Assert.False(DynadotDnsRecords.IsAcceptable(a with { Type = RegistrarDnsRecordType.Srv }));
        Assert.False(DynadotDnsRecords.IsAcceptable(a with { Type = RegistrarDnsRecordType.Ns, Host = "@" }));
        Assert.True(DynadotDnsRecords.IsAcceptable(a with { Type = RegistrarDnsRecordType.Ns }));
    }

    /// <summary>Records are the same by type, name and value; the time to live is not compared.</summary>
    [Fact]
    public void Same_IgnoresTtlCaseAndTrailingDot_ButNotTextCaseOrPriority()
    {
        var cname = new RegistrarDnsRecord(null, RegistrarDnsRecordType.Cname, "WWW", "Target.Example.net.", 300, null);
        var txt = new RegistrarDnsRecord(null, RegistrarDnsRecordType.Txt, "note", "Hello", 300, null);
        var mx = new RegistrarDnsRecord(null, RegistrarDnsRecordType.Mx, "@", "mail.example.net", 300, 10);

        Assert.True(DynadotDnsRecords.Same(cname, cname with { Host = "www", Value = "target.example.net", Ttl = 60 }));
        Assert.False(DynadotDnsRecords.Same(txt, txt with { Value = "hello" }));
        Assert.False(DynadotDnsRecords.Same(mx, mx with { Priority = 20 }));
        Assert.False(DynadotDnsRecords.Same(cname, cname with { Type = RegistrarDnsRecordType.A }));
        Assert.True(DynadotDnsRecords.Holds([cname, txt], txt));
        Assert.False(DynadotDnsRecords.Holds([cname], txt));
    }
}
