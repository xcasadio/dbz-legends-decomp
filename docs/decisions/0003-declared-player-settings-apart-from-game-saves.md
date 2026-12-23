# ADR-0003: Declare player settings as project data, apart from game saves

- **Status**: Accepted
- **Date**: 2026-12-23
- **Source**: `openspec/changes/add-options-menu-and-saves/proposal.md`, author decisions Q2 and Q3; `design.md`, decisions 2 and 3

## Context

The original game keeps everything in one memory card file: the options (difficulty, stereo or mono, button layout of both players), two unlocks, and six progress slots for the story and SP modes. Evidence: `RunSaveWriteFlow @ 0x800218D4`, detailed in `docs/OPTIONS_AND_SAVE_STUDY.md` section 3.

The generated CasaEngine project has no gameplay DLL, and its menus are data-driven UI screens (ADR-0002). CasaEngine has a save service for games, but nothing that declares, applies and stores player settings.

## Decision

- Player settings are declared as project data: name, allowed values and default. The generated project declares `audio.output`, `game.difficulty`, `input.player1` and `input.player2`. Defaults are read from `SLPS_003.55`.
- The logic that reads, changes, stores and restores them is a generic CasaEngine feature. The project does not get a gameplay DLL for it.
- Settings are stored apart from game saves. Unlocks and mode progress go to a game save, in a separate change.
- The memory card format (128-byte records, XOR checksum, blocks, icons) is not reproduced, and existing card files are not imported.

## Consequences

- Loading the settings no longer restores the unlocks, unlike the original game. The author accepted this.
- The Options screen depends on four CasaEngine changes: `add-user-settings`, `add-ui-screen-settings-binding`, `add-runtime-input-rebinding` and `add-audio-mono-output`.
- Combat code will read the difficulty and the button layout from the declared settings, by name, not from a fixed memory address.
- A second change is needed for the unlocks and the progress slots before the story and SP modes can be resumed.
