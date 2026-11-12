using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;

namespace Innovayse.Hostpanel.Plugins.Dynadot.Tests.Support;

/// <summary>
/// A fake Dynadot: an in-process HTTP handler that keeps the state of a few domains, contacts and transfer orders,
/// checks the key and the signature as the documentation describes, applies the changes it is sent and records every
/// request. A test can make it lose the answer of one change after the change is applied, as a dropped connection does.
/// </summary>
internal sealed class FakeDynadotServer : HttpMessageHandler
{
    /// <summary>The start of every path of the API.</summary>
    private const string Root = "restful/v2";

    /// <summary>The day the fake counts a new registration from.</summary>
    private static readonly DateTimeOffset Today = new(2026, 11, 12, 0, 0, 0, TimeSpan.Zero);

    /// <summary>The key of the account the fake accepts.</summary>
    private readonly string _key;

    /// <summary>The secret of the account the fake accepts.</summary>
    private readonly string _secret;

    /// <summary>The domains of the account, by name.</summary>
    private readonly Dictionary<string, FakeDomain> _domains = [];

    /// <summary>The contacts of the account, by id.</summary>
    private readonly Dictionary<int, JsonNode> _contacts = [];

    /// <summary>The incoming transfer orders, by domain name: the id and the status word.</summary>
    private readonly Dictionary<string, List<(int Id, string Status)>> _transfers = [];

    /// <summary>The id the next contact or order gets.</summary>
    private int _nextId = 100;

    /// <summary>Initializes a new instance of the <see cref="FakeDynadotServer"/> class.</summary>
    /// <param name="key">The key of the account.</param>
    /// <param name="secret">The secret of the account.</param>
    public FakeDynadotServer(string key, string secret)
    {
        _key = key;
        _secret = secret;
    }

    /// <summary>Gets every request received, in order.</summary>
    public List<RecordedRequest> Requests { get; } = [];

    /// <summary>Gets the names the fake refuses to register because someone else holds them.</summary>
    public HashSet<string> Taken { get; } = [];

    /// <summary>Gets the names the fake reports as premium names.</summary>
    public HashSet<string> Premium { get; } = [];

    /// <summary>
    /// Gets the names for which the fake already has a queued registration or transfer order but no domain yet.
    /// </summary>
    public HashSet<string> Queued { get; } = [];

    /// <summary>Gets or sets a value that says whether the fake refuses to change the renewal setting.</summary>
    public bool RefuseRenewOption { get; set; }

    /// <summary>Gets or sets a value that says whether the account has too little balance for an order.</summary>
    public bool OutOfFunds { get; set; }

    /// <summary>Gets or sets a value that says whether the next change is applied and then loses its answer.</summary>
    public bool LoseNextAnswer { get; set; }

    /// <summary>Gets or sets a status the fake answers every request with, or null to work as usual.</summary>
    public HttpStatusCode? Fail { get; set; }

    /// <summary>Gets the number of changes that were applied, whatever happened to their answers.</summary>
    public int Applied { get; private set; }

    /// <summary>Gets the number of requests whose signature the fake found wrong.</summary>
    public int BadSignatures { get; private set; }

    /// <summary>Puts a domain in the account.</summary>
    /// <param name="name">The domain name.</param>
    /// <param name="domain">The domain.</param>
    public void AddDomain(string name, FakeDomain domain)
    {
        _domains[name] = domain;
    }

    /// <summary>Gets a domain of the account.</summary>
    /// <param name="name">The domain name.</param>
    /// <returns>The domain.</returns>
    public FakeDomain DomainOf(string name)
    {
        return _domains[name];
    }

    /// <summary>Tells whether the account holds a domain.</summary>
    /// <param name="name">The domain name.</param>
    /// <returns>True when it does.</returns>
    public bool Holds(string name)
    {
        return _domains.ContainsKey(name);
    }

    /// <summary>Stores a contact in the account.</summary>
    /// <param name="contact">The contact as Dynadot writes it.</param>
    /// <returns>The id of the contact.</returns>
    public int AddContact(JsonNode contact)
    {
        var id = _nextId++;
        _contacts[id] = contact;
        return id;
    }

