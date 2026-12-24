# ADR-0008: The mountains are a flat panel that follows the camera

- **Status**: Accepted
- **Date**: 2026-12-23
- **Source**: this chantier: `openspec/changes/add-battle-flight/design.md`, decisions 8 to 10, and question 11, approved by the author on 2026-12-23

## Context

- The game draws the mountains as a flat strip that always faces the camera, 2385 units behind what it looks at, and scrolls their picture when the camera turns.
- The converter first wrote them as a cylinder fixed around the arena. Its foot was curved on the screen, and it only suited the opening camera, which stays in the middle. The combat camera moves with the fighters.

## Decision

- The backdrop is a flat vertical panel of 7168 units. `ArenaScript` puts it 2385 units behind the target of the camera, turns it to the camera around the vertical axis, and scrolls its picture with the heading: 8 pairs of views in a turn.
- The ground and the panel are in the `Background` render layer, the ground first. The panel is drawn over the ground, and nothing of the fight can go behind it.
- The panel is a moving entity (`EntityPolicySet.DynamicDefault`). A model is static by default, and the engine then keeps its first place: the panel disappeared when the fight started.
- The 80 clouds are plain sprites at fixed places of the world, always visible. The rule that hides them in the game depends on the target of its old camera, and is not kept.

## Alternatives considered

- The cylinder: curved foot, and mountains that come nearer when the camera moves to a side.
- A sky box: it would lose the distance of the strip and the line where it meets the ground.

## Consequences

- The horizon is straight, and the picture covers the screen in 4:3, 16:9 and 21:9 for every place of the fighters (tested).
- A world that shows an arena needs `ArenaScript`, or a script that inherits from it, and entities named `camera` and `backdrop`.
- When both fighters are high, the clouds stay on the screen, where the game hides them. A cloud near the camera can whiten a corner of the picture; the game shows this too, when only one fighter is high (PCSX-Redux captures of 2026-12-24).
