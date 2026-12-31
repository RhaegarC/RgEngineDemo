# Feature 22 — Position command lifecycle

**Status:** Archived

**Sprint:** 3

**Depends on:** [Feature 20 — UCI transport and output](20-uci-transport-and-output.md), [Sprint 2 complete chess rules](../../archive/sprint-02/00-mission-02-sprint.md)

## Summary

Implement `ucinewgame` and `position` setup, including strict FEN parsing and transactional replay of standard UCI moves.

## Scope

- Handle `position startpos [moves ...]`.
- Handle `position fen <six fields> [moves ...]`.
- Parse UCI move notation and replay every move through Core's legal move validation.
- Replace the active position only after the complete FEN and move sequence succeeds.
- Handle `ucinewgame` by cancelling active work and resetting position/game state according to the lifecycle contract.
- Report malformed FEN or illegal moves on stderr.

## Out of scope

- Chess960 notation and options.
- Search behavior for the resulting position, except cancellation of abandoned work.
- Position-history policy beyond the state needed for search and replacement commands.

## Acceptance criteria

- Valid startpos, FEN, and move sequences produce the expected position.
- Malformed FEN or an illegal move never partially replaces the current position.
- Invalid input produces an explicit stderr diagnostic and leaves protocol stdout unchanged.
- `ucinewgame` suppresses stale search output and prepares a clean subsequent position.
- The solution builds and position lifecycle tests pass.

## Tests (TDD)

- Integration-test startpos and six-field FEN with move lists.
- Integration-test malformed FEN and illegal move sequences.
- Assert the prior position remains unchanged after a failed setup.
