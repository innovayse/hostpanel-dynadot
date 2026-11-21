using System.Net;
using Hostpanel.Sdk.Plugins.Enums;
using Innovayse.Hostpanel.Plugins.Dynadot.Domain;
using Innovayse.Hostpanel.Plugins.Dynadot.Domain.Enums;
using Innovayse.Hostpanel.Plugins.Dynadot.Tests.Support;
using Microsoft.Extensions.Logging;

namespace Innovayse.Hostpanel.Plugins.Dynadot.Tests.Infrastructure;

/// <summary>
/// The client turns the documented answers into the plugin's types and throws for an answer that is not documented.
/// </summary>
public sealed class DynadotApiClientTests
{
    /// <summary>An answer of the documented shape for a domain, with the members the plugin reads.</summary>
    private const string DomainBody =
        "{\"code\":200,\"message\":\"Success\",\"data\":{\"domain_info\":{\"domain_name\":\"example.com\","
        + "\"expiration_date\":1800000000000,\"registrant_contact_id\":9,\"locked\":\"Yes\",\"privacy\":\"full\","
        + "\"renew_option\":\"auto\",\"status\":\"active\",\"glue_info\":{\"glue_type\":\"dns\",\"ttl\":\"300\","
        + "\"nameserver_list\":[{\"server_name\":\"NS1.Example.net.\"}],"
        + "\"dns_main_list\":[{\"record_type\":\"mx\",\"record_value1\":\"mail.example.net\",\"record_value2\":\"10\"},"
        + "{\"record_type\":\"caa\",\"record_value1\":\"0 issue \\\"ca.example.net\\\"\"}],"
        + "\"dns_sub_list\":[{\"sub_host\":\"www\",\"record_type\":\"a\",\"record_value1\":\"192.0.2.1\"}]}}}}";

    /// <summary>Wraps data in the shape of a successful answer.</summary>
    /// <param name="data">The JSON of the data member.</param>
    /// <returns>The body.</returns>
    private static string Ok(string data)
    {
        return "{\"code\":200,\"message\":\"Success\",\"data\":" + data + "}";
    }

    /// <summary>A domain answer is read into the domain, the nameservers and the records that can be shown.</summary>
    [Fact]
    public async Task GetDomainAsync_DocumentedAnswer_IsRead()
    {
        var rig = ClientRig.Answering(HttpStatusCode.OK, DomainBody);

        var reply = await rig.Client.GetDomainAsync(rig.Connection, rig.Domain, CancellationToken.None);

        Assert.Null(reply.Failure);
        var info = reply.Value;
        Assert.Equal(DynadotDomainStatus.Active, info.Status);
        Assert.Equal(DateTimeOffset.FromUnixTimeMilliseconds(1800000000000), info.ExpiresAt);
        Assert.Equal(DynadotRenewOption.Auto, info.RenewOption);
        Assert.Equal(DynadotPrivacy.Full, info.Privacy);
        Assert.True(info.Locked);
        Assert.True(info.ZoneHosted);
        Assert.Equal(new[] { "ns1.example.net" }, info.Nameservers);
        Assert.Equal(9, info.RegistrantContactId);
        Assert.Equal(2, info.Records.Count);
        Assert.Contains(info.Records, r => r.Type == RegistrarDnsRecordType.Mx && r.Host == "@" && r.Priority == 10);
        Assert.Contains(info.Records, r => r.Type == RegistrarDnsRecordType.A && r.Host == "www" && r.Ttl == 300);
    }

    /// <summary>A zone served elsewhere lists no records, whatever the lists hold.</summary>
    [Fact]
    public async Task GetDomainAsync_ZoneServedElsewhere_ListsNoRecords()
    {
        var other = "\"glue_type\":\"name_servers\"";
        var body = DomainBody.Replace("\"glue_type\":\"dns\"", other, StringComparison.Ordinal);
        var rig = ClientRig.Answering(HttpStatusCode.OK, body);

        var reply = await rig.Client.GetDomainAsync(rig.Connection, rig.Domain, CancellationToken.None);

        Assert.False(reply.Value.ZoneHosted);
        Assert.Empty(reply.Value.Records);
    }

