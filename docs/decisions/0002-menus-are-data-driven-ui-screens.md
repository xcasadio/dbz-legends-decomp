# ADR-0002: Rebuild the menus as data-driven UI screens, not worlds with cutscenes

- **Status**: Accepted
- **Date**: 2026-12-22
- **Source**: this chantier: author's answer "B" of 2026-12-22 to the MGUI study, recorded in `openspec/changes/add-casaengine-project-converter/proposal.md` and `design.md` (decision 8)

## Context

- Tasks 4.1 and 4.2 of the change `add-casaengine-project-converter` generated the title screen as a world with one entity per sprite, plus two cutscenes (entrance and exit) built from existing cutscene actions (`MoveSprite`, `TintSprite`, `Repeat`, `ExitOnInput`).
- The author asked why the screen used a cutscene and not MGUI animations. A data-driven `.uiscreen` could not play an animation, react to an input other than Submit and Cancel, or chain an action to the end of a duration.
- The rule of 2026-12-22 applies: implement features as a modern engine would (Unity, Unreal, Godot), recreate no console behaviour, add no non-modern exception.

## Decision

- The menus of DRAGON BALL Z LEGENDS are rebuilt as data-driven UI screens (`.uiscreen` with its MGUI XAML), not as worlds driven by cutscenes. The title screen is the first one (task 4.3).
- What the screen needed went into the engine first, as the CasaEngine change `add-ui-screen-animations`:
  - `ui_animations` and `play_animation` for the animations;
  - `input_commands` for a command run by a named input;
  - the `completed_command` of an animation as the only delay mechanism, with no timer.
- The converter writes the screen through CasaEngine's serializers, with every duration converted from frames to seconds at the measured frame rate.

## Consequences

- Task 4.3 of `add-casaengine-project-converter` stays blocked until `add-ui-screen-animations` is archived. Tasks 4.1 and 4.2 are replaced: their world and cutscenes are removed, and their timeline (`TitleScreenTimeline`) is reused.
- The menus of SELECT.EXE follow the same path, and their needs become CasaEngine changes before converter work.
- Menu animations run on the UI clock: they ignore the world time scale and the world pause.
