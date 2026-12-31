# Mission: Sprint 3 — UCI baseline and usable search

**Status:** Archived

**Sprint:** 3

**Design references:** [Architecture](../road-map/architecture.md), [UCI protocol](../road-map/uci-protocol.md), [Search and evaluation](../road-map/search-and-evaluation.md), [Testing and roadmap](../road-map/testing-and-roadmap.md)

## Mission

Deliver the first usable single-threaded chess engine. At the end of this sprint, the UCI host accepts positions and commands reliably, runs deterministic legal search, and supports depth, movetime, and infinite searches with responsive cancellation.

## Subtasks

- [x] [Feature 20 — UCI transport and output](archive/sprint-03/20-uci-transport-and-output.md): line-oriented input, whitespace tokenization, variable-length arguments, and atomic stdout writes.
- [x] [Feature 21 — UCI handshake and identity](archive/sprint-03/21-uci-handshake-and-identity.md): `uci`, `isready`, and supported-option declarations without non-protocol stdout.
- [x] [Feature 22 — Position command lifecycle](archive/sprint-03/22-position-command-lifecycle.md): `ucinewgame`, `position startpos`, and transactional six-field FEN setup with legal move replay.
- [x] [Feature 23 — Options and diagnostics](archive/sprint-03/23-options-and-diagnostics.md): `setoption` syntax validation and stderr diagnostics for unsupported options.
- [x] [Feature 24 — Process lifecycle test harness](archive/sprint-03/24-process-lifecycle-test-harness.md): clean `quit` handling and child-process tests with redirected standard streams.
- [x] [Feature 25 — Search contracts](archive/sprint-03/25-search-contracts.md): immutable `SearchLimits` and `SearchResult`; keep Core independent of UCI formatting and console I/O.
- [x] [Feature 26 — Material evaluation and root fallback](archive/sprint-03/26-material-evaluation-and-root-fallback.md): side-to-move-relative material evaluation and deterministic one-ply root search.
- [x] [Feature 27 — Iterative-deepening alpha-beta](archive/sprint-03/27-iterative-deepening-alpha-beta.md): negamax alpha-beta with bounded reusable per-ply storage and maximum-ply exhaustion.
- [x] [Feature 28 — Initial search limits](archive/sprint-03/28-initial-search-limits.md): `go depth`, `go movetime`, and `go infinite` with monotonic time and last-completed-iteration fallback.
- [x] [Feature 29 — Active search lifecycle](archive/sprint-03/29-active-search-lifecycle.md): responsive readiness and cancellation, replacement-command isolation, and exactly one terminal `bestmove`.

## Out of scope

- Node/clock limits, `searchmoves`, ponder, transposition tables, quiescence, and advanced move ordering.
- Multi-threading, GUI, Chess960, and claims about playing strength.

## Acceptance criteria

- Malformed FEN or illegal moves are diagnosed on stderr and never silently replaced by the initial position or partially applied.
- Stdout contains only complete UCI protocol lines.
- Search results are deterministic for fixed position, limits, and table state; every returned root move is legal.
- `stop` is idempotent and emits one best-so-far move; replacement commands and `quit` suppress stale best moves.
- Root terminal positions emit `bestmove 0000`; a single legal root move is still searched through its continuation.
- Tests cover terminal precedence, fallback, cancellation, depth/time limits, readiness during search, and repeated search/stop/quit cycles.
- The solution builds and the full test suite passes.
