# Feature 27 — Iterative-deepening alpha-beta

**Status:** Archived

**Sprint:** 3

**Depends on:** [Feature 26 — Material evaluation and root fallback](26-material-evaluation-and-root-fallback.md)

## Summary

Implement deterministic iterative-deepening negamax alpha-beta search with bounded per-ply storage and a surfaced maximum-ply condition.

## Scope

- Implement negamax with alpha-beta pruning.
- Perform iterative deepening to the requested depth.
- Maintain bounded reusable move and undo storage by ply.
- Define and enforce a documented maximum ply.
- Surface maximum-ply exhaustion instead of silently truncating the root or search.
- Preserve terminal precedence and legal move generation as the source of truth.
- Keep path state reversible with MakeMove/UnmakeMove.

## Out of scope

- Quiescence, transposition tables, move-ordering tables, PVS, and aspiration windows.
- Node, clock, or searchmoves limits.

## Acceptance criteria

- Fixed positions and table state produce deterministic results.
- Every negamax child uses consistent score perspective.
- Search storage is bounded and exhaustion is visible.
- Maximum-ply fallback does not treat terminal or checked positions incorrectly.
- The solution builds and search tests pass.

## Tests (TDD)

- Test mate/stalemate terminal precedence and stable score perspective.
- Test depth progression and alpha-beta versus a no-pruning reference.
- Test bounded storage and maximum-ply exhaustion.