    /// <summary>Gets a contact the account stores.</summary>
    /// <param name="id">The id.</param>
    /// <returns>The contact as Dynadot writes it.</returns>
    public JsonNode ContactOf(int id)
    {
        return _contacts[id];
    }

    /// <summary>Gets the number of contacts the account stores.</summary>
    public int ContactCount => _contacts.Count;

    /// <summary>Gets the status words of the incoming transfer orders of a domain.</summary>
    /// <param name="name">The domain name.</param>
    /// <returns>The words, in order.</returns>
    public List<string> TransferStatuses(string name)
    {
        return _transfers.TryGetValue(name, out var orders) ? orders.Select(order => order.Status).ToList() : [];
    }

    /// <summary>Finishes the pending transfers of a domain: the domain arrives in the account.</summary>
    /// <param name="name">The domain name.</param>
    public void CompleteTransfer(string name)
    {
        _transfers[name] = _transfers[name].Select(order => (order.Id, "Transferred")).ToList();
        _domains[name] = new FakeDomain { Expires = new DateTimeOffset(2028, 3, 1, 0, 0, 0, TimeSpan.Zero) };
    }

    /// <summary>Finishes the pending transfers of a domain while the domain has not shown in the account yet.</summary>
    /// <param name="name">The domain name.</param>
    public void FinishTransferWithoutDomain(string name)
    {
        _transfers[name] = _transfers[name].Select(order => (order.Id, "Transferred")).ToList();
    }

    /// <summary>Marks the pending transfers of a domain as failed.</summary>
    /// <param name="name">The domain name.</param>
    public void FailTransfer(string name)
    {
        _transfers[name] = _transfers[name].Select(order => (order.Id, "Failed")).ToList();
    }

    /// <summary>Gets the account contact as the fake stores it, for a test that checks what was sent.</summary>
    /// <param name="domain">The domain name.</param>
    /// <returns>The registrant contact of the domain.</returns>
    public JsonNode RegistrantOf(string domain)
    {
        return _contacts[_domains[domain].RegistrantContactId];
    }

