# Changelog

All notable changes to this plugin are documented here. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the plugin follows
[Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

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