    /// <summary>An answer about another domain, or with an unknown word or another code, is not trusted.</summary>
    /// <param name="from">The text to replace.</param>
    /// <param name="to">The replacement.</param>
    [Theory]
    [InlineData("\"domain_name\":\"example.com\"", "\"domain_name\":\"other.com\"")]
    [InlineData("\"status\":\"active\"", "\"status\":\"almost\"")]
    [InlineData("\"status\":\"active\"", "\"state\":\"active\"")]
    [InlineData("\"locked\":\"Yes\"", "\"locked\":\"perhaps\"")]
    [InlineData("\"locked\":\"Yes\"", "\"locked\":\"yes\"")]
    [InlineData("\"locked\":\"Yes\"", "\"locked\":\" Yes\"")]
    [InlineData("\"renew_option\":\"auto\"", "\"renew_option\":\"sometimes\"")]
    [InlineData("\"expiration_date\":1800000000000", "\"expiration_date\":\"soon\"")]
    [InlineData("{\"code\":200,", "{\"code\":201,")]
    [InlineData("\"record_value2\":\"10\"", "\"record_value2\":\"ten\"")]
    public async Task GetDomainAsync_UndocumentedAnswer_Throws(string from, string to)
    {
        var rig = ClientRig.Answering(HttpStatusCode.OK, DomainBody.Replace(from, to, StringComparison.Ordinal));

        var thrown = await Assert.ThrowsAsync<DynadotApiException>(
            () => rig.Client.GetDomainAsync(rig.Connection, rig.Domain, CancellationToken.None));

        Assert.Equal(DynadotUnavailableKind.Unexpected, thrown.Kind);
    }

    /// <summary>A body that is not JSON of the shape throws, and the message holds none of it.</summary>
    [Fact]
    public async Task GetDomainAsync_NotJson_ThrowsWithoutTheBody()
    {
        var rig = ClientRig.Answering(HttpStatusCode.OK, "<html>jane@example.test</html>");

        var thrown = await Assert.ThrowsAsync<DynadotApiException>(
            () => rig.Client.GetDomainAsync(rig.Connection, rig.Domain, CancellationToken.None));

        Assert.DoesNotContain("jane", thrown.Message, StringComparison.Ordinal);
    }

    /// <summary>A refusal with a documented sentence for the domain is a failure in the reply.</summary>
    [Fact]
    public async Task GetDomainAsync_DocumentedAbsence_IsNotFound()
    {
        var rig = ClientRig.Answering(
            HttpStatusCode.NotFound,
            "{\"code\":404,\"message\":\"Not Found\",\"error\":{\"description\":\""
            + "Can not find the domain in the account.\"}}");

        var reply = await rig.Client.GetDomainAsync(rig.Connection, rig.Domain, CancellationToken.None);

        Assert.Equal(DynadotFailure.NotFound, reply.Failure);
        var lines = rig.Logger.MessagesAt(LogLevel.Information);
        Assert.Contains(lines, message => message.Contains("NotFound", StringComparison.Ordinal));
        Assert.DoesNotContain(lines, message => message.Contains("example.com", StringComparison.Ordinal));
    }

    /// <summary>A refusal in words the documentation does not give throws instead of being reported.</summary>
    [Fact]
    public async Task GetDomainAsync_UnknownAbsenceSentence_Throws()
    {
        var rig = ClientRig.Answering(
            HttpStatusCode.NotFound,
            "{\"code\":404,\"message\":\"Not Found\",\"error\":{\"description\":\"Gone fishing.\"}}");

        await Assert.ThrowsAsync<DynadotApiException>(
            () => rig.Client.GetDomainAsync(rig.Connection, rig.Domain, CancellationToken.None));
    }

    /// <summary>
    /// A documented sentence that has changed in any way, by a character, a case or a blank, is not a refusal and
    /// throws, so a vendor that rewords an answer stops the call instead of being read as a refusal.
    /// </summary>
    /// <param name="status">The HTTP status.</param>
    /// <param name="sentence">The documented sentence, changed.</param>
    [Theory]
    [InlineData(HttpStatusCode.NotFound, "Can not find the domain in the account")]
    [InlineData(HttpStatusCode.NotFound, "can not find the domain in the account.")]
    [InlineData(HttpStatusCode.NotFound, "Can not find the domain in the account. ")]
    [InlineData(HttpStatusCode.NotFound, "Cannot find the domain in the account.")]
    [InlineData(HttpStatusCode.Conflict, "The domain is not available!")]
    [InlineData(HttpStatusCode.Conflict, "Order exists already")]
    [InlineData(HttpStatusCode.Forbidden, "Your account is unable to submit new orders")]
    [InlineData(HttpStatusCode.BadRequest, "The phone_number is too long")]
    public async Task GetDomainAsync_ChangedDocumentedSentence_ThrowsUnexpected(HttpStatusCode status, string sentence)
    {
        var rig = ClientRig.Answering(
            status,
            "{\"code\":" + (int)status + ",\"message\":\"No\",\"error\":{\"description\":\"" + sentence + "\"}}");

        var thrown = await Assert.ThrowsAsync<DynadotApiException>(
            () => rig.Client.GetDomainAsync(rig.Connection, rig.Domain, CancellationToken.None));

        Assert.Equal(DynadotUnavailableKind.Unexpected, thrown.Kind);
    }