    /// <inheritdoc/>
    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var recorded = await RecordedRequest.ReadAsync(request, cancellationToken);
        Requests.Add(recorded);
        var response = Answer(recorded);
        response.RequestMessage = request;
        return response;
    }

    /// <summary>Builds a JSON response in the shape of the API.</summary>
    /// <param name="status">The HTTP status.</param>
    /// <param name="data">The data, or null for an answer without data.</param>
    /// <returns>The response.</returns>
    private static HttpResponseMessage Json(HttpStatusCode status, JsonNode? data)
    {
        var body = new JsonObject { ["code"] = (int)status, ["message"] = status.ToString() };
        if (data is not null)
        {
            body["data"] = data;
        }

        return ScriptedHandler.Reply(status, body.ToJsonString());
    }

    /// <summary>Builds a refusing response in the shape of the API.</summary>
    /// <param name="status">The HTTP status.</param>
    /// <param name="sentence">The sentence of the error.</param>
    /// <returns>The response.</returns>
    private static HttpResponseMessage Refuse(HttpStatusCode status, string sentence)
    {
        var body = new JsonObject
        {
            ["code"] = (int)status,
            ["message"] = status.ToString(),
            ["error"] = new JsonObject { ["description"] = sentence },
        };
        return ScriptedHandler.Reply(status, body.ToJsonString());
    }

    /// <summary>Tells whether the documentation asks for a signature on a call.</summary>
    /// <param name="method">The method.</param>
    /// <param name="action">The last segment of the path.</param>
    /// <returns>False for the calls the documentation marks as not needing one.</returns>
    private static bool NeedsSignature(HttpMethod method, string action)
    {
        return !(method == HttpMethod.Get && action is "search" or "transfer_status");
    }

    /// <summary>Writes the contact members the fake keeps, from a request body.</summary>
    /// <param name="contact">The contact object of a request.</param>
    /// <returns>A copy the fake can store.</returns>
    private static JsonNode CopyOf(JsonNode contact)
    {
        return JsonNode.Parse(contact.ToJsonString()) ?? new JsonObject();
    }

    /// <summary>Answers a recorded request.</summary>
    /// <param name="request">The request.</param>
    /// <returns>The response.</returns>
    private HttpResponseMessage Answer(RecordedRequest request)
    {
        if (Fail is { } status)
        {
            return Refuse(status, "Registry connection offline");
        }

        if (request.Authorization != "Bearer " + _key)
        {
            return Refuse(HttpStatusCode.Unauthorized, "The provided API key is invalid, expired, or missing.");
        }

        var path = request.PathAndQuery.Split('?')[0];
        var parts = path.Trim('/').Split('/');
        var action = parts[^1];
        if (NeedsSignature(request.Method, action) && request.Signature != Sign(request))
        {
            BadSignatures++;
            return Refuse(HttpStatusCode.Unauthorized, "The provided API key is invalid, expired, or missing.");
        }

        var changes = request.Method != HttpMethod.Get;
        var response = Route(request, parts);
        if (changes && (int)response.StatusCode < 300)
        {
            Applied++;
            if (LoseNextAnswer)
            {
                LoseNextAnswer = false;
                throw new HttpRequestException("The connection was lost.");
            }
        }

        return response;
    }

    /// <summary>Computes the signature the documentation describes for a request.</summary>
    /// <param name="request">The request.</param>
    /// <returns>The signature.</returns>
    private string Sign(RecordedRequest request)
    {
        var text = _key + "\n" + request.PathAndQuery + "\n" + request.RequestId + "\n" + request.Body;
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(_secret));
        return Convert.ToBase64String(hmac.ComputeHash(Encoding.UTF8.GetBytes(text)));
    }

    /// <summary>Finds the handler of a request by its path.</summary>
    /// <param name="request">The request.</param>
    /// <param name="parts">The segments of the path.</param>
    /// <returns>The response.</returns>
    private HttpResponseMessage Route(RecordedRequest request, string[] parts)
    {
        var tail = string.Join('/', parts.Skip(2));
        if (tail == "accounts/info")
        {
            return Json(HttpStatusCode.OK, new JsonObject { ["account_info"] = new JsonObject() });
        }

        if (tail == "contacts" && request.Method == HttpMethod.Post)
        {
            return CreateContact(request);
        }

        if (parts.Length == 4 && parts[2] == "contacts")
        {
            return ReadContact(int.Parse(parts[3]));
        }

        if (parts.Length >= 5 && parts[2] == "orders")
        {
            return CancelOrder(parts[3], request);
        }

        if (parts.Length >= 4 && parts[2] == "domains")
        {
            return RouteDomain(request, parts[3], parts.Length == 5 ? parts[4] : string.Empty);
        }

        return Refuse(HttpStatusCode.NotFound, "Unknown path " + Root);
    }

    /// <summary>Answers a call about one domain.</summary>
    /// <param name="request">The request.</param>
    /// <param name="name">The domain name.</param>
    /// <param name="action">The sub resource, or an empty text.</param>
    /// <returns>The response.</returns>
    private HttpResponseMessage RouteDomain(RecordedRequest request, string name, string action)
    {
        var body = request.Body.Length == 0 ? new JsonObject() : JsonNode.Parse(request.Body)!.AsObject();
        switch (action)
        {
            case "search":
                return Search(name);
            case "register":
                return Register(name, body);
            case "transfer_in":
                return TransferIn(name, body);
            case "transfer_status":
                return TransferStatus(name);
        }

        if (!_domains.TryGetValue(name, out var domain))
        {
            return Refuse(HttpStatusCode.NotFound, "Can not find the domain in the account.");
        }

        return action switch
        {
            "" => Info(name, domain),
            "renew" => Renew(domain, body),
            "transfer_auth_code" => Json(HttpStatusCode.OK, new JsonObject { ["auth_code"] = domain.AuthCode }),
            "nameservers" => Change(() => domain.Nameservers = Servers(body)),
            "renew_option" when RefuseRenewOption => Refuse(HttpStatusCode.PaymentRequired, "Insufficient funds."),
            "renew_option" => Change(() => domain.RenewOption = body["renew_option"]!.GetValue<string>()),
            "privacy" => Change(() => domain.Privacy = body["privacy_level"]!.GetValue<string>()),
            "domain_lock" => Change(() => domain.Locked = body["lock"]!.GetValue<bool>()),
            "contacts" => Change(() => domain.RegistrantContactId = body["registrant_contact_id"]!.GetValue<int>()),
            "records" => Records(request.Method, domain, body),
            _ => Refuse(HttpStatusCode.NotFound, "Unknown action."),
        };
    }

    /// <summary>Runs a change and answers that it worked.</summary>
    /// <param name="change">The change.</param>
    /// <returns>The response.</returns>
    private static HttpResponseMessage Change(Action change)
    {
        change();
        return Json(HttpStatusCode.OK, null);
    }

    /// <summary>Answers a search.</summary>
    /// <param name="name">The domain name.</param>
    /// <returns>The response.</returns>
    private HttpResponseMessage Search(string name)
    {
        var available = !_domains.ContainsKey(name) && !Taken.Contains(name);
        return Json(
            HttpStatusCode.OK,
            new JsonObject
            {
                ["domain_name"] = name,
                ["available"] = available ? "Yes" : "No",
                ["premium"] = Premium.Contains(name) ? "yes" : "no",
            });
    }

    /// <summary>Answers a read of one domain.</summary>
    /// <param name="name">The domain name.</param>
    /// <param name="domain">The domain.</param>
    /// <returns>The response.</returns>
    private HttpResponseMessage Info(string name, FakeDomain domain)
    {
        var glue = new JsonObject
        {
            ["glue_type"] = domain.GlueType,
            ["nameserver_list"] = new JsonArray(domain.Nameservers
                .Select(server => (JsonNode)new JsonObject { ["server_name"] = server }).ToArray()),
            ["dns_main_list"] = new JsonArray(domain.MainRecords
                .Select(r => (JsonNode)new JsonObject
                {
                    ["record_type"] = r.Type,
                    ["record_value1"] = r.Value1,
                    ["record_value2"] = r.Value2,
                }).ToArray()),
            ["dns_sub_list"] = new JsonArray(domain.SubRecords
                .Select(r => (JsonNode)new JsonObject
                {
                    ["sub_host"] = r.Host,
                    ["record_type"] = r.Type,
                    ["record_value1"] = r.Value1,
                    ["record_value2"] = r.Value2,
                }).ToArray()),
            ["ttl"] = domain.Ttl.ToString(System.Globalization.CultureInfo.InvariantCulture),
        };
        var info = new JsonObject
        {
            ["domain_name"] = name,
            ["expiration_date"] = domain.Expires.ToUnixTimeMilliseconds(),
            ["glue_info"] = glue,
            ["registrant_contact_id"] = domain.RegistrantContactId,
            ["locked"] = domain.Locked ? "Yes" : "No",
            ["privacy"] = domain.Privacy,
            ["renew_option"] = domain.RenewOption,
            ["status"] = domain.Status,
        };
        return Json(HttpStatusCode.OK, new JsonObject { ["domain_info"] = info });
    }

    /// <summary>Answers a registration.</summary>
    /// <param name="name">The domain name.</param>
    /// <param name="body">The request body.</param>
    /// <returns>The response.</returns>
    private HttpResponseMessage Register(string name, JsonObject body)
    {
        if (_domains.ContainsKey(name))
        {
            return Refuse(
                HttpStatusCode.Conflict,
                "The domain is already owned by your account and cannot be purchased again.");
        }

        if (Queued.Contains(name))
        {
            return Refuse(HttpStatusCode.Conflict, "Order exists already.");
        }

        if (Taken.Contains(name))
        {
            return Refuse(HttpStatusCode.Conflict, "The domain is not available");
        }

        if (Premium.Contains(name))
        {
            return Refuse(
                HttpStatusCode.Conflict,
                "This domain is a premium domain, please use register_premium option.");
        }

        if (OutOfFunds)
        {
            return Refuse(HttpStatusCode.PaymentRequired, "Insufficient funds.");
        }

        var order = body["domain"]!.AsObject();
        var contactId = _nextId++;
        _contacts[contactId] = CopyOf(order["registrant_contact"]!);
        var domain = new FakeDomain
        {
            Expires = Today.AddYears(order["duration"]!.GetValue<int>()),
            Privacy = order["privacy"]!.GetValue<string>(),
            RegistrantContactId = contactId,
        };
        if (order["name_server_list"] is JsonArray servers)
        {
            domain.Nameservers = servers.Select(server => server!.GetValue<string>()).ToList();
        }

        _domains[name] = domain;
        return Json(
            HttpStatusCode.OK,
            new JsonObject { ["domain_name"] = name, ["expiration_date"] = domain.Expires.ToUnixTimeMilliseconds() });
    }

    /// <summary>Answers a renewal.</summary>
    /// <param name="domain">The domain.</param>
    /// <param name="body">The request body.</param>
    /// <returns>The response.</returns>
    private HttpResponseMessage Renew(FakeDomain domain, JsonObject body)
    {
        if (domain.RenewalQueued)
        {
            return Refuse(HttpStatusCode.Conflict, "Order exists already.");
        }

        if (body["year"]!.GetValue<int>() != domain.Expires.UtcDateTime.Year)
        {
            return Refuse(HttpStatusCode.BadRequest, "Expiration year does not match.");
        }

        if (OutOfFunds)
        {
            return Refuse(HttpStatusCode.PaymentRequired, "Insufficient funds.");
        }

        domain.Expires = domain.Expires.AddYears(body["duration"]!.GetValue<int>());
        var expiry = domain.Expires.ToUnixTimeMilliseconds();
        return Json(HttpStatusCode.OK, new JsonObject { ["expiration_date"] = expiry });
    }

    /// <summary>Answers an incoming transfer.</summary>
    /// <param name="name">The domain name.</param>
    /// <param name="body">The request body.</param>
    /// <returns>The response.</returns>
    private HttpResponseMessage TransferIn(string name, JsonObject body)
    {
        if (_domains.ContainsKey(name) || body["domain"]!["auth_code"] is null)
        {
            return Refuse(HttpStatusCode.Conflict, "The domain is not available");
        }

        if (Queued.Contains(name))
        {
            return Refuse(HttpStatusCode.Conflict, "Order exists already.");
        }

        if (!_transfers.TryGetValue(name, out var orders))
        {
            orders = [];
            _transfers[name] = orders;
        }

        orders.Add((_nextId++, "Created"));
        return Json(HttpStatusCode.Accepted, null);
    }

    /// <summary>Answers a read of the incoming transfer orders of a domain.</summary>
    /// <param name="name">The domain name.</param>
    /// <returns>The response.</returns>
    private HttpResponseMessage TransferStatus(string name)
    {
        if (!_transfers.TryGetValue(name, out var orders) || orders.Count == 0)
        {
            return Refuse(HttpStatusCode.NotFound, "Can not find the transferring order in the domain.");
        }

        var list = new JsonArray(orders
            .Select(order => (JsonNode)new JsonObject
            {
                ["order_id"] = order.Id.ToString(System.Globalization.CultureInfo.InvariantCulture),
                ["transfer_status"] = order.Status,
            }).ToArray());
        return Json(HttpStatusCode.OK, new JsonObject { ["domain_transfer_status_list"] = list });
    }

    /// <summary>Answers the cancellation of a transfer order.</summary>
    /// <param name="orderId">The order id.</param>
    /// <param name="request">The request.</param>
    /// <returns>The response.</returns>
    private HttpResponseMessage CancelOrder(string orderId, RecordedRequest request)
    {
        var name = JsonNode.Parse(request.Body)!["domain_name"]!.GetValue<string>();
        if (!_transfers.TryGetValue(name, out var orders) || orders.All(order => order.Id.ToString() != orderId))
        {
            return Refuse(HttpStatusCode.NotFound, "No order found.");
        }

        _transfers[name] = orders.Select(order => order.Id.ToString() == orderId ? (order.Id, "Cancelled") : order)
            .ToList();
        return Json(HttpStatusCode.OK, null);
    }

    /// <summary>Answers the creation of a contact.</summary>
    /// <param name="request">The request.</param>
    /// <returns>The response.</returns>
    private HttpResponseMessage CreateContact(RecordedRequest request)
    {
        var id = _nextId++;
        _contacts[id] = CopyOf(JsonNode.Parse(request.Body)!["contact"]!);
        return Json(HttpStatusCode.OK, new JsonObject { ["contact_id"] = id });
    }

    /// <summary>Answers a read of a contact.</summary>
    /// <param name="id">The contact id.</param>
    /// <returns>The response.</returns>
    private HttpResponseMessage ReadContact(int id)
    {
        return _contacts.TryGetValue(id, out var contact)
            ? Json(HttpStatusCode.OK, new JsonObject { ["contact"] = CopyOf(contact) })
            : Refuse(HttpStatusCode.NotFound, "Can not find the contact.");
    }

    /// <summary>Answers an addition of records to the zone or a removal from it.</summary>
    /// <param name="method">The method.</param>
    /// <param name="domain">The domain.</param>
    /// <param name="body">The request body.</param>
    /// <returns>The response.</returns>
    private static HttpResponseMessage Records(HttpMethod method, FakeDomain domain, JsonObject body)
    {
        var mains = (body["dns_main_list"] as JsonArray ?? []).Select(node => node!.AsObject()).ToList();
        var subs = (body["dns_sub_list"] as JsonArray ?? []).Select(node => node!.AsObject()).ToList();
        if (method == HttpMethod.Post)
        {
            if (body["add_dns_to_current_setting"]?.GetValue<bool>() != true)
            {
                domain.MainRecords.Clear();
                domain.SubRecords.Clear();
            }

            domain.MainRecords.AddRange(mains.Select(MainOf));
            domain.SubRecords.AddRange(subs.Select(SubOf));
            return Json(HttpStatusCode.OK, null);
        }

        domain.MainRecords.RemoveAll(
            held => mains.Select(MainOf).Any(m => m.Type == held.Type && m.Value1 == held.Value1));
        domain.SubRecords.RemoveAll(held => subs.Select(SubOf).Any(s => s.Host == held.Host && s.Type == held.Type
            && s.Value1 == held.Value1));
        return Json(
            HttpStatusCode.OK,
            new JsonObject { ["main_record_removed_count"] = mains.Count, ["sub_record_removed_count"] = subs.Count });
    }

    /// <summary>Reads the nameservers of a request body.</summary>
    /// <param name="body">The request body.</param>
    /// <returns>The host names.</returns>
    private static List<string> Servers(JsonObject body)
    {
        return body["nameserver_list"]!.AsArray().Select(server => server!.GetValue<string>()).ToList();
    }

    /// <summary>Reads a record of the apex from a request object.</summary>
    /// <param name="node">The object.</param>
    /// <returns>The type and the values.</returns>
    private static (string Type, string Value1, string? Value2) MainOf(JsonObject node)
    {
        return (Text(node, "record_type"), Text(node, "record_value1"), Optional(node, "record_value2"));
    }

    /// <summary>Reads a record of a sub host from a request object.</summary>
    /// <param name="node">The object.</param>
    /// <returns>The sub host, the type and the values.</returns>
    private static (string Host, string Type, string Value1, string? Value2) SubOf(JsonObject node)
    {
        return (
            Text(node, "sub_host"),
            Text(node, "record_type"),
            Text(node, "record_value1"),
            Optional(node, "record_value2"));
    }

    /// <summary>Reads a text member of a request object.</summary>
    /// <param name="node">The object.</param>
    /// <param name="name">The member name.</param>
    /// <returns>The text.</returns>
    private static string Text(JsonObject node, string name)
    {
        return node[name]!.GetValue<string>();
    }

    /// <summary>Reads an optional text member of a request object.</summary>
    /// <param name="node">The object.</param>
    /// <param name="name">The member name.</param>
    /// <returns>The text, or null.</returns>
    private static string? Optional(JsonObject node, string name)
    {
        return node[name]?.GetValue<string>();
    }
}
