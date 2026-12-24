# ADR-0014: Battle effects belong to three families, each with the engine asset made for it

- **Status**: Accepted
- **Date**: 2026-12-23
- **Source**: this chantier: `openspec/changes/add-fighter-ki-attacks/design.md`, decisions 5 and 6, approved by the coordinator on 2026-12-23, under the mandate of the author

## Context

- `VS.EXE` draws every battle effect with one mechanism: a small program per effect (the streams at 0x800217F0) that chooses pictures of `EFF_AUTO.B`. The aura is apart: three models and a function that changes their scale and colour at each step (`UpdateFighterAura` @ 0x800340A8).
- Some effects play once: sparks, smoke, dust. Others last as long as a button is held: the charge flame, the glow of the hand. The aura appears, turns, swells and fades with the state of the fighter.
- In CasaEngine a `.vfx` has a fixed duration and does not loop. An animated sprite loops. A static model can take an additive material, a brightness and a scale at run time.
- The game must not interpret the programs of the console (rule of the author, 2026-12-22).

## Decision

| Family | Effects | Assets | Who drives it |
|---|---|---|---|
| Short | blows, blast impact, smokes, dust, charge sparks, speed lines | a `.vfx` with one `.particle`: one particle that plays one sheet | `CutsceneDirector.PlayEffect` |
| Held | charge flame, glow of the hand, ki blast | `.anim2d` | the sprite components of the engine |
| Aura | the two forms and the trail | three `.staticModel`, ten additive materials | a script that computes the curves from the time |

- The converter replays each stream once, to know the pictures and their order. It checks the whole stream and refuses an unexpected one. The game only receives finished sheets, with durations in seconds.
- An effect with a side (heavy blow, dust seen from the side) is two assets, left and right.
- The movement of the aura is data (`KiAttackSettings.Aura`): ramps and pulses in seconds.

## Alternatives considered

- Everything as `.vfx`: the engine would need looping effects, and a held effect is already what an animated sprite does.
- Everything as animated sprites: each spark would need an entity made and removed by the game, which `PlayEffect` already does.
- The aura as a `.vfx` with mesh tracks: its form changes with the movement of the fighter, and an attack can start a new pulse at any time, with a random strength.
- Playing the streams of the console in the game: refused by the rule of the author.

## Consequences

- The super attacks can play the same short effects by name.
- A new timing is a change of data, not of code.
- The glow of the hand is additive and the flame is translucent: the game sets the blend mode of their sprites (CasaEngine ADR-0416).
- The particles take the nearest texel, like the sprites (CasaEngine change `add-particle-texture-filter`).
- A particle that is drawn nearer to the camera also looks larger: the short effects are slightly larger than in the game.
