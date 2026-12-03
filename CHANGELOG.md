# Changelog

All notable changes to this plugin are documented here. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the plugin follows
[Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [1.4.0] - 2026-12-02

### Changed

- Built on `Hostpanel.Sdk` 3.19.0; `minHostVersion` is 0.12.0, the first host release that ships it.

## [1.3.0] - 2026-11-21

### Added

- Per role contacts on a registration and on a transfer in. The administrative, technical and billing contacts the host sends are written in their own roles of the order, and a role without one gets the registrant. All four contacts must be complete, or the order is refused as `ContactInvalid`.
- The availability of an available premium name now says why it is not available: the reason `Premium`, with no price, because the search answer documents none.

### Changed

- An order with extended attributes (the registry values some top level domains need) is refused as `TldNotSupported` before anything is sent, on a registration, a transfer in and a change of contacts. Dynadot documents no place for them, and the plugin used to drop them without a word.
- A transfer in whose `Years` is not 1 is refused as `Other` before anything is sent. Dynadot allows one year only, and the plugin used to ignore the value.
- A change of contacts that gives the administrative, technical or billing role a contact different from the registrant is refused as `Other`, because the domain read documents only the registrant contact and the roles held cannot be compared. It used to apply the registrant to every role.
- The consent record (`Agreement`) is documented as not sent, and a test pins that it changes nothing in the body.
- The plugin reads members that `Hostpanel.Sdk` 3.11.0 added to the contexts, so `minHostVersion` is now 0.8.0.

### Not added

- Child nameservers, DNSSEC, the domain list, the account balance and the restore of a domain in redemption. The public documentation of the RESTful API gives no path, body or answer for them that could be read, and no call is invented. They are listed under "Not offered" in the README.

## [1.2.0] - 2026-11-21

### Changed

- The plugin is built on `Hostpanel.Sdk` 3.11.0, pinned to exactly that version. The settings in `plugin.json` now declare their `connectionRole`: `api_username` is the account name, `api_key` the API key and `test_mode` the test mode, so the host builds the connection from the saved settings by role and not by the name of the setting. A test pins the roles. `minHostVersion` is unchanged: the roles only add information, so the plugin keeps loading on every host it loaded on before.

## [1.1.0] - 2026-11-20

### Added

- The plugin reports its status to the Integrations page through the SDK's `IPluginStatus`. The status is the existing connection test (`GET /accounts/info`) over the saved settings: healthy when Dynadot accepts the key and the signature, unavailable with a fixed sentence when nothing usable is saved, when the key or secret is refused or when Dynadot cannot be reached. The sentence never holds the key, the secret or a word of Dynadot. The settings are read in one place, `DynadotSettings`.
- `rules/README.md`, the index of the house rules, which `CONTRIBUTING.md` already pointed to.
- Tests that a documented sentence changed by a character, a case or a blank is not read as a refusal and throws, at the client and for the first registration, which depends on the sentence that says the account does not hold the domain.

### Changed

- The plugin is built on `Hostpanel.Sdk` 3.10.0, pinned to exactly that version, which moves the pin from 3.7.0. The releases in between add optional members and types only, so no code of the plugin changed because of it.
- The README says that `"sdkVersion": "1.0"` in `plugin.json` is the plugin contract level, the one value the host accepts, and not the package version.
- The README documents what is lost when a contact name of several words is split at its first space on a read, and records that the public documentation gives no structured error field, no time stamp unit, no flag spelling, no body for the removal of records and no shape for the price list, so those points stay in the list of assumptions for the sandbox.

## [1.0.1] - 2026-11-12

### Fixed

- A flag (`available` of a search, `locked` of a domain) is read as a JSON boolean or as the exact word `Yes` or `No`, the spellings the documentation shows, from one table in `DynadotWords`. Another case, blanks, or `true` and `false` as text are an unexpected answer that throws, like every other vendor word.
- A renewal that meets `Order exists already.`, which the documentation lists for the renewal, is answered `AlreadyApplied` with an order that keeps polling, as a registration and a transfer are, instead of being refused with the reason `Other` while the earlier renewal may still run.
- The sentence `There is another command processing for` throws the retryable kind `Busy` only when a name follows it, as the documentation writes it. The words alone, or followed by blanks only, are an unexpected answer.

### Changed

- The plugin is built on `Hostpanel.Sdk` 3.7.0, pinned to exactly that version.
- The mask printed in place of a secret is the SDK's `SecretMask.Text`; the local `DynadotMask` is removed.
- The bounded send, the bounded read of the body, the deadline and the check of the final host are the SDK's `PluginHttp`. The hand written copies in `DynadotHttp` are removed, and a fault of `PluginHttp` is mapped to the plugin's own `DynadotApiException` in one place. The deadline now bounds the send and the read of the body each, not the two together, and a failure of that kind carries no HTTP status. A test runs `PluginHttpContract.AssertRedirectIsNotFollowedAsync`.
- The sentence tables were checked against the error lists of the documentation for every call the plugin makes. The sentence `Can not find the order item in the order.` is removed, because only a call the plugin never makes documents it.
- The README lists what only the sandbox can settle: the wording of the live answers, the signed `DELETE` of the removal of records (the documentation marks that call as not needing a signature) and the spelling of the glue type.

## [1.0.0] - 2026-11-12

### Added

- First release: the Dynadot registrar plugin for Hostpanel, built on `Hostpanel.Sdk` 3.6.0 and the Dynadot RESTful API version 2. It checks availability, registers a domain, renews, transfers in, cancels a transfer, prepares an outgoing transfer, reads the authorization code, sets nameservers, auto renewal, WHOIS privacy, the registrar lock and the contact, manages DNS records and tests the connection.
- The key travels only in the authorization header and the secret only signs the calls the documentation asks a signature for; neither is ever in an address, a log line or an exception.
- The live API and the sandbox are kept apart: an address and a test mode setting that do not agree are refused before anything is sent.
- A refusal is placed only from a documented status (401, 402) or a whole documented sentence, which is the only discriminator Dynadot gives. Every other 400, 403 or 409, an unknown 404 sentence, an answer from another address, a body that is too long, a missed deadline and a transport failure throw a typed failure that carries no body, address or cause. The sentence that says another command is still running throws the retryable kind `Busy`, and a registration whose renewal setting is refused throws the kind `Incomplete`.
- A registration, a transfer and a renewal read the account first, so a repeat after a lost or queued answer finds the earlier work. A registration or a transfer that meets the sentence `Order exists already.` is answered as the earlier order, and a transfer that finished without the domain showing yet is not ordered again. A renewal is idempotent through the expiry the host holds.
- Vendor words, the `Yes` and `No` of a flag included, are compared exactly, in the case and form the tables give. Removing a DNS record is signed like every change, and a change of the time to live alone is refused instead of reported as done.
- The package folder is staged by one script, `scripts/package.sh`, used by both the CI and the release workflow.
- The price list, e-mail forwarding rules, the WHOIS lookup and the DNS management switch are not offered, because the documentation does not give the calls. See the README for the reasons and for the points to verify in the sandbox.
- The icon, cover and screenshots use the official Dynadot logo, unchanged.
