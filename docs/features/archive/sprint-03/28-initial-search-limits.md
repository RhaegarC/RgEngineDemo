# Feature 28 — Initial search limits

**Status:** Archived

**Sprint:** 3

**Depends on:** [Feature 27 — Iterative-deepening alpha-beta](27-iterative-deepening-alpha-beta.md)

## Summary

Support the initial UCI `go` limit forms: depth, movetime, and infinite, with bounded cancellation checks and fallback semantics.

## Scope

- Parse and validate `go depth N`, `go movetime N`, and `go infinite`.
- Reject malformed or conflicting limit syntax on stderr.
- Use monotonic elapsed time and cancellation tokens.
- Check cancellation and deadlines at bounded intervals.
- Return the last fully completed iteration for finite limits.
- Return the legal root fallback if no iteration completed.
- Keep an infinite search active until cancellation.

## Out of scope

- Node limits, clock limits, searchmoves, ponder, and replacement search policy beyond cancellation/rejection at the host lifecycle boundary.
- Exact wall-clock cutoff guarantees.

## Acceptance criteria

- Depth and movetime searches terminate with the requested limit behavior.
- Infinite search does not complete without cancellation.
- Cancellation returns the most recent completed iteration or legal fallback.
- Invalid or conflicting limit tokens never start an unbounded search.
- The solution builds and limit tests pass.

## Tests (TDD)

- Test depth, movetime, and infinite limits with deterministic injected time.
- Test cancellation before and after one completed iteration.
- Test malformed and conflicting go tokens.
