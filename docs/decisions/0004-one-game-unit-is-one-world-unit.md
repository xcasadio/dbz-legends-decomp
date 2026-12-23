# ADR-0004: One game unit is one CasaEngine world unit in battles

- **Status**: Accepted
- **Date**: 2026-12-23
- **Source**: this chantier: `openspec/changes/add-battle-arena-conversion/design.md`, decision 2, approved by the author on 2026-12-23

## Context

- The battle of DRAGON BALL Z LEGENDS (`VS.EXE`) is a 3D scene in integer units: the camera is 1568 units from its target, a ground cell is 256 units, the backdrop is 2385 units from the middle.
- Its y axis points down and its z axis points away from the viewer. In CasaEngine y points up and z points toward the viewer.
- The next battle pieces (fighters, speeds, attack ranges, camera) bring many more lengths read from the same executable.

## Decision

- One game unit is one CasaEngine world unit. No scale factor.
- A game position (x, y, z) becomes (x, -y, -z). Changing both signs is a rotation, so pictures and turning directions are not mirrored.
- Every battle world, model, camera and gameplay value follows this rule. Durations and speeds are converted from frames to seconds, which this rule does not change.

## Alternatives considered

- Scale to one unit per metre: the game gives no length in metres, so the factor would be invented, and every value read from the game would need a conversion.

## Consequences

- A length read in the game can be compared directly with the generated worlds.
- Worlds are thousands of units wide: cameras need a far plane above the engine default of 1000.
- Engine defaults expressed for metre-sized worlds (physics, fog, light ranges) must be set explicitly in battle worlds.
