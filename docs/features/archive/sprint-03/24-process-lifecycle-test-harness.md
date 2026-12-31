# Feature 24 — Process lifecycle test harness

**Status:** Archived

**Sprint:** 3

**Depends on:** [Feature 20 — UCI transport and output](20-uci-transport-and-output.md)

## Summary

Provide clean process shutdown and a reusable child-process integration-test harness for stdout, stdin, and stderr behavior.

## Scope

- Implement `quit` as cancel-and-join active work with no stale `bestmove`.
- Exit cleanly without leaked task, blocked input, or indefinite wait.
- Add a child-process test harness with redirected standard streams.
- Add repeated process-cycle helpers for handshake, search, stop, and quit tests.

## Out of scope

- A GUI or interactive terminal process.
- Persisting process state outside the UCI session.

## Acceptance criteria

- `quit` cancels and joins active work and exits without a terminating bestmove.
- The process exits after finite and infinite searches.
- Integration tests can run repeatedly without leaked processes or cross-test output.
- The solution builds and process lifecycle tests pass.

## Tests (TDD)

- Integration-test quit during idle and active search.
- Integration-test repeated handshake/search/stop/quit cycles.
- Integration-test redirected stdout and stderr stream separation.
