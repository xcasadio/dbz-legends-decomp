# ADR-0015: Super attack scenes are baked to timelines at conversion time

- **Status**: Accepted
- **Date**: 2026-12-23
- **Source**: this chantier: `openspec/changes/add-battle-super-scenes/design.md`, decision 1, approved on 2026-12-23 by the coordinator of the VS mode, under the mandate the author gave the same day

## Context

- A super attack of DRAGON BALL Z LEGENDS is a file `CH_nn.BIN`: meshes, pictures, and up to 16 programs that run together. `ExecuteAnimStreamBatch` (0x80036768 in `VS.EXE`) runs them, a step at a time, with the 51 commands of the table 0x800822F4. The 50 scenes use 46 of them.
- A scene lasts 3 pictures of 60 Hz per step (measured in the emulator on `CH_01`: 276 steps in 827 pictures).
- A scene always starts from the same places, far from the arena, and reads neither the gamepad nor the health of the fighters. What it does depends on its own program, on its geometry, on random draws in 13 scenes, and on the console finishing a load or a voice line.
- The rule of the author for this project: features are made as in a modern engine; the way the PSX works is not recreated, and the gameplay DLL does not work around the engine.

## Decision

- The converter plays each program itself, off line, and records what every object shows at each step: place, rotation, scale, visibility, colours, texture, camera, pictures of the fighters, sounds and effects.
- The records become ordinary CasaEngine assets whose keys are in seconds: a cutscene, a camera track, an effect, models and textures. The generated project holds no scene program and no interpreter.
- A value that changes little by little becomes straight lines between keys; a value that a program places at once becomes a jump. A key is dropped when the error stays under 0.5 unit, 0.25 degree or 1/255 of a colour.
- Random draws are made once, at conversion time, from a fixed seed. Waits for the disc or for a voice to load last no time; waits for the end of a voice last as long as the converted voice.
- A command the evaluator does not know stops the conversion with the name of the file and the position.

## Alternatives considered

- Port the interpreter to the gameplay DLL: it would recreate the PSX in the game and bypass the cutscenes of the engine.
- Remake the 50 scenes by hand: no value could be traced to the game, and no automatic check could compare them with it.

## Consequences

- The scenes open in the editor and can be changed there, like any other cutscene. This is how Timeline in Unity, Sequencer in Unreal and AnimationPlayer in Godot are used.
- The evaluator can be checked without the engine, by comparing its state with records of the original game.
- The 13 scenes with random draws are the same every time they are played; in the original they vary a little.
- What the engine cannot show from tracks is described as a generic engine change; the scenes that need it wait for it.
- The assets grow with the length and the detail of a scene. The keys of the 50 scenes are counted before their assets are written.
