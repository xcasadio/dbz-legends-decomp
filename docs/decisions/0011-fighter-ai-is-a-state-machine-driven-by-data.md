# ADR-0011: Fighter AI is a state machine driven by data profiles

- **Status**: Accepted
- **Date**: 2026-12-23
- **Source**: this chantier: `openspec/changes/add-fighter-ai/design.md`, decisions 1 to 8 and 10 to 12, approved by the coordinator on 2026-12-23 under the mandate of the author

## Context

- In `VS.EXE`, `SelectAiFighterCommand` @ 0x80023890 gives the orders of every fighter no player drives. It draws random numbers against nine tables of percentages, ki thresholds and delays, with six variants each (0x80080204 to 0x800802C4).
- A profile picks one variant of each table. There are 114 (0x800807A4), read at `difficulty * 37 + character - 1` (0x80059504), but laid out by 38: in Super and Potara the game gives a fighter the profile of a neighbour.
- The game draws at each of its 19.942 steps per second. Its result would change with the frame rate.
- The behaviour tree of the engine cannot run: it throws at the first node, does not get the elapsed time and never updates its nodes.

## Decision

- `FighterAi` is a `FiniteStateMachine` of the engine. Its choices are functions without state in `FighterAiRules`: habits, situation and random numbers in, choice out.
- The tables are typed data written by the converter: profiles, variants and common settings, in seconds.
- The AI gets time, not frames. Delays are timers; a fighter that moves reconsiders every 0.05 s, whatever the length of the updates.
- The AI drives a fighter through `IFighterOrderSource`, as a pad does. It says what it wants; the fight can refuse.
- It gets its difficulty, its data and its random numbers when it is made. The same seed gives the same fight.
- Two defects of the game are not kept, and each is one value to change:
  - profiles are read by 38: `FighterAiConstants.ProfilesPerDifficulty`, then a new conversion;
  - the active opponent can counter and follow up a chase: `ActiveFighterCounters` in `fighter-ai-settings.typeddata`.

## Alternatives considered

- The behaviour tree of the engine: unusable today, and writing another one in the game DLL would go around the engine.
- Translating the function of the game with its flags and step counters: it would tie the AI to the frame rate of the console.
- Copying the values in the 114 profiles: tuning one habit would mean editing dozens of rows.

## Consequences

- Habits are tuned without compiling the game.
- Fidelity is checked on shares and delays, not on the sequence of random numbers: against the algorithm of the game in the tests, and against fights recorded in the emulator (`tasks.md`, 2.5).
- In Super and Potara the fighters do not have the same habits as in the game. The author judges it at the trial.
- `BattleDifficulty` and the player who drives each side come from the battle configuration, not from the AI.
