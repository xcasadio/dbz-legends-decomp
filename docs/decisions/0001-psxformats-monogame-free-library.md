# ADR-0001: Split a MonoGame-free PsxFormats library out of PsxTools

- **Status**: Accepted
- **Date**: 2026-12-22
- **Source**: this chantier: OpenSpec change `add-casaengine-project-converter`, task 1.1 blocker and the author's answer "a" (`openspec/changes/add-casaengine-project-converter/tasks.md`, design decision 5)

## Context

- CasaEngine pins `MonoGame.Framework.DesktopGL` 3.8.5.1 (`custom-tools/CasaEngineMonogame/Directory.Packages.props:19`).
- `PsxTools` references both `MonoGame.Framework.DesktopGL` and `MonoGame.Framework.WindowsDX` at `3.8.*` (`custom-tools/DbzLegendsAnalyser/PsxTools/PsxTools.csproj:10-11`), resolved to 3.8.6.1.
- A probe project referencing `PsxTools` and `CasaEngine.csproj` built, but resolved both variants at 3.8.6.1. Its output held a single `MonoGame.Framework.dll`, picked by copy order (DesktopGL), next to the WindowsDX SharpDX assemblies. CasaEngine would then run on a MonoGame version it was not built against, with a variant chosen by copy order.

## Decision

- A new library `custom-tools/DbzLegendsAnalyser/PsxFormats` (`net9.0`, no package) holds the format code the converter needs, without MonoGame. It keeps the `PsxTools` namespace so callers of the moved types do not change.
- `LzssDecompressor` and `BinaryReaderHelper` move there as they are; `PsxImageDecoder` moves there without MonoGame and decodes to RGBA bytes (`DecodeToRgba`). The `TITLE.B` reader (`TitleBLoader`) is written there.
- `PsxTools` references `PsxFormats` and keeps texture creation in `PsxTextureFactory.DecodeToTexture2D`, with the signature of the former `PsxImageDecoder.DecodeToTexture2D`.
- The converter references `PsxFormats`, never `PsxTools`, so only CasaEngine's MonoGame is loaded in its process.
- Rejected: aligning `PsxTools` on DesktopGL 3.8.5.1 alone; accepting the current resolution.

## Consequences

- The converter and the viewers share one reader per format, with no MonoGame in the shared code.
- Viewer calls to `PsxImageDecoder.DecodeToTexture2D` are renamed to `PsxTextureFactory.DecodeToTexture2D`.
- `TimLoader`, `StgTxDecoder`, `StgMdLoader` and `ChBinVisuals` stay in `PsxTools`; moving them is deferred to a later change, when a converter needs them.
- `DbzLegendsAnalyser` keeps its own DesktopGL/WindowsDX mix, unchanged by this decision.
