# Documentation Index

This folder contains documentation for the DBZ Legends decompilation project.

## Guides

| Document | Description |
|----------|-------------|
| [FUNCTION_EXTRACTION.md](FUNCTION_EXTRACTION.md) | How to extract assembly from PSX executables |
| [DECOMPILATION_GUIDE.md](DECOMPILATION_GUIDE.md) | Complete decompilation workflow (compile, compare, iterate) |
| [DECOMPILATION_NOTES.md](DECOMPILATION_NOTES.md) | Knowledge base with patterns, tips, and discoveries |
| [decisions/](decisions/README.md) | Architecture Decision Records |
| [DBZ_LEGENDS_CONVERTER.md](DBZ_LEGENDS_CONVERTER.md) | DBZ Legends to CasaEngine project converter |
| [STG_TX_FILE_FORMAT.md](STG_TX_FILE_FORMAT.md) | Battle arena image files `STGxTX.B` |
| [AT_FILE_FORMAT.md](AT_FILE_FORMAT.md) | Fighter archives `AT1/*.B` and `AT2/*.B` |
| [OPTIONS_AND_SAVE_STUDY.md](OPTIONS_AND_SAVE_STUDY.md) | Options menu and save data: proven behaviour and CasaEngine gaps |
| [MODE_SELECT_STUDY.md](MODE_SELECT_STUDY.md) | Mode select menu: proven behaviour, images, timings and next screens |
| [VS_SELECT_STUDY.md](VS_SELECT_STUDY.md) | VS mode: mode, teams, arena, result screen, and what the game hands to the battle |
| [FIGHTER_MELEE_COMBAT.md](FIGHTER_MELEE_COMBAT.md) | Melee combat of the VS mode: attacks, reactions, combos, proofs |
| [FIGHTER_MELEE_TABLES.md](FIGHTER_MELEE_TABLES.md) | Generated melee tables of the 38 fighters |
| [CASAENGINE_BATTLE_STUDY.md](CASAENGINE_BATTLE_STUDY.md) | Battle (VS.EXE) study and proposed slicing for CasaEngine |
| [BATTLE_SOUND_STUDY.md](BATTLE_SOUND_STUDY.md) | Battle sounds (VS.EXE): banks, playback rates, music, engine mapping |

## Quick Reference

### Extract a function
```bash
python tools/extract_func.py <overlay> <address> <size> --name <name> --save
```

### Compile and compare
```bash
python tools/compile_func.py <overlay> <function> --compare <address> <size>
```

### Compile only
```bash
python tools/compile_func.py <overlay> <function> --full
```

## For AI Assistants

When asked to work on decompilation:

1. **Read** `docs/DECOMPILATION_NOTES.md` for known patterns and issues
2. **Follow** `docs/DECOMPILATION_GUIDE.md` for the workflow
3. **Use** `docs/FUNCTION_EXTRACTION.md` for extraction commands
4. **Update** `docs/DECOMPILATION_NOTES.md` with new discoveries

### Maximum Iterations Rule

When decompiling a function, attempt **maximum 30 iterations** to achieve matching.
After 30 attempts, mark the function as NON_MATCHING and move on.
