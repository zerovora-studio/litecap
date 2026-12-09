# Security policy

## Supported versions

Only the [latest release](https://github.com/zerovora-studio/litecap/releases/latest) receives fixes.

## Reporting a vulnerability

Please **do not** open a public issue for security problems.
Use GitHub's private reporting instead: **Security → Report a vulnerability** on this repository
([direct link](https://github.com/zerovora-studio/litecap/security/advisories/new)).

Include what you found, how to reproduce it, and which version and OS you used.
You should get a reply within a week. This is a one-person project, so please allow reasonable time for a fix
before disclosing publicly.

## Scope notes

- LiteCap is not code-signed or notarized; Windows SmartScreen and macOS Gatekeeper warnings are expected.
  Only download it from this repository's Releases page.
- LiteCap goes online only to check this repository's latest release for updates (every few hours; can be turned off
  in Settings → About), to download an update when you choose **Update Now** (checked against its SHA-256 before it
  replaces the app), and, on Windows, for the optional, user-approved download of the translation pack.
