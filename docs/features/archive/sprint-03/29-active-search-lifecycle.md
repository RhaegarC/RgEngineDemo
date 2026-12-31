# Feature 29 — Active search lifecycle

**Status:** Archived

**Sprint:** 3

**Depends on:** [Feature 24 — Process lifecycle test harness](24-process-lifecycle-test-harness.md), [Feature 28 — Initial search limits](28-initial-search-limits.md)

## Summary

Integrate exactly one active search with the UCI command loop, responsive readiness/cancellation, replacement-command isolation, and one terminal bestmove.

## Scope

- Permit at most one active search.
- Keep `isready` responsive while search runs.
- Handle `stop` by cancelling and joining active search, then emit one best-so-far move.
- Make `stop` idempotent.
- Cancel and join replacement `position`, `ucinewgame`, and `go` commands as abandoned work before applying the replacement.
- Suppress stale bestmoves for abandoned work.
- Handle terminal roots with `bestmove 0000`.
- Emit one terminating bestmove only after a started search reaches its terminal path.

## Out of scope

- Advanced lifecycle commands such as ponder or Hash resize.
- Search threads or concurrent search instances.
- Time-control limits reserved for later sprints.

## Acceptance criteria

- Replacement commands never emit stale or duplicate bestmoves.
- `stop` emits at most one bestmove and exactly one for an active search.
- Terminal and single-legal-move roots follow the UCI contract.
- `quit` abandons work without emitting stale output.
- Repeated search/stop/quit cycles terminate without leaked tasks or cross-search output.
- The solution builds and end-to-end lifecycle tests pass.

## Tests (TDD)

- Integration-test stop, replacement position/go, ucinewgame, and quit.
- Integration-test terminal and single-legal-move roots.
- Repeat lifecycle cycles and assert exactly one terminal bestmove per completed search.
