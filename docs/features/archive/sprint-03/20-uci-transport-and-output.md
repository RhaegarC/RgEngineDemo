# Feature 20 — UCI transport and output

**Status:** Archived

**Sprint:** 3

**Depends on:** [Sprint 3 mission](../../00-mission-03-sprint.md)

## Summary

Implement the UCI host's line-oriented input loop and atomic protocol output so command parsing and search callbacks cannot corrupt stdout.

## Scope

- Read one complete command from stdin per line.
- Tokenize commands by whitespace.
- Preserve variable-length `position fen` and `position moves` sections.
- Preserve the remainder of `go` as command arguments.
- Serialize stdout writes behind one writer so protocol lines cannot interleave.
- Flush handshake and completed search output promptly.
- Route diagnostics and errors to stderr only.

## Out of scope

- Command semantics that belong in dedicated position, option, and search features.
- Search execution or UCI result formatting beyond complete protocol-line serialization.

## Acceptance criteria

- A line containing leading, trailing, or repeated whitespace is tokenized consistently.
- Variable-length position and go arguments are not parsed using fragile fixed token positions.
- Multiple output sources produce complete individual stdout lines.
- No banner, prompt, stack trace, or diagnostic is written to stdout.
- The solution builds and focused UCI transport tests pass.

## Tests (TDD)

- Unit-test tokenization and command argument boundaries.
- Unit-test or integration-test atomic serialized output.
- Integration-test redirected stdin/stdout/stderr so no protocol text leaks to diagnostics streams.
