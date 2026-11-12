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
- A refusal is placed only from the documented statuses and from whole documented sentences. Every other answer, an answer from another address, a body that is too long, a missed deadline and a transport failure throw a typed failure that carries no body, address or cause.
- A registration, a transfer and a renewal read the account first, so a repeat after a lost or queued answer finds the earlier work. A renewal is idempotent through the expiry the host holds.
- The price list, e-mail forwarding rules, the WHOIS lookup and the DNS management switch are not offered, because the documentation does not give the calls. See the README for the reasons and for the points to verify in the sandbox.
- The icon, cover and screenshots use the official Dynadot logo, unchanged.
