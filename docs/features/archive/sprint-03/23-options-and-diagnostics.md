# Feature 23 — Options and diagnostics

**Status:** Archived

**Sprint:** 3

**Depends on:** [Feature 21 — UCI handshake and identity](21-uci-handshake-and-identity.md)

## Summary

Validate `setoption` syntax and report unknown or unsupported options without corrupting engine state or protocol output.

## Scope

- Recognize `setoption name <name> [value <value>]` syntax.
- Reuse the exact option names and values declared during handshake.
- Reject unknown names and unsupported values explicitly.
- Write diagnostics to stderr.
- Leave engine state unchanged after an invalid option command.

## Out of scope

- Implementing table resize or clearing unless Sprint 4 includes a supported Hash option.
- General unknown-command handling beyond explicit setoption syntax diagnostics.

## Acceptance criteria

- Valid syntax for a declared option is accepted.
- Unknown or unsupported options do not change state.
- Missing names or malformed value syntax are diagnosed.
- No setoption diagnostic or text appears on stdout.
- The solution builds and option parsing tests pass.

## Tests (TDD)

- Unit-test recognized, unknown, malformed, and unsupported option forms.
- Integration-test that stderr contains the diagnostic and stdout remains protocol-only.
