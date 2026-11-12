# Changelog

All notable changes to this plugin are documented here. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the plugin follows
[Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [1.0.0] - 2026-11-12

### Added

- First release: the Dynadot registrar plugin for Hostpanel, built on `Hostpanel.Sdk` 3.6.0 and the Dynadot RESTful API version 2. It checks availability, registers a domain, renews, transfers in, cancels a transfer, prepares an outgoing transfer, reads the authorization code, sets nameservers, auto renewal, WHOIS privacy, the registrar lock and the contact, manages DNS records and tests the connection.
- The key travels only in the authorization header and the secret only signs the calls the documentation asks a signature for; neither is ever in an address, a log line or an exception.
- The live API and the sandbox are kept apart: an address and a test mode setting that do not agree are refused before anything is sent.
- A refusal is placed only from a documented status (401, 402) or a whole documented sentence, which is the only discriminator Dynadot gives. Every other 400, 403 or 409, an unknown 404 sentence, an answer from another address, a body that is too long, a missed deadline and a transport failure throw a typed failure that carries no body, address or cause. The sentence that says another command is still running throws the retryable kind `Busy`, and a registration whose renewal setting is refused throws the kind `Incomplete`.
- A registration, a transfer and a renewal read the account first, so a repeat after a lost or queued answer finds the earlier work. A registration or a transfer that meets the sentence `Order exists already.` is answered as the earlier order, and a transfer that finished without the domain showing yet is not ordered again. A renewal is idempotent through the expiry the host holds.
- Vendor words are compared exactly, in the case and form the tables give. Removing a DNS record is signed like every change, and a change of the time to live alone is refused instead of reported as done.
- The package folder is staged by one script, `scripts/package.sh`, used by both the CI and the release workflow.
- The price list, e-mail forwarding rules, the WHOIS lookup and the DNS management switch are not offered, because the documentation does not give the calls. See the README for the reasons and for the points to verify in the sandbox.
- The icon, cover and screenshots use the official Dynadot logo, unchanged.
