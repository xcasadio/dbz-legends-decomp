# Architecture Decision Records

This folder records the architecture decisions of this repository: architecture, data formats, public APIs, backends, and the rules that govern the AI agents working on it.

## Rules

- One file per decision, named `NNNN-short-title.md` with an increasing four-digit number. Decisions taken together on the same theme may share one file.
- Written in English, from the template [template.md](template.md): Status, Date, Source, Context, Decision, Consequences.
- Every decision taken during a plan or a discussion is recorded here, at the time it is taken (skill `adr`).
- Backfilled decisions keep a `Source` pointing at the original document. Existing audits are read-only: the decision is copied here, the audit is not edited.
- A decision is never rewritten: a change is a new record that supersedes the old one, whose status becomes `Superseded by ADR-XXXX`.

## Index

| ADR | Title | Status | Date |
|---|---|---|---|
| ADR-0001 | Split a MonoGame-free PsxFormats library out of PsxTools | Accepted | 2026-12-22 |
| ADR-0002 | Rebuild the menus as data-driven UI screens, not worlds with cutscenes | Accepted | 2026-12-22 |
| ADR-0003 | Declare player settings as project data, apart from game saves | Accepted | 2026-12-23 |
| [ADR-0004](0004-one-game-unit-is-one-world-unit.md) | One game unit is one CasaEngine world unit in battles | Accepted | 2026-12-23 |
| [ADR-0005](0005-fighters-are-directional-sprites.md) | Fighters are screen-parallel directional sprites with a shadow flat on the ground | Accepted | 2026-12-23 |
| [ADR-0007](0007-game-rules-live-in-a-game-dll.md) | The rules of the fight live in a game DLL, their values in project data | Accepted | 2026-12-23 |
| [ADR-0008](0008-arena-backdrop-follows-the-camera.md) | The mountains are a flat panel that follows the camera | Accepted | 2026-12-23 |
| [ADR-0010](0010-battle-music-is-rendered-to-audio-files.md) | Battle music is rendered to audio files at conversion time | Accepted | 2026-12-23 |
| [ADR-0011](0011-fighter-ai-is-a-state-machine-driven-by-data.md) | Fighter AI is a state machine driven by data profiles | Accepted | 2026-12-23 |
| [ADR-0012](0012-battle-rules-run-in-a-gameplay-mode.md) | Battle rules run in a gameplay mode and exchange events with the other systems | Accepted | 2026-12-23 |
| [ADR-0013](0013-battle-parts-share-contracts.md) | The parts of a battle share contracts, and one resolver decides every blow | Accepted | 2026-12-23 |
| [ADR-0014](0014-three-families-of-battle-effects.md) | Battle effects belong to three families, each with the engine asset made for it | Accepted | 2026-12-23 |
| [ADR-0015](0015-super-attack-scenes-are-baked-to-timelines.md) | Super attack scenes are baked to timelines at conversion time | Accepted | 2026-12-23 |
| [ADR-0016](0016-one-game-session-crosses-the-worlds.md) | One game session crosses the worlds and carries the battle configuration | Accepted | 2026-12-23 |
