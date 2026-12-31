# Feature 25 — Search contracts

**Status:** Archived

**Sprint:** 3

**Depends on:** [Feature 20 — UCI transport and output](20-uci-transport-and-output.md), [Sprint 2 complete chess rules](archive/sprint-02/00-mission-02-sprint.md)

## Summary

Define the immutable Core search input and result contracts while keeping search independent of UCI and console I/O.

## Scope

- Define immutable `SearchLimits` for depth, movetime, and infinite mode.
- Define `SearchResult` for best move, score, completed depth, principal variation, and counters needed by Sprint 3.
- Keep legal fallback and last-completed-iteration semantics explicit.
- Keep monotonic cancellation/time access injectable at the boundary needed for deterministic tests.
- Keep Core free of protocol formatting and stdout/stderr writes.

## Out of scope

- Node, clock, and searchmoves limits reserved for later sprints.
- Transposition tables, quiescence, and advanced move ordering.

## Acceptance criteria

- Search limit values are immutable and cannot be mutated after construction.
- Search results contain no UCI-formatted text.
- Terminal positions have an explicit no-move result.
- Core search can be exercised without launching the UCI executable.
- The solution builds and contract tests pass.

## Tests (TDD)

- Unit-test limit construction and validation.
- Unit-test deterministic result shape and terminal no-move behavior.
