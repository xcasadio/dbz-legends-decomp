# ADR-0012: Battle rules run in a gameplay mode and exchange events with the other systems

- **Status**: Accepted
- **Date**: 2026-12-23
- **Source**: this chantier: `openspec/changes/add-battle-teams-and-hud/design.md`, decisions 1, 2, 5 and 7; plan approved with its decisions through the coordinator on 2026-12-23, under the mandate of the author for the VS mode

## Context

- In `VS.EXE` one task runs the teams, POWER BALANCE, the K.-O. and the display together, once per step of 1/19.942 second (`RunBattleRound` @ 0x80055F94, `RunBattleManagerFrame` @ 0x8005A5B0).
- The fighters, the AI, the super attacks and the menus are written by other branches, on the contracts of [ADR-0013](0013-battle-parts-share-contracts.md).
- CasaEngine has a type for the rules of a world: `GameplayMode`, run by `GameplayModeRunner`, which stops calling it during a pause.
- An update can last longer than the time between two events. A result read once per update would depend on the rate.

## Decision

- **One place decides**: the `GameplayMode` of the battle world. It links the rules to the world, the pads, the camera and the sound.
- **The rules are plain classes** of the gameplay assembly, without a world: `BattleRoster` (who fights whom), `PowerBalance` (the gauge) and `BattleFlow` (phases, K.-O., super attacks, winner).
- **Exact moments**: `BattleFlow` handles the events in the order of their time and ends a phase at its own moment inside an update. What happens at the end of a phase still belongs to it.
- **Two clocks**: the time of the battle goes on during a K.-O. and a super attack; the clock of the fighters, which dates the events, stops. `BattleFlow` receives both.
- **Double K.-O.**: fighters that fall within 0.05 second leave together. They still act during this time, then everyone is suspended.
- **Super attacks**: the rules ask with `SuperAttackRequested` and wait for `SuperAttackFinished`. A K.-O. always ends before a super attack starts, and one that a super attack causes starts after it.
- **Pause** is not a phase: the engine stops calling the mode.
- **The display reads and never decides**: view models follow the state of the rules, and notify only the values that change. The screen owns its animations.
- **The end** is a `BattleResult`, kept by `GameSession` between two worlds.

## Alternatives considered

- Rules in a script on an entity: the engine already has a type for the rules of a world.
- Comparing the K.-O. of one update: two blows 20 ms apart would be together at 30 updates per second and not at 144.
- A step of 1/19.942 second inside the rules: it would copy the console, and every other system would have to follow it.

## Consequences

- The rules and the display are tested without a world, a pad or the other parts, at 30, 60 and 144 updates per second.
- A battle replayed with the same events at the same moments has the same winner and the same gauge at every rate.
- A suspension is applied by the fighters at their next update: a blow of that last update can still land. It counts for the K.-O., not for the gauge.
- Whoever publishes an event must give its time on the clock of the fighters.