    /// <summary>A 400, 403 or 409 in words the documentation does not give throws instead of being reported.</summary>
    /// <param name="status">The HTTP status.</param>
    [Theory]
    [InlineData(HttpStatusCode.BadRequest)]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.Conflict)]
    public async Task RenewAsync_UnknownRefusalSentence_Throws(HttpStatusCode status)
    {
        var rig = ClientRig.Answering(
            status,
            "{\"code\":" + (int)status + ",\"message\":\"No\",\"error\":{\"description\":\"Something is wrong.\"}}");

        var thrown = await Assert.ThrowsAsync<DynadotApiException>(
            () => rig.Client.RenewAsync(rig.Connection, rig.Domain, 1, 2027, CancellationToken.None));

        Assert.Equal(DynadotUnavailableKind.Unexpected, thrown.Kind);
    }

    /// <summary>The sentence that says another command is running throws the busy kind, which can be retried.</summary>
    [Fact]
    public async Task RenewAsync_AnotherCommandRunning_ThrowsBusy()
    {
        var rig = ClientRig.Answering(
            HttpStatusCode.BadRequest,
            "{\"code\":400,\"message\":\"Bad Request\",\"error\":{\"description\":\""
            + "There is another command processing for example.com\"}}");

        var thrown = await Assert.ThrowsAsync<DynadotApiException>(
            () => rig.Client.RenewAsync(rig.Connection, rig.Domain, 1, 2027, CancellationToken.None));

        Assert.Equal(DynadotUnavailableKind.Busy, thrown.Kind);
        Assert.DoesNotContain("example.com", thrown.Message, StringComparison.Ordinal);
    }

    /// <summary>
    /// The busy words with nothing after them are not the documented sentence: the answer is unexpected, not busy.
    /// </summary>
    /// <param name="sentence">The sentence of the error: the busy words alone or with blanks only after them.</param>
    [Theory]
    [InlineData("There is another command processing for ")]
    [InlineData("There is another command processing for   ")]
    public async Task RenewAsync_BusyWordsWithoutAName_ThrowsUnexpectedAndNotBusy(string sentence)
    {
        var rig = ClientRig.Answering(
            HttpStatusCode.BadRequest,
            "{\"code\":400,\"message\":\"Bad Request\",\"error\":{\"description\":\"" + sentence + "\"}}");

        var thrown = await Assert.ThrowsAsync<DynadotApiException>(
            () => rig.Client.RenewAsync(rig.Connection, rig.Domain, 1, 2027, CancellationToken.None));

        Assert.Equal(DynadotUnavailableKind.Unexpected, thrown.Kind);
    }

    /// <summary>A search answer is read, and a premium name is not available to this plugin.</summary>
    /// <param name="available">The member as the answer writes it.</param>
    /// <param name="premium">The premium word.</param>
    /// <param name="expected">Whether the plugin reports the name as available.</param>
    [Theory]
    [InlineData("\"Yes\"", "no", true)]
    [InlineData("true", "no", true)]
    [InlineData("\"No\"", "no", false)]
    [InlineData("false", "unknown", false)]
    [InlineData("\"Yes\"", "yes", false)]
    public async Task CheckAvailabilityAsync_DocumentedAnswer_IsRead(string available, string premium, bool expected)
    {
        var rig = ClientRig.Answering(
            HttpStatusCode.OK,
            "{\"code\":200,\"message\":\"Success\",\"data\":{\"domain_name\":\"example.com\",\"available\":" + available
            + ",\"premium\":\"" + premium + "\"}}");

        var reply = await rig.Client.CheckAvailabilityAsync(rig.Connection, rig.Domain, CancellationToken.None);

        Assert.Equal(expected, reply.Value.IsAvailable);
        Assert.Empty(rig.OnlyRequest().Signature);
    }

    /// <summary>Only an available premium name carries a reason, and no price is read from the answer.</summary>
    /// <param name="available">The member as the answer writes it.</param>
    /// <param name="premium">The premium word.</param>
    /// <param name="premiumExpected">Whether the reason is premium.</param>
    [Theory]
    [InlineData("\"Yes\"", "yes", true)]
    [InlineData("\"Yes\"", "no", false)]
    [InlineData("\"No\"", "yes", false)]
    [InlineData("\"No\"", "no", false)]
    public async Task CheckAvailabilityAsync_Reason_IsPremiumOnlyForAnAvailablePremiumName(
        string available,
        string premium,
        bool premiumExpected)
    {
        var rig = ClientRig.Answering(
            HttpStatusCode.OK,
            "{\"code\":200,\"message\":\"Success\",\"data\":{\"domain_name\":\"example.com\",\"available\":" + available
            + ",\"premium\":\"" + premium + "\"}}");

        var reply = await rig.Client.CheckAvailabilityAsync(rig.Connection, rig.Domain, CancellationToken.None);

        RegistrarAvailabilityReason? expected = premiumExpected ? RegistrarAvailabilityReason.Premium : null;

        Assert.Equal(expected, reply.Value.Reason);
        Assert.Null(reply.Value.PremiumPrice);
    }

    /// <summary>A search answer without a flag or with an unknown premium word throws.</summary>
    /// <param name="data">The data member.</param>
    [Theory]
    [InlineData("{\"domain_name\":\"example.com\",\"premium\":\"no\"}")]
    [InlineData("{\"domain_name\":\"example.com\",\"available\":\"Yes\",\"premium\":\"maybe\"}")]
    [InlineData("{\"domain_name\":\"example.com\",\"available\":\"Yes\"}")]
    [InlineData("{\"domain_name\":\"example.com\",\"available\":\"yes\",\"premium\":\"no\"}")]
    [InlineData("{\"domain_name\":\"example.com\",\"available\":\"NO\",\"premium\":\"no\"}")]
    public async Task CheckAvailabilityAsync_UndocumentedAnswer_Throws(string data)
    {
        var rig = ClientRig.Answering(HttpStatusCode.OK, Ok(data));

        await Assert.ThrowsAsync<DynadotApiException>(
            () => rig.Client.CheckAvailabilityAsync(rig.Connection, rig.Domain, CancellationToken.None));
    }

    /// <summary>A renewal counts only when the answer holds the new expiry.</summary>
    [Fact]
    public async Task RenewAsync_AnswerWithoutAnExpiry_Throws()
    {
        var rig = ClientRig.Answering(HttpStatusCode.OK, "{\"code\":200,\"message\":\"Success\",\"data\":{}}");

        await Assert.ThrowsAsync<DynadotApiException>(
            () => rig.Client.RenewAsync(rig.Connection, rig.Domain, 1, 2027, CancellationToken.None));
    }

    /// <summary>A renewal answer is read, and the year goes in the body.</summary>
    [Fact]
    public async Task RenewAsync_DocumentedAnswer_ReturnsTheExpiry()
    {
        var rig = ClientRig.Answering(
            HttpStatusCode.OK,
            "{\"code\":200,\"message\":\"Success\",\"data\":{\"expiration_date\":\"1800000000000\"}}");

        var reply = await rig.Client.RenewAsync(rig.Connection, rig.Domain, 2, 2027, CancellationToken.None);

        Assert.Equal(DateTimeOffset.FromUnixTimeMilliseconds(1800000000000), reply.Value.ExpiresAt);
        Assert.Equal("{\"duration\":2,\"year\":2027}", rig.OnlyRequest().Body);
    }

    /// <summary>A change that Dynadot confirms without the status shape is not taken for a confirmation.</summary>
    [Fact]
    public async Task SetLockAsync_ConfirmationWithoutTheStatusShape_Throws()
    {
        var rig = ClientRig.Answering(HttpStatusCode.OK, "OK");

        await Assert.ThrowsAsync<DynadotApiException>(
            () => rig.Client.SetLockAsync(rig.Connection, rig.Domain, false, CancellationToken.None));
    }

    /// <summary>The transfer orders are read with their ids and states, and an unknown word throws.</summary>
    [Fact]
    public async Task GetTransfersAsync_DocumentedAnswer_IsRead()
    {
        var rig = ClientRig.Answering(
            HttpStatusCode.OK,
            "{\"code\":200,\"message\":\"Success\",\"data\":{\"domain_transfer_status_list\":["
            + "{\"order_id\":\"234\",\"transfer_status\":\"Transferred\"},"
            + "{\"order_id\":235,\"transfer_status\":\"Created\"}]}}");

        var reply = await rig.Client.GetTransfersAsync(rig.Connection, rig.Domain, CancellationToken.None);

        Assert.Equal(
            new[] { ("234", DynadotTransferState.Transferred), ("235", DynadotTransferState.Pending) },
            reply.Value.Select(order => (order.OrderId, order.State)).ToArray());
        Assert.EndsWith("?transfer_type=transfer_in", rig.OnlyRequest().PathAndQuery, StringComparison.Ordinal);
    }

    /// <summary>An order with an unknown word or an id that is not digits throws.</summary>
    /// <param name="item">The order.</param>
    [Theory]
    [InlineData("{\"order_id\":\"234\",\"transfer_status\":\"Sideways\"}")]
    [InlineData("{\"order_id\":\"../1\",\"transfer_status\":\"Created\"}")]
    [InlineData("{\"transfer_status\":\"Created\"}")]
    [InlineData("null")]
    public async Task GetTransfersAsync_UndocumentedOrder_Throws(string item)
    {
        var rig = ClientRig.Answering(
            HttpStatusCode.OK,
            "{\"code\":200,\"message\":\"Success\",\"data\":{\"domain_transfer_status_list\":[" + item + "]}}");

        await Assert.ThrowsAsync<DynadotApiException>(
            () => rig.Client.GetTransfersAsync(rig.Connection, rig.Domain, CancellationToken.None));
    }

    /// <summary>The authorization code is read, trimmed, and an empty one throws.</summary>
    [Fact]
    public async Task GetAuthCodeAsync_ReadsTheCode_AndRefusesAnEmptyOne()
    {
        var good = ClientRig.Answering(HttpStatusCode.OK, Ok("{\"auth_code\":\" X1 \"}"));
        var empty = ClientRig.Answering(HttpStatusCode.OK, Ok("{\"auth_code\":\" \"}"));

        var reply = await good.Client.GetAuthCodeAsync(good.Connection, good.Domain, CancellationToken.None);

        Assert.Equal("X1", reply.Value.Code);
        await Assert.ThrowsAsync<DynadotApiException>(
            () => empty.Client.GetAuthCodeAsync(empty.Connection, empty.Domain, CancellationToken.None));
    }

    /// <summary>A contact is created from the registry form, and the id of the answer is required.</summary>
    [Fact]
    public async Task CreateContactAsync_SendsTheTwoPartPhone_AndNeedsAnId()
    {
        var good = ClientRig.Answering(HttpStatusCode.OK, Ok("{\"contact_id\":12}"));
        var none = ClientRig.Answering(HttpStatusCode.OK, Ok("{}"));
        var contact = DynadotContacts.Normalize(DynadotHarness.Contact());

        var reply = await good.Client.CreateContactAsync(good.Connection, contact, CancellationToken.None);

        Assert.Equal(12, reply.Value.Id);
        Assert.Contains("\"phone_cc\":\"1\"", good.OnlyRequest().Body, StringComparison.Ordinal);
        await Assert.ThrowsAsync<DynadotApiException>(
            () => none.Client.CreateContactAsync(none.Connection, contact, CancellationToken.None));
    }

    /// <summary>A contact is read into the SDK's form, with the name split at its first space.</summary>
    [Fact]
    public async Task GetContactAsync_DocumentedAnswer_IsRead()
    {
        var rig = ClientRig.Answering(
            HttpStatusCode.OK,
            "{\"code\":200,\"message\":\"Success\",\"data\":{\"contact\":{\"name\":\"Max von Mustermann\","
            + "\"email\":\"max@example.test\",\"phone_number\":\"(555) 0100-456\",\"phone_cc\":\"49\","
            + "\"address1\":\"2 Sample Road\",\"city\":\"Berlin\",\"zip\":\"10115\",\"country\":\"de\"}}}");

        var reply = await rig.Client.GetContactAsync(rig.Connection, new DynadotContactId(9), CancellationToken.None);

        Assert.Equal("Max", reply.Value.FirstName);
        Assert.Equal("von Mustermann", reply.Value.LastName);
        Assert.Equal("+49.5550100456", reply.Value.Phone);
        Assert.Equal("DE", reply.Value.Country);
        Assert.Equal(string.Empty, reply.Value.State);
    }
}
