# ADR-0007: The rules of the fight live in a game DLL, their values in project data

- **Status**: Accepted
- **Date**: 2026-12-23
- **Source**: this chantier: `openspec/changes/add-battle-flight/design.md`, decisions 1 to 5, approved by the author on 2026-12-23

## Context

- The converted project had images, screens and worlds, but no code of its own. A fighter that flies needs rules: orders, states, ki, dashes.
- CasaEngine loads one gameplay plugin per project (`GameplayDllName`), and gives a world a script and an entity its components.
- The decompiled runtime (`OriginalRuntime`) advances by console steps and draws by itself. The author decided on 2026-12-22 that the game is written as in a modern engine, without recreating the console.

## Decision

- The rules are C# in `custom-tools/DbzLegendsGame/DbzLegendsGame`, a library of this repository. The converter copies the DLL next to the project it writes.
- The DLL only holds rules. Movement with collisions, camera, animation, input, double presses, fog and sorting are features of the engine. When one is missing, it is asked of the engine as a general feature, not worked around in the DLL.
- The values come from `VS.EXE` through the converter, in `.typeddata` files under `Battle/`. They are in seconds, units per second and degrees, never in frames or steps.
- The rules run in the fixed step of the characters of the engine (1/60 second), and give the same result at 30, 60 and 144 pictures per second.
- A fighter takes `FighterOrders` from an `IFighterOrderSource` ([ADR-0013](0013-battle-parts-share-contracts.md)). `PlayerOrderSource` makes them from named actions, so a button that the player changes is followed.

## Alternatives considered

- Running the decompiled runtime inside the engine: it would bring the console steps, its drawing and its fixed frame rate.
- Values written in the code of the DLL: they could not be checked against `VS.EXE` by the converter, nor changed without a build.

## Consequences

- The rules are tested without a window, in `DbzLegendsGame.Tests`, against paths measured in the game.
- Changing a value of the game is a change of data; changing a rule needs a build of the DLL.
- The DLL and the project it goes with must come from the same version of the converter (each document names its schema and its version).
