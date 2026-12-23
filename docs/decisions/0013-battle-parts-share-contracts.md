# ADR-0013: The parts of a battle share contracts, and one resolver decides every blow

- **Status**: Accepted
- **Date**: 2026-12-23
- **Source**: this chantier: `openspec/changes/add-fighter-melee-combat/design.md`, decisions 5 to 7, and the common contract of the VS mode given by the coordinator on 2026-12-23, under the mandate of the author

## Context

- The VS mode is written by several branches at once: melee, ki blasts, AI, super attacks, teams and HUD. All live in the same game DLL.
- In `VS.EXE` a pad and the AI end in the same order numbers (`SelectFighterCommand` @ 0x80049F54).
- No blow lowers the health. The only stores are its start (0x80059650), its limits (0x8005A64C, 0x8005A660), the K.-O. (0x8005A7C4) and the end of a super attack scene (0x80036BB4 to 0x80036C28). It stayed at 1600 in every measured fight.

## Decision

- The shared types are in `DbzLegendsGame/Battle/Contracts/`, one file per type. Nobody defines them again elsewhere.
- **Fighter**: named by its seat, 0 to 5; 0 to 2 are team 1.
- **Orders**: a fighter reads `FighterOrders` from an `IFighterOrderSource`. They are intentions, not buttons. The pad, the AI and `IdleOrderSource` are sources, and the source can change during a fight. The fight can refuse an order and does not keep it.
- **State**: `FighterView` and `FighterSnapshot` are read-only.
- **Events**: they are `IBattleEvent`, published on `World.GameplayEvents`, each with its time in seconds of battle. Listeners handle them in the order of the time.
- **Blows**: `IHitResolver` alone decides what a blow does, ki blasts included. A blast first asks for a `KiBlastResponse`: hit, deflect or pass through.
- **Ki blasts**: the melee rules own the action, `IKiBlastVolley` owns the charge and the shots.
- **Health**: `FighterHealth.Drain` is the only way to lower it, called at the end of a super attack.
- **Team rules**: `IBattleFighters` is what they and the super attacks can ask: suspend, change the target, assist, refill the ki, place a fighter, reset the combos.
- **Animation events** have only a name in the engine, so a shout carries its number in it: `Voice3`.

Written by other parts, with the same rules: `KiBlastHit` (ki blasts), `SuperAttackRequested`, `SuperAttackFinished` and `GameSession` (teams).

## Alternatives considered

- Each part with its own types and a conversion between them: the plans had already chosen different names for the same facts.
- Events carrying references to the fighters: a listener could change them, and a replay or a test would need a whole world.

## Consequences

- The parts compile and are tested without each other, against small fakes.
- Changing a contract touches several branches: it is announced before it is done.
- Events are allocated objects. They follow blows, not updates, so there are few of them.
