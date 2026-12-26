# ADR-0010: Battle music is rendered to audio files at conversion time

- **Status**: Accepted
- **Date**: 2026-12-23
- **Source**: this chantier: `openspec/changes/add-battle-sound-conversion/design.md`, decision 4, and question 3 of `proposal.md`, approved by the author on 2026-12-23

## Context

- The music of the battles and of the super attacks is not recorded: it is 19 sequences (`SEQ`) played with a bank of 35 instrument tones (`VAB`), both in `SOUND/BGM.B` (`docs/BATTLE_SOUND_STUDY.md`).
- CasaEngine has no sequencer. It plays an audio file as a streamed music that can go back to a given sample at its end (`loop_start_sample`).
- It also has `PsxSpu`, a synthesizer of the console's sound unit that can run outside of the game.
- The author's rule: the game is made as in a modern engine, without recreating the console.
- The game adds reverb to its music only.

## Decision

- The converter plays each sequence once, ahead of time, and writes a stereo 44100 Hz `.wav` and a streamed `.sound`.
- The sequencer lives in the converter. Neither the engine nor the gameplay code gets one, and the generated project holds no sequence and no instrument bank.
- The volumes, bends and voices follow the game's code; the times follow the tempo in seconds, not the game's screen refreshes.
- The reverb of the game is part of the file.
- A looped music holds its start and two turns of its loop, and repeats from the second turn.

## Alternatives considered

- A sequencer in the engine or in the gameplay code: it would recreate the console at run time for one game.
- A dry music with a reverb effect of the engine: adjustable, but no longer the original sound.

## Consequences

- The 19 files take 185 MB, outside of Git like every generated asset.
- The tempo and the instruments cannot change during a battle; only the volume and the usual effects of the engine can.
- The converter depends on `PsxSpu`. If the engine drops it, the converter must keep its own copy.
- Measured against the emulator, the battle music is 0.17 % faster and at most 1.6 dB brighter above 5000 Hz.

## Update, 2026-12-26

`PsxSpu` leaves CasaEngine. The converter does not keep its own copy: it references the `PsxSpuCore` project of the
`PsxSdkMonogame` submodule, which holds the computation taken from the engine, the noise clock fix included. The WAV files
of a conversion are identical before and after the change.
