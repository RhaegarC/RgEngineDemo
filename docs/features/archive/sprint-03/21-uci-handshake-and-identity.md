# Feature 21 — UCI handshake and identity

**Status:** Archived

**Sprint:** 3

**Depends on:** [Feature 20 — UCI transport and output](20-uci-transport-and-output.md)

## Summary

Implement the required UCI handshake, engine identity, readiness response, and only the option declarations that Sprint 3 actually honors.

## Scope

- Handle `uci` and emit `id name RgChess`, engine author identity, supported option declarations, then `uciok`.
- Handle `isready` and emit `readyok` promptly.
- Keep `isready` independent from any active search.
- Add no unsupported option declarations or non-protocol stdout.

## Out of scope

- Hash, thread, or other options unless their implementation is completed in a later sprint.
- Starting or changing search state from handshake commands.

## Acceptance criteria

- `uci` emits the expected identity and option declarations in a valid order.
- `uciok` is emitted exactly once for a handshake command.
- `isready` returns `readyok` without stopping or restarting search.
- No handshake diagnostic or banner appears on stdout.
- The solution builds and UCI handshake tests pass.

## Tests (TDD)

- Integration-test exact handshake output.
- Integration-test readiness while a finite or infinite search is active.
