# ADR-0005: Fighters are screen-parallel directional sprites with a shadow flat on the ground

- **Status**: Accepted
- **Date**: 2026-12-23
- **Source**: this chantier: `openspec/changes/add-fighter-sprite-conversion/design.md`, decisions 3 to 7 and 11, and the answers to the four questions of `proposal.md`, approved by the author on 2026-12-23

## Context

- `VS.EXE` draws a fighter as one picture, parallel to the screen (`DrawFighterSprite` @ 0x800477EC, `DrawSpriteGroup` @ 0x80052DB4), at 4681 / 4096 = 1.1428 unit per pixel (0x800478CC).
- Each pose has 5 drawn views, from the back to the front. The game picks one per sector of 45 degrees and mirrors three of them (table 0x80082E24).
- The shadow is a disc 48 units wide at height 0. The game keeps its tilt fixed on the screen (`DrawFighterShadow` @ 0x80047A24): measured in the emulator, it has the same shape for a camera at 22.5 and at 8.8 degrees.
- The lowest pixels of a picture are below the ground point. The console has no depth test; in a 3D world the ground would hide them.

## Decision

- A fighter is an animated sprite with a directional animation set: 8 directions, 5 drawn and 3 mirrored, the front view first. The engine chooses the direction from the camera; there is no game code for it.
- The sprite is parallel to the screen (`FaceCamera`), at 1.1428 unit per pixel, and its origin is the ground point under the fighter.
- Animations are dated in seconds, from the measured rate of 59.826 / 3 steps per second.
- The feet stay visible with a depth offset on the sprite, in world units: the generic engine change `add-sprite-depth-offset` of CasaEngineMonogame.
- The shadow is a horizontal sprite on the ground, 48 units wide, black at 50 %.
- Assets are named with the file codes and numbers of the disc, because the names of the fighters are not proven.

## Alternatives considered

- An upright sprite (`FaceCameraUpright`): 8 % shorter than in the game seen from 22.5 degrees.
- The existing material depth bias on the ground: the value needed changes with the distance and the window size, and it would move the ground for every other object.
- Raising the picture: the fighter would float above its shadow.
- A shadow flattened as in the game: wrong as soon as the camera moves.

## Consequences

- The next battle pieces (moves, attacks, afterimages) keep this size, orientation and origin.
- Seen from 22.5 degrees, the shadow is about 2.5 times taller on screen than in the game.
- The depth offset is computed for the camera of each world, from the lowest angle at which it sees the ground under a fighter; a camera that moves must review it.
- The direction depends on the position of the camera, not on its heading as in the game: the two agree at the centre of the picture.
