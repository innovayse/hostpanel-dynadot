# Hostpanel Dynadot plugin

[Hostpanel](https://github.com/innovayse/hostpanel) |
[Documentation](https://hostpanel.innovayse.com/docs/)

A domain registrar plugin for [Hostpanel](https://github.com/innovayse/hostpanel) that sells and manages domains through
the Dynadot RESTful API. It is owned and published by Innovayse. It is an external plugin: a separate .NET class library
that references only the published `Hostpanel.Sdk` package and implements `IRegistrarOperationsPlugin`.

- Plugin id: `dynadot`, type `Registrar`, capability `registrarOperations`, manifest version 2.
- SDK: `Hostpanel.Sdk` **3.19.0** from nuget.org, pinned in `Directory.Packages.props`. The manifest declares
  `"sdkVersion": "1.0"`, the plugin contract level the host accepts (exactly that value), which is not the package
  version. It needs a host from 0.12.0, the first release that ships this SDK (`minHostVersion`).
- Target: `net8.0`.
- License: proprietary, all rights reserved by Innovayse (see `LICENSE`).

## Which Dynadot API

Dynadot documents two APIs. The older one (API3) takes the key in the query string and answers in text, XML or JSON. The
RESTful API is the one the documentation page lists as current: version 2.0.0, with JSON bodies, an `Authorization:
Bearer` header, an HMAC signature header for the calls that change or read private data, a sandbox host and one table of
errors per call. This plugin uses the RESTful API version 2 (`/restful/v2/...`) only. The key is never in an address.

The documentation page itself carries a beta notice (endpoints, fields and error codes may change without notice), which
is one more reason the plugin only acts on documented statuses and sentences and throws on anything else.

## What it does

One plugin instance serves one Dynadot account, which arrives with each call as the `RegistrarConnection` the admin saved.
The plugin keeps no state between calls. The reference of a domain is its name, in lower case, the same on the first call
and on every repeat.

- **Check availability** (`GET /domains/{domain}/search`): A name is available when Dynadot says so and says the name is
  not a premium name. Premium names are not sold: the plugin never sends `register_premium` or `transfer_premium`. An
  available premium name is answered as not available with the reason `Premium` and no price, because the search answer
  documents none. A taken name carries no reason, because the answer does not say why it is not available.
- **Register** (`GET /domains/{domain}`, `POST /domains/{domain}/register`, `PUT /domains/{domain}/renew_option`): The
  account is read first: a domain it holds is answered `AlreadyApplied` and nothing is bought. The registrant, the
  administrative, the technical and the billing contact are each sent in their own role, and a role the host sent no
  contact for gets the registrant. Every one of the four must be complete, or the order is refused as `ContactInvalid`.
  Dynadot documents no place for the registry attributes some top level domains need, so an order with extended
  attributes is refused as `TldNotSupported` before anything is sent, instead of being registered without them. The
  consent record of the host (`Agreement`) is not sent, because Dynadot has no member for it. The renewal setting is
  written after the purchase (`auto` or `donot`), so the account default never decides it. If that follow-up call is
  refused the registration throws, the host repeats it, and the repeat finds the domain and writes the setting again.
  Privacy is `full` or `off`.
- **Transfer in** (`GET /domains/{domain}`, `GET /domains/{domain}/transfer_status`, `POST /domains/{domain}/transfer_in`):
  A domain the account holds, or an incoming order that is still being worked on, is `AlreadyApplied`, so a repeat after
  a lost answer finds the earlier order. The period is one year, because Dynadot allows no other: a transfer whose `Years`
  is not 1 is refused as `Other` before anything is sent, and the contacts, the extended attributes and the agreement are
  handled as for a registration. Dynadot answers 200 or 202 without an order id, so the order is polled by the domain name.
- **Renew** (`GET /domains/{domain}`, `POST /domains/{domain}/renew`): Dynadot wants the year the registration now ends
  in, so the domain is read first. Idempotent through `CurrentExpiresAt`: when the expiry Dynadot shows is already at or
  past that date plus the years, the answer is `AlreadyApplied` and nothing is sent. Without `CurrentExpiresAt` (the host
  always sends it) a repeat of a renewal whose answer was lost cannot be told from a new one and renews again. A renewal
  that meets the sentence `Order exists already.`, which the documentation lists for the renewal, finds the earlier
  order: the answer is `AlreadyApplied` with an order that keeps polling, as for a registration or a transfer.
- **Check an order** (`GET /domains/{domain}`, `GET /domains/{domain}/transfer_status`): Active ends the polling, a word
  that takes the domain away is refused, a transfer order that failed is refused as `TransferNotAllowed`, and a pending
  order keeps polling.
- **Cancel a transfer** (`GET /domains/{domain}/transfer_status`, `POST /orders/{order_id}/cancel_transfer`): The waiting
  order is found by the domain name. When no order is waiting any more it is `AlreadyApplied`, when there never was one
  `NotFound`, and a transfer that is complete is refused.
- **Prepare an outgoing transfer** (`PUT /domains/{domain}/domain_lock`): Unlocks the domain; one that is not locked is
  `AlreadyApplied`. **Authorization code** (`GET /domains/{domain}/transfer_auth_code`): Read without `new_code` and
  without `unlock_domain_for_transfer`, so reading it changes nothing.
- **Nameservers** (`PUT /domains/{domain}/nameservers`), **auto renewal** (`PUT .../renew_option`), **WHOIS privacy**
  (`PUT .../privacy`, `full` or `off`) and **lock** (`PUT .../domain_lock`): A state that is already as wanted is
  `AlreadyApplied`. A domain whose renewal follows the account default (`reset`) or whose privacy is `partial` is changed
  for either wish.
- **Read and replace the contact** (`GET /contacts/{id}`, `POST /contacts`, `PUT /domains/{domain}/contacts`): Dynadot
  keeps contacts in the account and a domain points at four of them. A new contact is created and assigned in every role,
  because a contact can be shared by several domains, so changing it in place would change those too. The same contact as
  the registrant is `AlreadyApplied`. The domain read documents only the registrant contact, so the roles that are held
  cannot be compared: a change that gives the administrative, technical or billing role a contact different from the
  registrant is refused as `Other`, and extended attributes are refused as `TldNotSupported`, rather than applied to every
  role or dropped. Dynadot has one name field, so the first and the last name are joined with a space
  and split at the first space when read. That loses the boundary for a name of several words: a first name `Anna Maria`
  with the last name `Smith` is read back as `Anna` and `Maria Smith`. The whole name is kept and sent unchanged, so
  nothing reaches the registry wrong; only the split on a read is a guess, and no structured field for it is documented.
- **DNS records** (`GET /domains/{domain}`, `POST` and `DELETE` on `/domains/{domain}/records`): See below.
- **Test the connection** (`GET /accounts/info`): Never throws for a Dynadot that cannot be reached; a rejected key or
  signature is `AuthenticationFailed`. No version or count is made up.
- **Status on the Integrations page** (`IPluginStatus`, the same `GET /accounts/info`): The connection test over the
  saved settings, shown as healthy or unavailable with a fixed sentence (not configured, key or secret refused,
  unreachable). The detail never holds the key, the secret or a word of Dynadot.

All calls go through the host's `IPanelTransport`; the plugin never creates its own `HttpClient`.

### DNS records

Dynadot gives no id to a single record. Records are added to the zone as it is (`add_dns_to_current_setting` is always
`true`, because its default replaces the whole zone) and removed by giving the record. Add, update and delete read the zone
first, find the record by type, name and value, and send only what is missing, so a repeat finds the work done. An update
adds the new record first and then removes the old one, so an interruption never loses it. A record at the apex goes in
the main list and any other record in the sub list.

The time to live belongs to the whole zone at Dynadot, so it is never written, a record is read with the time to live of
the zone, and a change of the time to live alone is refused as `DnsRecordInvalid`, because nothing can be written for it. The zone is Dynadot's only when the domain's
`glue_type` is `dns`; for a domain that uses other nameservers no records are listed and a change is refused, so the
plugin never moves a domain to Dynadot's servers as a side effect. Supported types are A, AAAA, CNAME, MX, TXT and NS
(NS not at the apex, where Dynadot does not accept it). A service record needs a weight and a port in one value that the
contract has no members for, so it is refused when written; types the contract does not know (for example CAA, forward
and stealth forwarding) are left out when the zone is read.

### Refusals and the answers that throw

A refusal comes only from a documented status or a documented sentence. 401 is `AccessDenied` and 402 is
`InsufficientFunds`, whatever the sentence. Dynadot's error has no code of its own, only a sentence, so for the other
statuses the sentence is the discriminator and is compared whole and exactly (never built from what the caller sent; the
one placeholder the documentation writes is filled with the checked domain name) with a table of the documented ones: a
409 sentence that says the name is not available or is a premium name is `DomainUnavailable`, the 409 sentence
`Order exists already.` is an order already placed (see below), a 403 sentence that says the account may not order is
`AccessDenied`, a 400 sentence that names a contact field is `ContactInvalid` and one that names a nameserver is
`NameserverInvalid`, a 404 sentence that says the account does not hold what was asked for is an absence, and the one
that says the key has no account is `AccessDenied`. This exception to deciding from the status and code alone is written
in [rules/code-style.md](rules/code-style.md). Everything else throws: any other 400, 403 or 409, a 404 with a sentence
the documentation does not give, a status the documentation gives for no refusal, a body that is not JSON of the
documented shape, a body whose `code` differs from the HTTP status, a word outside the documented ones, and a
confirmation without the member that proves the work. The sentence that starts `There is another command processing for`
and goes on with a name (the documentation ends it with a variable) throws the kind `Busy`, so the host retries later
instead of being told the work was refused; those words with no name after them are an unexpected answer.

The first registration depends on one sentence, because Dynadot gives no code for it: `GET /domains/{domain}` answers a
domain the account does not hold with a 404 and `Can not find the domain in the account.`, and only that exact sentence
means the domain is free to register. Any other 404 sentence throws, so a changed sentence stops the registration with a
retryable error instead of looping or ordering twice; a test pins that a changed sentence throws, both at the client and
for the first registration. The documentation page of the API describes an answer as the parts `Code`, `Message` and
`Data` and gives no error name or error code beyond the status, so there is no structured signal to use instead (checked
on 20 November 2026); the sentence tables stay until Dynadot publishes one. A registration, a transfer or a renewal that meets
`Order exists already.` (an earlier try was queued or its answer was lost) is answered `AlreadyApplied` with an order
that keeps polling, as a transfer does when it finds its earlier order. The documentation lists that sentence for the
transfer and the renewal, not for the registration, which is answered the same way. A domain bought whose renewal
setting is then refused throws the kind `Incomplete`; the host repeats the registration, which finds the domain and
writes the setting again.

Vendor words (a status, a renewal or privacy word, a record type, a premium word, the `Yes` and `No` of a flag) are read
from explicit tables and compared exactly: same case, no trimming. A word outside a table is an unexpected answer and
throws.

Rate limiting (429), a server error (5xx), a missed deadline, a transport failure (including one while the body is read),
an answer from another host, port or scheme, and an answer longer than 4 MiB throw `DynadotApiException`, whose `Kind`
says which (`RateLimited`, `ServerError`, `Unreachable`, `TimedOut`, `TooLarge`, `RedirectedAway`, `Unexpected`, `Busy`, `Incomplete`). The
message is a fixed phrase with the operation, the kind, the status and the request id, never a body or an address. The
deadline runs on the plugin's `TimeProvider`.

### Signature and the key

Every request carries `Authorization: Bearer {key}`, `Accept: application/json` and an `X-Request-ID` that is a UUID. The
calls the documentation marks as needing a signature also carry `X-Signature`: the base64 text of the HMAC-SHA256, keyed
with the API secret, of the key, the path with its query, the request id and the body, each on a line of its own. Calls the
documentation marks as not needing one (the search and the transfer status) are sent without it. The documentation marks
the removal of records as not needing one either, but the plugin signs it over its body like every call that changes
data (see the assumptions below). The secret only signs and is never sent; neither it nor the key is ever in an
address, a log line, an exception or a printed record.

### Not offered

The plugin offers an operation only when Dynadot documents the call. These are not offered:

- The price list of the top level domains: `GET /domains/get_tld_price` documents its register and renew prices as lists
  whose members it does not describe (its example shows them empty) and the transfer price as text such as `--`. A search
  gives prices for one name only. The operation answers `NotSupported`.
- E-mail forwarding rules: the documentation describes the type of the setting with two vocabularies (`donot`, `mx`,
  `forward` and `mtype_none`, `mtype_mx`, `mtype_forward`), so the wire value cannot be fixed without the sandbox.
- The WHOIS lookup and a DNS management switch: Dynadot has no such call.

- Child nameservers (hosts), DNSSEC, the list of the domains of the account, the account balance and the restore of a
  domain in redemption: the public documentation of the RESTful API gives no path, body or answer for them that could be
  read, so none is offered until they are documented. The older API has such commands, which are not used.
- Per role contacts on a change of the contacts, for the reason given under the contact above.

The manifest declares only `registrarOperations`.

## Credentials and environments

The host builds the `RegistrarConnection` from the saved settings by the `connectionRole` each setting declares in
`plugin.json` (SDK 3.19.0), whatever the setting is called:

- `api_username` (role `accountName`) sets the connection member `AccountName`: the API key. Stored encrypted.
- `api_key` (role `apiKey`) sets the connection member `ApiKey`: the API secret of the same key. Stored encrypted.
- `test_mode` (role `testMode`) sets the connection member `TestMode`: use the sandbox.

A key or secret with a character outside letters, digits, hyphen and underscore is refused before anything is sent.

The live API (`https://api.dynadot.com`) and the sandbox (`https://api-sandbox.dynadot.com`) never mix. `DynadotConnection`
picks the address in one place: with the test mode on it is the sandbox host, with it off the live host, both on port 443. A
saved address is accepted only when it is the plain https address of that host; anything else is refused and nothing is
sent (`AccessDenied`, or `NotConfigured` for the connection test). The final address of every answer is checked again after
redirects.

## Assumptions to verify against Dynadot

The tests run against a fake Dynadot written from the documentation of the RESTful API version 2, not against the real one.
No call has been made to Dynadot. What the documentation states is not listed here. These points are unverified; check
them in the sandbox before the first release:

- The key and the secret are the pair the API settings page shows as the key and the secret, and neither contains a
  character outside letters, digits, hyphen and underscore.
- The `X-Signature` of a call is computed over the path and the query exactly as sent, and over the body exactly as sent
  (compact JSON, UTF-8).
- Time stamps (`expiration_date`) are in milliseconds since 1970, as the examples suggest. The renewal year is the UTC year
  of the expiry.
- Flags (`available` of a search, `locked` of a domain) come as a JSON boolean or as the exact words `Yes` and `No`. The
  documentation types them as booleans and its examples show those two words; any other spelling, such as lower case, is
  an unexpected answer and throws.
- The sentences of the tables in `DynadotFailures` are the ones the documentation lists in the error lists of the calls
  the plugin makes (checked against the documentation on 12 November 2026), with the placeholder of the domain name
  filled in. That the live and sandbox answers use exactly these words is not checked; a sentence that differs makes the
  call throw and is never taken for a refusal.
- The status of a domain is `active` for a usable domain, and every other word of the documented list is final. The
  status of a transfer order is `Transferred` when complete, `Created` or `Added` while pending, and `Failed`,
  `Not Transfered`, `Cancelled` or `Canceled` when it failed; the documentation gives these words for order items, and
  its transfer status call shows only `Transferred`.
- The renewal and privacy words that `domain_info` shows are the ones the setting calls take (`auto`, `donot`, `reset`;
  `off`, `partial`, `full`).
- The register and transfer bodies take the four contacts in `registrant_contact`, `admin_contact`, `tech_contact` and
  `billing_contact`, as the documentation shows, and take no member for registry attributes or for consent. Whether a
  top level domain that needs such attributes can be registered through the RESTful API at all is not known.
- A registration that leaves the contact roles and the nameservers out would use the account defaults, so all four contacts
  are sent; Dynadot's own nameservers are used when the host sends none.
- A transfer in is accepted with 200 or 202, and an order id is not returned, so the order is found by the transfer status.
- `GET /domains/{domain}` answers a domain the account does not hold with a 404 and the sentence `Can not find the domain
  in the account.`, which every first registration depends on.
- Removing records with a signed body on `DELETE` is accepted. The documentation of the removal marks the signature as
  not required and documents a JSON body, while its general text says a `DELETE` has no body. The plugin sends the body
  and signs it like every call that changes data; the documentation does not settle whether Dynadot accepts that.
- A zone is Dynadot's when `glue_type` is `dns`, and `domain_info` lists the records of the zone in `glue_info` as the
  records call does. The documentation lists the glue types in lower case, but its example writes one in capitals
  (`REGISTRAR_PARKING`); the plugin matches the lower case word exactly.
- The host reads the status of the plugin with `IPluginStatus.GetStatusAsync`, which carries no connection. The saved
  settings are in the plugin configuration under `integration:dynadot:{key}`, and the plugin builds the connection from
  them as the host does for a call.
- The public documentation page lists the signature input (the key, the path with its query, the request id and the
  body, joined by newlines, HMAC-SHA256 with the secret, base64) as the plugin builds it. It does not state the unit of
  a time stamp, the spelling of a flag, the words of a transfer order, the body of the removal of records or the shape
  of the price list, so those lines of this list stay open until the sandbox settles them (checked on 20 November 2026).
- The host maps `api_username` to the account name, `api_key` to the API key and `test_mode` to the test mode.

## Brand assets

The icon (`src/Innovayse.Hostpanel.Plugins.Dynadot/assets/icon.svg`), the wordmark kept in `design/dynadot-logo.svg` and the
mark in the cover and the screenshots are the official Dynadot logo from the brand assets that Dynadot publishes at
<https://www.dynadot.com/digital-media-resources> (the file `Dynadot Branding Logo Assets.zip`, files
`SVG/Primary/Dynadot-Icon-Blue.svg` and `SVG/Primary/Dynadot-Primary-Blue.svg`). They are not altered, except that the
icon has `role="img"` and a `<title>`. The cover and the three screenshots are 1600 by 1000 WebP images made from the SVG
files in `design/`, which embed the logo unchanged. Dynadot's logo guidelines apply to every use.

## Development

Build and test with the .NET 8 SDK: `dotnet test`. CI runs `dotnet format --verify-no-changes`, a Release build with warnings
as errors, the tests, and stages the package folder. See `rules/` for the house rules and `CONTRIBUTING.md`.
