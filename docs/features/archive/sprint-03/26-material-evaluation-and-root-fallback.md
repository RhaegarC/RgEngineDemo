# Feature 26 — Material evaluation and root fallback

**Status:** Archived

**Sprint:** 3

**Depends on:** [Feature 25 — Search contracts](25-search-contracts.md)

## Summary

Add a transparent side-to-move-relative material evaluation and establish a legal root fallback before iterative search.

## Scope

- Define documented material values.
- Evaluate score from the side-to-move perspective.
- Search the root one ply deterministically.
- Establish a legal fallback before deeper search begins.
- Keep a single legal root move valid and continue searching under normal limits.
- Emit no move for a terminal root position.

## Out of scope

- Piece-square tables, mobility, pawn structure, or other evaluation tuning.
- Alpha-beta pruning and iterative deepening.
- Time and cancellation guarantees beyond basic injected cancellation support.

## Acceptance criteria

- Material evaluation changes with captures and side-to-move perspective as specified.
- The fallback is always legal or explicitly no-move for a terminal position.
- A one-ply search returns a deterministic legal best move.
- The root move set contains no illegal move.
- The solution builds and focused search tests pass.

## Tests (TDD)

- Test captures, equal material, terminal positions, and side-to-move score perspective.
- Test fallback selection and deterministic one-ply choice.
