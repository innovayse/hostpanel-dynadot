using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.Dynadot.Domain;
using Innovayse.Hostpanel.Plugins.Dynadot.Infrastructure;
using Innovayse.Hostpanel.Plugins.Dynadot.Infrastructure.Mapping;
using Innovayse.Hostpanel.Plugins.Dynadot.Infrastructure.Wire;
using Innovayse.Hostpanel.Plugins.Dynadot.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.Dynadot.Tests.Infrastructure;

/// <summary>The one JSON setup writes and reads Dynadot's snake case names and nothing else.</summary>
public sealed class DynadotJsonTests
{
    /// <summary>A contact is written with the documented member names, and a null member is left out.</summary>
    [Fact]
    public void Write_Contact_UsesTheDocumentedNames()
    {
        var wire = DynadotContactMapper.ToWire(DynadotContacts.Normalize(DynadotHarness.Contact()));

        var json = DynadotJson.Write(new DynadotContactBodyWire(wire));

        Assert.Contains("\"contact\":{", json, StringComparison.Ordinal);
        Assert.Contains("\"phone_number\":\"5550100123\"", json, StringComparison.Ordinal);
        Assert.Contains("\"phone_cc\":\"1\"", json, StringComparison.Ordinal);
        Assert.Contains("\"address1\":\"1 Example Street\"", json, StringComparison.Ordinal);
        Assert.Contains("\"zip\":\"90210\"", json, StringComparison.Ordinal);
        Assert.Contains("\"name\":\"Jane Doe\"", json, StringComparison.Ordinal);
        Assert.DoesNotContain("address2", json, StringComparison.Ordinal);
    }

    /// <summary>An order is written with the documented names for the four contacts and the nameserver list.</summary>
    [Fact]
    public void Write_Order_UsesTheDocumentedNames()
    {
        var contact = DynadotContactMapper.ToWire(DynadotContacts.Normalize(DynadotHarness.Contact()));
        var order = new DynadotOrderBodyWire(
            new DynadotOrderWire(2, null, contact, contact, contact, contact, ["ns1.example.net"], "off"));

        var json = DynadotJson.Write(order);

        Assert.StartsWith("{\"domain\":{\"duration\":2,", json, StringComparison.Ordinal);
        foreach (var name in new[] { "registrant_contact", "admin_contact", "tech_contact", "billing_contact" })
        {
            Assert.Contains("\"" + name + "\":{", json, StringComparison.Ordinal);
        }

        Assert.Contains("\"name_server_list\":[\"ns1.example.net\"]", json, StringComparison.Ordinal);
        Assert.Contains("\"privacy\":\"off\"", json, StringComparison.Ordinal);
        Assert.DoesNotContain("auth_code", json, StringComparison.Ordinal);
    }

    /// <summary>The bodies of the other calls use the documented names.</summary>
    [Fact]
    public void Write_OtherBodies_UseTheDocumentedNames()
    {
        Assert.Equal("{\"duration\":1,\"year\":2027}", DynadotJson.Write(new DynadotRenewBodyWire(1, 2027)));
        Assert.Equal("{\"lock\":false}", DynadotJson.Write(new DynadotLockBodyWire(false)));
        Assert.Equal("{\"renew_option\":\"auto\"}", DynadotJson.Write(new DynadotRenewOptionBodyWire("auto")));
        Assert.Equal("{\"privacy_level\":\"full\"}", DynadotJson.Write(new DynadotPrivacyBodyWire("full")));
        Assert.Equal(
            "{\"nameserver_list\":[\"a.example.net\"]}",
            DynadotJson.Write(new DynadotNameserversBodyWire(["a.example.net"])));
        Assert.Equal(
            "{\"registrant_contact_id\":7,\"admin_contact_id\":7,\"technical_contact_id\":7,\"billing_contact_id\":7}",
            DynadotJson.Write(new DynadotDomainContactsBodyWire(7, 7, 7, 7)));
        Assert.Equal("{\"domain_name\":\"example.com\"}", DynadotJson.Write(new DynadotCancelBodyWire("example.com")));
    }

    /// <summary>A record is written into the main list at the apex and into the sub list elsewhere.</summary>
    [Fact]
    public void Write_Records_PutsTheApexInTheMainListAndTheRestInTheSubList()
    {
        var apex = new RegistrarDnsRecord(null, RegistrarDnsRecordType.Mx, "@", "mail.example.net", 300, 10);
        var sub = new RegistrarDnsRecord(null, RegistrarDnsRecordType.A, "www", "192.0.2.1", 300, null);

        Assert.Equal(
            "{\"dns_main_list\":[{\"record_type\":\"mx\",\"record_value1\":\"mail.example.net\","
            + "\"record_value2\":\"10\"}],"
            + "\"add_dns_to_current_setting\":true}",
            DynadotJson.Write(DynadotRecordMapper.ToBody(apex, true)));
        Assert.Equal(
            "{\"dns_sub_list\":[{\"sub_host\":\"www\",\"record_type\":\"a\",\"record_value1\":\"192.0.2.1\"}]}",
            DynadotJson.Write(DynadotRecordMapper.ToBody(sub, null)));
    }

    /// <summary>A member of the wrong type, a different case or a non JSON text is not read.</summary>
    [Fact]
    public void TryRead_WrongShape_IsNull()
    {
        Assert.NotNull(DynadotJson.TryRead<DynadotStatusWire>("{\"code\":200,\"message\":\"Success\"}"));
        Assert.Null(DynadotJson.TryRead<DynadotStatusWire>("{\"code\":\"200\"}"));
        Assert.Null(DynadotJson.TryRead<DynadotStatusWire>("{\"Code\":200}")?.Code);
        Assert.Null(DynadotJson.TryRead<DynadotStatusWire>("<html></html>"));
        Assert.Null(DynadotJson.TryRead<DynadotStatusWire>("null"));
    }
}
