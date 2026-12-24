# Tasks

## Règle moteur moderne

Toute décision suit cette règle : le jeu et les features s'implémentent comme dans un moteur de jeu moderne (Unity, Unreal, Godot). On ne recrée pas le fonctionnement de la PSX ; on n'ajoute au moteur aucune exception de feature qui ne soit pas « moderne » ; on ne contourne pas les features du moteur dans la DLL gameplay (décision de l'auteur du 2026-12-22).

Chaque tâche cochée correspond à un commit qui inclut la mise à jour de ce fichier. L'icône donne le statut : ⏳ Todo, 🚧 In progress, 🧪 Needs testing, ✅ Done (case cochée), ⚠️ Blocked (question écrite sous la tâche, arrêt). Branche dédiée créée depuis `main`. Jamais de ressource du jeu commitée. Les conclusions de rétro-ingénierie (adresses, motifs d'instruction, cadence) restent dans la session principale.

## 1. Socle

- [x] ✅ 1.1 Ajouter le sous-module `custom-tools/CasaEngineMonogame` (URL du dépôt CasaEngineMonogame, épinglé sur un commit de `main`) et initialiser ses sous-modules en récursif. Relever les versions et les variantes de MonoGame de CasaEngine et de `PsxTools`. Validation : `git submodule status --recursive` montre les sous-modules de CasaEngine initialisés, `dotnet build` du projet `CasaEngine.csproj` du sous-module passe, et le relevé des versions MonoGame est noté sous la tâche (⚠️ en cas de conflit).
  - Fait : sous-module ajouté sur `a9ee85c17` (`main` de CasaEngine), sous-modules récursifs initialisés (`MGUI` `fc6d712`, `NvgSharp` `9c0da03`). `dotnet build custom-tools/CasaEngineMonogame/CasaEngine/CasaEngine.csproj` : 0 erreur.
  - Relevé MonoGame :
    - CasaEngine épingle `MonoGame.Framework.DesktopGL` 3.8.5.1 (`Directory.Packages.props:19`) ;
    - `PsxTools` référence `DesktopGL` 3.8.* et `WindowsDX` 3.8.*, résolus en 3.8.6.1 tous les deux ;
    - `DbzLegendsAnalyser` référence `DesktopGL` 3.8.4.1 et `WindowsDX` 3.8.* : le mélange des deux variantes existait déjà.
  - Conflit mesuré : un projet de sonde qui référence `PsxTools` et `CasaEngine.csproj` se construit, mais il résout DesktopGL et WindowsDX en 3.8.6.1. Sa sortie contient un seul `MonoGame.Framework.dll` (celui de DesktopGL 3.8.6.1, choisi par l'ordre de copie) et, à côté, les DLL SharpDX de WindowsDX. CasaEngine tourne donc sur une version (3.8.6.1) qui n'est pas celle sur laquelle il est construit (3.8.5.1), et la variante dépend de l'ordre de copie.
  - Réponse de l'auteur (2026-12-22) : option (a), sortir les décodeurs sans MonoGame de `PsxTools` (design, décision 5). Traité par la tâche 1.2.
- [x] ✅ 1.2 Créer la bibliothèque `custom-tools/DbzLegendsAnalyser/PsxFormats/` sans MonoGame (design, décision 5) :
  - projet `net9.0` sans paquet, espace de noms `PsxTools`, ajouté à `DbzLegendsAnalyser.slnx`, et référencé par `PsxTools` ;
  - y déplacer (`git mv`) `LzssDecompressor.cs` et `BinaryReaderHelper.cs` ;
  - y mettre `PsxImageDecoder` sans MonoGame (ses types et `DecodeToRgba`, qui rend des octets RGBA) ;
  - dans `PsxTools`, `PsxTextureFactory.DecodeToTexture2D`, de même signature que l'ancienne méthode, qui appelle `DecodeToRgba` ; renommer les appels des viewers.

  Validation :
  - `rg -n "Microsoft.Xna|MonoGame" custom-tools/DbzLegendsAnalyser/PsxFormats` ne trouve rien ;
  - `dotnet build custom-tools/DbzLegendsAnalyser/DbzLegendsAnalyser.slnx` passe ;
  - un test compare, pour un atlas de `TITLE.B`, les octets de `DecodeToRgba` à ceux de l'ancien décodeur (valeurs relevées avant le déplacement) ;
  - les viewers qui décodent des images s'affichent comme avant (vérification visuelle notée, faite avec la tâche 1.3).
  - Fait :
    - `PsxFormats` (`net9.0`, sans paquet) contient `LzssDecompressor`, `BinaryReaderHelper` (déplacés par `git mv`) et `PsxImageDecoder.DecodeToRgba` ; `PsxTools.PsxTextureFactory.DecodeToTexture2D` crée la texture ; 10 appels renommés dans 8 viewers.
    - `rg -n "Microsoft.Xna|MonoGame" custom-tools/DbzLegendsAnalyser/PsxFormats` : aucun résultat.
    - `dotnet build custom-tools/DbzLegendsAnalyser/DbzLegendsAnalyser.slnx` : 0 erreur (DbzLegendsAnalyser, DbzLegendsRemaster, PsxTools, PsxFormats, PsxFormats.Tests).
    - Empreintes de référence relevées avant le déplacement par un programme jetable qui appelait l'ancien `DecodeToTexture2D` sur une vraie `GraphicsDevice` puis `GetData`. Le test `PsxFormats.Tests` (xunit, versions de CasaEngine.Tests) retrouve les 3 empreintes SHA-256 : 3/3. Contrôle négatif : une empreinte modifiée fait échouer 1 test.
    - Le test lit `data/` (jonction locale vers le checkout principal, non commitée) ou `DBZ_LEGENDS_DATA`.
    - La vérification visuelle des viewers est faite avec la tâche 1.3.
- [x] ✅ 1.3 N'utiliser qu'un seul MGUI, celui de CasaEngine (design, décision 2) :
  - retirer le sous-module `custom-tools/MGUI` (`git submodule deinit`, `git rm`, `.gitmodules`) ;
  - repointer les 4 `ProjectReference` de `DbzLegendsAnalyser.csproj` et les 6 projets de `DbzLegendsAnalyser.slnx` vers `../CasaEngineMonogame/MGUI/...` ;
  - adapter DbzLegendsAnalyser a minima si l'API de MGUI a changé.
  - le sous-module `custom-tools/PsxSdkMonogame` n'est initialisé ni dans le worktree ni dans le checkout principal : l'initialiser et vérifier qu'il ne référence pas `custom-tools/MGUI` (sinon, le repointer aussi, dans le sous-module et selon ses règles).

  Validation :
  - `rg -n MGUI -g "*.csproj" -g "*.slnx" custom-tools/DbzLegendsAnalyser` ne montre plus que des chemins `../CasaEngineMonogame/MGUI/...`, et `.gitmodules` n'a plus d'entrée MGUI ;
  - `dotnet build custom-tools/DbzLegendsAnalyser/DbzLegendsAnalyser.slnx` passe ;
  - DbzLegendsAnalyser se lance, et l'interface MGUI de ses viewers s'affiche (vérification notée).
  - Fait :
    - sous-module `custom-tools/MGUI` retiré (`git submodule deinit`, `git rm`) ; `.gitmodules` n'a plus d'entrée MGUI ;
    - 4 `ProjectReference` et 6 projets de la solution repointés vers `../CasaEngineMonogame/MGUI/...` (`rg` ne montre plus que ces chemins) ;
    - adaptation a minima : `DbzLegendsAnalyser.csproj` passe `MonoGame.Framework.DesktopGL` de 3.8.4.1 à 3.8.5.1, sinon NU1605 (le MGUI de CasaEngine exige ≥ 3.8.5.1) ; aucun changement de code ;
    - `custom-tools/PsxSdkMonogame` initialisé (`4720dd2`) : aucune référence à MGUI ;
    - `dotnet build custom-tools/DbzLegendsAnalyser/DbzLegendsAnalyser.slnx` : 0 erreur ;
    - DbzLegendsAnalyser se lance (fenêtre « DbzLegendsAnalyser » ouverte, processus vivant après 8 s). La capture automatique ne voit pas la surface OpenGL : la vérification visuelle de l'interface MGUI et des viewers qui décodent des images (dont celle de la tâche 1.2) reste à faire par l'auteur.
    - Décision de l'auteur (2026-12-23) : il ne se sert plus de l'application DbzLegendsAnalyser ; la vérification visuelle est abandonnée et la tâche se ferme sur la build. Les projets de son dossier restent : `PsxFormats` (référencé par le convertisseur), `DbzLegendsRemaster` (source des annotations Ghidra citées) et `PsxTools`.
- [x] ✅ 1.4 Créer `custom-tools/DbzLegendsConverter/` : projet console `net9.0-windows`, solution `DbzLegendsConverter.slnx`, références vers `PsxFormats` (jamais `PsxTools`) et CasaEngine. Il prend en paramètres le dossier d'entrée et le dossier de sortie, et s'arrête sur un fichier d'entrée manquant. Ajouter `projects/` à `.gitignore`. Vérifier, pour `.sprite`, `.world`, `.cutscene`, `AssetInfos.json` et le fichier projet, qu'un chemin d'écriture existe dans le runtime de CasaEngine, et noter ces chemins (⚠️ s'il en manque un, design décision 4). Validation : `dotnet build custom-tools/DbzLegendsConverter/DbzLegendsConverter.slnx` passe ; un lancement sans `SUB/TITLE.B` sort en erreur avec le nom du fichier ; `git check-ignore projects/DbzLegends/x` répond.
  - Chemins d'écriture relevés dans CasaEngine (`a9ee85c17`). D'après `AGENTS.md` §9.9 de CasaEngine, la sauvegarde des assets appartient à l'outillage, `CasaEngine.EditorServices`, et non au runtime. Le convertisseur référence donc `CasaEngine.EditorServices`, une bibliothèque séparée de l'UI de l'éditeur (`CasaEngine.Editor`). Aucun chemin ne manque :
    - `.sprite`, `.world`, `.cutscene` (et `.texture`) : `EditorAssetWriterService.SaveAsset` → `EditorAssetJsonSerializer.TrySerialize` (`SpriteData`, `World`, `CutsceneAsset` via `CutsceneAssetJsonSerializer.Save`, `Texture`), écrit sous `EngineEnvironment.ProjectPath` ;
    - `AssetInfos.json` : `EditorAssetCatalogService.Add` puis `EditorAssetCatalogService.Save` ;
    - fichier projet : `ProjectSettingsHelper.Save(fileName, projectSettings)`, dans le runtime (`CasaEngine/Framework/Configuration/Project/ProjectSettingsHelper.cs:128`).
  - Fait : projet `custom-tools/DbzLegendsConverter/DbzLegendsConverter/` (`net9.0-windows`) et solution `DbzLegendsConverter.slnx`, références vers `PsxFormats`, `CasaEngine` et `CasaEngine.EditorServices`. Sa sortie n'a qu'un `MonoGame.Framework.dll` (DesktopGL 3.8.5.1, aucun SharpDX).
  - `dotnet build custom-tools/DbzLegendsConverter/DbzLegendsConverter.slnx` : 0 erreur.
  - Un lancement sans `SUB/TITLE.B` sort avec le code 2 et le message `Missing input file 'SUB\TITLE.B' in '…'`, sans créer le dossier de sortie. Avec toutes les entrées, il sort avec le code 3 (« génération pas encore implémentée ») et n'écrit rien.
  - `.gitignore` : `/projects/` ; `git check-ignore -v projects/DbzLegends/x` répond `.gitignore:55:/projects/`.

## 2. Lecture des ressources de l'écran titre

- [x] ✅ 2.1 Déplacer la lecture de la structure de `TITLE.B` du viewer `TITLE_B_View` vers `PsxFormats` (`TitleBLoader`), et la faire utiliser par le viewer et par le convertisseur. Validation :
  - un test (ou une sortie console comparée) montre que le viewer et le convertisseur obtiennent les mêmes 5 groupes et les mêmes 6 entrées de chargement sur `data/SUB/TITLE.B` ;
  - l'affichage du viewer est identique avant et après (vérification visuelle notée) ;
  - `dotnet build custom-tools/DbzLegendsAnalyser/DbzLegendsAnalyser.slnx` passe.
  - Fait :
    - `PsxFormats/TitleBLoader.cs` : `ReadLoadEntries`, `DecodeAtlas`, `ReadSpriteGroups`, `TryResolveSprite` et les paires d'atlas `(0,1)`, `(2,3)`, `(4,5)`, déplacés du viewer avec les mêmes contrôles de bornes. `TITLE_B_View` les appelle et garde la composition (positions finales, ordre de dessin, textures).
    - Le convertisseur lit `TITLE.B` par `TitleScreenSource.Read`, qui appelle `TitleBLoader` et refuse un fichier qui n'a pas 6 entrées, 5 groupes et des sprites tous situés dans un atlas (code de sortie 4). Lancement sur `data/` : `SUB\TITLE.B: 6 load-script entries, 5 sprite groups.`
    - Tests : `PsxFormats.Tests` 6/6 (dont 6 entrées, 5 groupes de 1, 1, 4, 4 et 1 sprites, chaque sprite résolu) ; `DbzLegendsConverter.Tests` 2/2 (mêmes entrées et mêmes groupes que le lecteur du viewer, fichier tronqué refusé avec son chemin).
    - Affichage du viewer : un programme jetable a appelé `TITLE_B_View.Initialize` sur une vraie `GraphicsDevice`, avant et après le déplacement, et a relevé le libellé, la taille et le SHA-256 des pixels de chaque image. Les 20 images sont identiques, octet pour octet. Cette comparaison remplace la vérification visuelle.
    - `dotnet build` des deux solutions : 0 erreur.
- [x] ✅ 2.2 Générer les images (fond 320×240 et atlas 256×256, avec leurs palettes) et un `.sprite` par sprite des 5 groupes : rectangle, taille et origine lus dans `TITLE.B`. Les écrire avec le code de CasaEngine. Mettre à jour la doc du convertisseur (`docs/`). Validation : les images générées sont comparées à celles du viewer `TITLE_B_View` (vérification visuelle notée) ; les `.sprite` se chargent par le runtime de CasaEngine dans un test ou un lancement du convertisseur.
  - Fait :
    - `TitleScreenAssetWriter` écrit `Images/title-background.png` (320×240) et `Images/title-logo-ui.png` (256×256), chacun avec sa `.texture`, ainsi que 11 `.sprite`, un par enregistrement de `TITLE.B`. L'écriture passe par `EditorAssetWriterService.SaveAsset` et `EditorAssetCatalogService.Add`. L'atlas de la carte mémoire (256×128) ne sert à aucun sprite de l'écran titre : il n'est pas écrit.
    - Rectangle : UV de l'enregistrement, résolu dans son atlas. Taille : largeur et hauteur de l'enregistrement. Origine : `(128 − localX, 128 − localY)`. `DrawSpriteGroup` @ 0x80048F88 place le coin haut-gauche du quad en `(localX − 128, localY − 128)` depuis l'origine du groupe (`ori t0,zero,0xff80` @ 0x80049160, `DbzLegendsRemaster/TITLE_EXE/SpriteRenderer.cs`).
    - Transparence de la console : un texel dont la couleur CLUT vaut 0x0000 est transparent, quel que soit son index (`PsxSdkMonogame/LibGpu.cs`, correction du 2026-08-01). C'est une option additive de `PsxImageDecoder` (`HardwareTransparency`), et les viewers gardent la convention de l'index 0. Dans l'atlas du logo, l'index 144 vaut 0x0000 sur 25 603 texels : avec la règle de l'index 0, ils seraient sortis en noir opaque.
    - PNG écrits par `PngEncoder` (`ZLibStream` de .NET, CRC-32 du format PNG), sans paquet ajouté ; ids déterministes par `Ids.For` (UUID v5, même schéma que le convertisseur Alundra).
    - Tests `DbzLegendsConverter.Tests` : 6/6. Chaque `.sprite` est relu par `SpriteData.Load` du runtime avec le bon id, le bon rectangle et la bonne origine ; les PNG relus par StbImageSharp (le décodeur du moteur) rendent exactement les octets décodés ; la transparence 0x0000 donne 26 525 texels transparents (contrôle négatif : avec la règle de l'index 0, le test échoue) ; deux lancements donnent les mêmes PNG.
    - Comparaison avec le viewer : le PNG du fond a les mêmes pixels que l'atlas du viewer (empreinte `86464589…`, aucun texel transparent dans les deux règles). Le PNG du logo diffère seulement par la transparence de l'index 144, comme voulu. Les deux PNG ont été regardés : fond de Goku SSJ3, et atlas du logo, des mentions et de PRESS START BUTTON sur fond transparent.
    - Doc : `docs/DBZ_LEGENDS_CONVERTER.md`, indexée dans `docs/README.md`.
    - `dotnet build` des deux solutions : 0 erreur ; `PsxFormats.Tests` : 6/6.
  - **Point ouvert (reproductibilité, design « Goals ») :** `Texture` n'a pas de constructeur qui prend son propre id. L'id des textures change donc à chaque lancement, et avec lui le `sprite_sheet_asset_id` des 11 `.sprite`. Seuls les PNG sont identiques d'un lancement à l'autre. `World`, `CutsceneAsset` et `StaticSpriteComponent` n'en ont pas non plus, ce qui touchera les tâches 4.1 et 4.2. Réponse possible : un changement CasaEngine additif, comme le commit `2f0d70002` (constructeurs `Guid id` ajoutés pour le convertisseur Alundra). Décision de l'auteur.

## 3. Constantes et cadence

- [x] ✅ 3.1 Relever dans Ghidra (ReVa), à partir des annotations de `TitleScreenTask.cs`, l'adresse et le motif d'instruction de chaque valeur d'animation de l'écran titre : durée et pas du fondu, positions de départ et pas des glissements et leur nombre de frames, période du clignotement, délai d'inactivité. Écrire la table du convertisseur et la lecture vérifiée dans `TITLE.EXE`, avec l'offset calculé depuis `t_addr` de l'en-tête PS-X EXE. Validation :
  - chaque entrée de la table cite son adresse Ghidra vérifiée ;
  - un test lit toutes les constantes sur `data/TITLE.EXE` et retrouve les valeurs du port (`TitleScreenTask.cs`) ;
  - un test sur un fichier modifié à une adresse échoue avec le message attendu (constante, adresse, octets attendus et trouvés).
  - Fait : `DbzLegendsConverter/TitleExeConstants.cs`, 24 constantes. Chaque adresse a été lue dans Ghidra (ReVa `read-memory` sur `/TITLE.EXE`, 2026-12-22) ; le mot lu est celui de `data/TITLE.EXE` à `0x800 + adresse - t_addr` (`t_addr` = 0x80020000) :
    - fondu : 0x80022034 (bandes 0x60), 0x800220EC (cible 0x80), 0x800220F0 (+8), 0x8002227C (+0xf8, soit -8 sur l'octet) ;
    - glissements : 0x800220B8 (départ 0x280), 0x800220C4 (bande 0x140), 0x80022114 (-0x50), 0x80022118 (-0xa0), donc 4 frames chacun ;
    - clignotement : 0x800221CC (`andi 7`, toutes les 8 frames), 0x800221EC (caché à 0x250) ; Start : 0x80022160 (0x800) ; inactivité : 0x800221B0 (`slti 0x191`) ;
    - biais x des groupes : 0x80022370, 0x800223A8, 0x80022460, 0x80022544 (-0x50), 0x800225A8 (0x1b0) ; bandes : 0x8002249C (0x140), 0x800224B0 (0x58), 0x800224C4 (0xf0), 0x800224DC (0xbc) ;
    - `SetupGeometry` de `main` : 0x800582A4 (0xa8), 0x800582A8 (0x80) ; `VSync(3)` de `RunFrameLoop` : 0x800587F8, délai de `jal VSync` @ 0x800587F4 (`VSync` @ 0x80070960 dans Ghidra).
  - Tests `TitleExeConstantsTests` : 24 valeurs égales à celles du port ; table et valeurs du port sur les mêmes noms ; désassemblage cohérent avec la valeur lue ; `slti` changé en `addiu` à 0x800221B0 refusé avec le message attendu ; fichier non PS-X EXE refusé. Convertisseur : 35/35. Contrôle négatif : `IdleLimitFrames` attendu à 0x190 fait échouer 1 test. Build de `DbzLegendsConverter.slnx` : 0 avertissement, 0 erreur.
  - `Program` lit et vérifie les constantes ; doc `docs/DBZ_LEGENDS_CONVERTER.md`, section « Title screen constants ».
- [x] ✅ 3.2 Mesurer la cadence d'images de l'écran titre (design, décision 7) : l'intervalle VSync lu dans le code à son adresse Ghidra, confirmé dans PCSX-Redux par un comptage de frames sur une durée connue. Écrire la valeur, sa preuve et la source de la fréquence NTSC dans la doc du convertisseur. Validation : la preuve (adresse et mesure) est notée sous la tâche. Sans mesure possible, ⚠️ et arrêt.
  - Code (Ghidra) : `RunFrameLoop` @ 0x800587A8 appelle `VSync(3)` une fois par tour de boucle. L'argument est à 0x800587F8 (`ori a0,zero,0x3`, délai de `jal VSync` @ 0x800587F4 ; `VSync` @ 0x80070960), lu et vérifié par `TitleExeConstants.FrameVSyncInterval`. Les autres appels de la boucle sont des `VSync(1)`, qui renvoient le compteur sans attendre.
  - Mesure (PCSX-Redux lancé par l'agent avec l'ISO SLPS-00355, état 4 sur l'écran titre, 2026-12-22) : entre deux pauses, le compteur de trames de libgpu (0x8008248C) passe de 933 à 1135, soit 202 trames. Dans le même intervalle, le compteur d'inactivité de la tâche titre (contexte +0x52, à 0x80017D06 ; tâche trouvée à 0x80017CA0 par son pointeur 0x80021E28) et `g_FrameCounter` @ 0x80083504 avancent tous deux de 68. 202 / 68 = 2,97, soit 3 trames par frame à la frame partielle près de chaque pause. Les points d'arrêt d'exécution de l'API web ne se déclenchaient pas : d'où la mesure par compteurs. Avant cela, un premier lancement sans `-run` avait figé le jeu après le chargement de l'état.
  - Fréquence : 59,826 Hz, psx-spx « GPU Timings », « Vertical Refresh Rates », NTSC mode on NTSC video clock, non entrelacé (texte relu sur https://psx-spx.consoledev.net/graphicsprocessingunitgpu/). L'affichage est non entrelacé : `SetDefDispEnv` @ 0x80074F78 met `isinter = 0`. La valeur 59,94 Hz du design est celle du mode entrelacé ; elle n'est pas retenue.
  - Cadence : 59,826 / 3 ≈ 19,942 images/s (`TitleExeConstants.FramesPerSecond`), testée ; convertisseur 36/36. Doc : section « Title screen frame rate ».

- [x] ✅ 3.3 Traiter les remarques P4 du verifier (tâche 5.1) : l'auteur m'a laissé décider le 2026-12-23. Décisions : `BlinkHiddenOffset` sort de la table (le PSX cache PRESS START en déplaçant son quad, le moteur le cache à sa façon) ; `StartButtonMask` doit valoir le bit Start de la manette, 0x800 (`docs/tasks/SDK_PAD_INPUT.md`), sinon refus ; `LocalOriginBias` et l'écran 320×240 se lisent dans `TITLE.EXE`. Validation : build et tests du convertisseur, contrôle négatif du refus, conversion complète sans changement des sprites ni du fichier projet.
  - Fait : trois entrées ajoutées à `TitleExeConstants.Table`, chacune lue dans Ghidra (ReVa `read-memory` sur `/TITLE.EXE`, 2026-12-23) :
    - `LocalOriginOffset` @ 0x80049160 (`80 FF 08 34`, `ori t0,zero,0xff80`, `DrawSpriteGroup`) ; `LocalOriginBias` = 0x10000 − 0xff80 = 128 ;
    - `DisplayWidth` @ 0x80058854 (`40 01 07 34`, `ori a3,zero,0x140`) et `DisplayHeight` @ 0x800587D8 (`F0 00 14 34`, `ori s4,zero,0xf0`), les arguments de `SetDefDispEnv` @ 0x80058858 dans `RunFrameLoop` (la hauteur passe par `s4`, rangé en cinquième argument dans le délai de l'appel).
  - `TitleScreenAssetWriter.LocalOriginBias` et `TitleScreenWorldWriter.ScreenWidth`/`ScreenHeight` retirés : l'origine des sprites, la résolution virtuelle et le passage écran → monde lisent les constantes. `BlinkHiddenOffset` retiré de la table : 26 constantes.
  - `TitleScreenCutsceneWriter.StartButton` rend `Buttons.Start` si `StartButtonMask` vaut 0x800, et lève `InvalidDataException` sinon ; `Program` le vérifie avant d'écrire (code 4). Test `ProgramTests` : le bit changé en 0x400 est refusé, rien n'est écrit. Contrôle négatif : sans la vérification, ce test échoue.
  - Build `DbzLegendsConverter.slnx` : 0 erreur. Tests : 53/53. Conversion complète : code 0, « 26 title screen constants checked » ; les `.sprite` et `DbzLegends.json` sont identiques à ceux d'avant, aux ids de texture près (ils changent à chaque lancement, voir les points ouverts).
  - Doc : `docs/DBZ_LEGENDS_CONVERTER.md`, sections « Title screen images and sprites » et « Title screen constants ».

## 4. Monde et cinématique

- [x] ✅ 4.1 Générer le monde de l'écran titre : une entité par sprite, aux positions de départ lues ; les bandes en `SpriteBlendMode.Subtractive` (design, décision 9) ; le projet en résolution virtuelle 320×240. Validation : le projet s'ouvre dans CasaEngine.Editor sans erreur de chargement, et une capture de l'état final de l'entrée est comparée à une capture de PCSX-Redux au même instant (vérification visuelle notée). La tâche reste 🧪 tant que l'auteur ne l'a pas vue.
  - Décision de l'auteur (2026-12-22) : le sprite est nommé par `StaticSpriteComponent.Load(JObject)`. `Load` exige aussi `id`, `name`, `local_transform` et `children_component` : le nœud porte ces clés, avec une transformation identité, puis la position passe par `LocalPosition`. Le `.world` est écrit par `EditorWorldWriter.SaveWorld(world, entities)`.
  - Fait : `TitleScreenWorldWriter.cs` (caméra 2D, 11 entités de sprite, 2 bandes) et `ProjectWriter.cs` (assets, monde, `AssetInfos.json`, `DbzLegends.json` en 320×240 `IntegerFit`). `Program` écrit le projet et sort avec 0. Les bandes : image blanche générée (téléversement du texel 0xFFFF par `LoadImageInVram` @ 0x800220A4), `Subtractive`, couleur 191 (0x60 / 0x80), ordre de dessin 1, entre le fond (0) et le texte (2). PRESS START part caché.
  - Projection : origine d'un groupe à l'écran = (0xa8 + x / 2, 0x80). Le facteur 1/2 est mesuré : la recomposition de l'état final à partir des fichiers générés, comparée à la capture PCSX-Redux de l'état 4, donne un écart absolu moyen de 11,5 / 11,3 / 8,7 (RVB) pour 1/2, et de 43 à 81 pour 1/4, 3/4 et 1. L'écart restant vient de l'étirement de la PSX (UV de u0 à u0 + w − 1 sur w pixels) : la moitié droite des sprites est décalée d'un pixel, et la dernière colonne n'est jamais affichée. Il n'est pas reproduit (règle « moteur moderne ») ; effet visible : une ligne blanche à x 160 dans le copyright. Noté dans la doc, section « Limits ».
  - Tests `TitleScreenWorldWriterTests` (6) : le monde se recharge par `World.Load` ; chaque entité nomme un sprite du catalogue ; bandes soustractives à 191 entre fond et texte ; positions de départ et finales ; PRESS START caché ; fichier projet. Convertisseur : 42/42. Build : 0 avertissement, 0 erreur.
  - Éditeur : `CasaEngine.Editor --project projects/DbzLegends/DbzLegends.json --open-asset TitleScreen.world` ouvre le monde, 14 entités, aucun avertissement ni erreur dans le journal. En Play (`--remote`, `casa-editor call play.start` puis `capture.viewport`), le monde s'affiche dans sa disposition de départ.
  - Comparaison faite avec la 4.2 : l'état final de l'entrée dans le moteur (Play, capture du viewport) contre la capture PCSX-Redux de l'état 4 donne un écart absolu moyen de 11,78 / 11,51 / 8,77 (RVB), le même que la recomposition hors moteur.
  - Reste pour ✅ : la vérification visuelle de l'auteur.
  - Remplacée par 4.3 (décision de l'auteur du 2026-12-22, option B) : le monde à entités et les bandes en sprites sont retirés, et la recette de l'auteur porte sur 4.3. La projection mesurée ici (facteur 1/2, écart avec PCSX-Redux) sert de référence à 4.3. Close avec l'accord de l'auteur sur 4.3.
- [x] ✅ 4.2 Générer la cinématique de l'écran titre en actions existantes, toutes en secondes (design, décision 8) : fondu d'entrée, glissements, clignotement sans fin, sortie sur Start ou au délai d'inactivité, fondu de sortie. Si la sortie sur délai ne s'exprime pas avec les actions existantes, ⚠️ et proposition d'un changement CasaEngine. Validation :
  - la cinématique passe la validation du moteur ;
  - un test vérifie qu'aucune `WaitFrames` ni `FadeScreenFrames` n'est générée ;
  - un test vérifie qu'une vitesse de glissement vaut `pas × cadence` ;
  - le lancement du projet montre l'enchaînement, sortie par Start et par délai comprises (vérification notée).

  La tâche reste 🧪 tant que l'auteur ne l'a pas vue.
  - Fait : `TitleScreenCutsceneWriter.cs` écrit `Cutscenes/TitleScreenEntrance.cutscene` (cinématique de démarrage du monde), `Cutscenes/TitleScreenExit.cutscene` et `title-input.buttonsMapping`. Détail des étapes dans la doc, section « Title screen cutscenes ». Toutes les durées sont des secondes (frames / 19,942).
  - Tests `TitleScreenCutsceneWriterTests` : les deux cinématiques se rechargent et passent `Validate()` ; aucune `WaitFrames` ni `FadeScreenFrames` ; vitesse de glissement = 80 × 19,942 px/s pour le logo, le copyright et les deux bandes ; durées 16 / 4 / 8 / 25 tours / 1 / 16 frames ; `startup_cutscene_asset_id` du monde = id catalogue de l'entrée. Convertisseur : 49/49. Build : 0 avertissement, 0 erreur.
  - Éditeur (Play, `casa-editor call play.start` puis `capture.viewport`) : l'entrée se termine, PRESS START clignote (visible puis caché sur deux captures successives), et après environ 22 s le fondu de sortie sur délai donne un écran noir.
  - **Non confirmé : la sortie par Start.** Entrée envoyée à la fenêtre de l'éditeur (WScript `SendKeys`, puis `keybd_event` après `SetForegroundWindow`, touche tenue 150 ms) : les captures 0,3 s et 1,8 s après sont identiques à celle d'avant (moyenne RVB 86,4 / 73,2 / 72,2). Le contrôle à distance n'a aucune commande d'entrée (`casa-editor commands` : seulement `play.status`, `play.start`, `play.stop`). Cause non établie ; à vérifier à la main par l'auteur (Entrée ou Start de la manette en Play).
  - Remplacée par 4.3 (décision de l'auteur du 2026-12-22, option B) : les deux cinématiques et leur mapping sont retirés. Leur chronologie (`TitleScreenTimeline`, durées en secondes, 25 tours de clignotement) est reprise telle quelle. Close avec l'accord de l'auteur sur 4.3.
- [x] ✅ 4.3 Générer l'écran titre comme écran d'interface animé (design, décisions 4, 8 et 9 révisées) :
  - monter le sous-module `custom-tools/CasaEngineMonogame` sur le commit qui contient `add-ui-screen-animations` archivé ;
  - écrire `Screens/title.xaml` par `UIScreenXamlSerializer` : une `Image` par sprite (positions finales en coordonnées de l'écran 320×240), les deux bandes en `BlendType="Subtractive"`, PRESS START à `Opacity` 0 ;
  - écrire `Screens/title.uiscreen` par `EditorAssetJsonSerializer`, avec :
    - `on_open_command` (décision de l'auteur du 2026-12-23, option B) : fondu d'entrée (`fade_screen`), un `animate` par glissement (`RenderTransform.Translation`, `delay_seconds` égal à l'état 0 plus le fondu, durée des glissements), `wait_animations`, puis `play_animation` du clignotement ;
    - `ui_animations` : le clignotement, une `Sequence` imbriquée de `repeatCount` 24 qui suit `TitleScreenTimeline`, puis l'attente de fin du délai d'inactivité ; `completed_command` : la sortie ;
    - `input_commands` : `start` → sortie ; `wait_animations` les retient pendant l'entrée ;
    - la commande de sortie : fondu, `wait_fade`, puis `close_screen` ;
  - écrire le mapping de l'interface (`UIInputMapping`, entrée `start` sur Start et sur la touche Entrée du clavier, décision de l'auteur du 2026-12-23), un monde vide (`FirstWorldLoaded`), et `FirstScreenName` ;
  - retirer la génération du monde à entités, des cinématiques et de `title-input.buttonsMapping` ;
  - vérifier si MGUI applique l'origine d'un `.sprite` à une `Image` (design, risques).

  Validation :
  - un test recharge l'écran par `UIScreenAsset` et passe les contrôles de `DataDrivenScreen` ;
  - un test vérifie l'ordre de `on_open_command` : `fade_screen`, les `animate`, `wait_animations`, `play_animation` ;
  - un test vérifie les durées (frames / cadence) et le `repeatCount` ;
  - un test vérifie qu'aucun `.cutscene` n'est écrit ;
  - le projet se lance : entrée, clignotement, sortie par Start et par délai, Start sans effet pendant l'entrée (vérification notée) ;
  - une capture de l'état final de l'entrée est comparée à celle de PCSX-Redux (état 4), comme en 4.1.

  - Premier blocage levé le 2026-12-23 : `add-ui-screen-animations` est archivé (voir les points ouverts).
  - Bloquée puis débloquée le 2026-12-23, design décision 4 : le moteur n'a pas de chemin d'écriture pour le document d'animation de `ui_animations` hors d'une interface qui tourne. Constats dans le code de CasaEngine `2a872be57` :
    - `UIAnimationSerializer.Serialize(UIAnimation, Func<MGElement, string>)` (MGUI, `UIAnimationSerializer.cs:63`) n'écrit l'`element` d'un nœud que depuis son `Owner`, un `MGElement` vivant (`UIAnimationSerializer.cs:145-155`) ; le seul moyen de le poser hors lecture est `UIAnimation.PresetOwner`, `internal` (`UIAnimation.cs:95`) ;
    - un `MGElement` demande un `MGWindow`, donc un `MGDesktop` et un `IUIDesktopRuntime` ; le moteur n'en a aucun sans carte graphique hors des projets de test ;
    - les DTO du document (`UIAnimationDocumentDto`, `UIAnimationNodeDto`) sont publics, mais leurs options JSON (`UIKeyFrameSerializer.JsonOptions`) sont `internal` : les sérialiser depuis le convertisseur recopierait le format, ce que la décision 4 interdit.
  - Proposition acceptée par l'auteur (2026-12-23) : le changement CasaEngine `add-ui-animation-document-writer`. Archivé et fusionné sur main de CasaEngine (`5ad7c518a`) ; l'écriture passe par `UIAnimationSerializer.Serialize(UIAnimation, IReadOnlyDictionary<UIAnimation, string>)` (MGUI ADR-0048). Le sous-module est monté sur ce commit.
  - Relevé pour la reprise (pas de code écrit) :
    - l'`Image` MGUI n'applique pas l'origine du `.sprite` : `CasaUIAssetProvider.TryResolveImage` ne garde que la texture et `PositionInTexture` (`CasaUIAssetProvider.cs:198-214`). La position XAML se calcule depuis le coin haut-gauche, comme le prévoit le design (risques) ;
    - le placement absolu passe par un `Canvas` et `CanvasLeft` / `CanvasTop` (entiers ; `Projects/PixelUiSample/Screens/edges.xaml`) ; les positions de l'écran titre sont entières ;
    - la commande de sortie doit finir par `close_screen` : sinon, après une sortie par Start, la fin de l'animation relance la sortie (la commande en attente est libre une fois le fondu fini) ; la fermeture annule l'animation.
  - Fait : `TitleScreenLayout.cs` (positions, bandes), `TitleScreenTimeline.cs` (durées), `TitleScreenUiWriter.cs` (`Screens/title.xaml`, `Screens/title.uiscreen`, `ui-input.buttonsMapping`), `ProjectWriter.cs` (monde vide avec une caméra 2D, `FirstScreenName`, `UIInputMapping`, `ScaleUI`). `TitleScreenWorldWriter.cs`, `TitleScreenCutsceneWriter.cs` et leurs tests sont retirés.
  - PRESS START : l'élément qui clignote est dans un parent que la sortie cache d'un coup ; sans cela, le clignotement, qui tourne encore, le ferait réapparaître pendant le fondu.
  - Le mapping porte aussi `Submit`, `Cancel` et les quatre directions, exigés par le moteur (`UINavigationInput.RequiredActions`), sur les entrées par défaut de MGUI. Trouvé au premier lancement : le jeu s'arrêtait. Les tests passent maintenant par `UINavigationInput`.
  - Tests `TitleScreenUiWriterTests` : l'écran est rechargé et joué par `DataDrivenScreen` sur un bureau sans carte graphique (`HeadlessUiTestHarness` du moteur, lié). Convertisseur : 53/53, 0 avertissement. Contrôles négatifs, chacun fait échouer les tests attendus : sans `wait_animations`, sans masquage à la sortie, sans la frame de l'état 0, sans `Submit`.
  - Lancement (`CasaEngine.Launcher`, 2026-12-23, captures datées) : fondu puis glissements finis à environ 1,2 s ; quatre appuis sur Entrée pendant l'entrée, sans effet ; clignotement ; Entrée à 9,03 s : fondu puis écran noir à 9,9 s ; sans appui : fondu à 21,3 s, noir à 22,1 s. Aucun avertissement ni erreur au journal. Le bouton Start d'une manette n'a pas été essayé en vrai.
  - Comparaison avec la capture PCSX-Redux de l'état 4 : écart absolu moyen 11,54 / 11,29 / 8,70 (4.1 : 11,78 / 11,51 / 8,77). La ligne blanche à x 160 du copyright est retirée ensuite, voir plus bas.
  - Retouche (réponse de l'auteur, 2026-12-23) : le `.sprite` garde w − 1 par h − 1 texels, les seuls que la console affiche, et l'`Image` les étire sur w par h pixels (`Stretch="Fill"`). Un rognage sans étirement laisserait un trou noir à x 255, entre les deux moitiés du fond. La ligne blanche disparaît, et l'écart avec PCSX-Redux passe à 0,29 / 0,27 / 0,26 dans le jeu lancé. L'écart relevé en 4.1 venait donc de là. Convertisseur : 54/54.
  - **Accord de l'auteur le 2026-12-23** : « OK titre », après l'essai de la branche commune (`b085b25`) dans CasaEngine.Launcher. L'auteur n'a pas dit s'il a utilisé le bouton Start d'une manette.

## 5. Intégration

- [x] ✅ 5.1 Lancer une conversion complète depuis le checkout principal (`D:\development\repo\dbz-legends-decomp\data`) vers `projects/DbzLegends/`. Vérifier que `git status` ne montre aucun fichier généré, faire tourner les builds des deux solutions et `openspec validate --all`, puis faire vérifier le changement par l'agent `verifier`. Validation : les sorties des commandes et le verdict du verifier sont notés sous la tâche.
  - Conversion : `DbzLegendsConverter D:/development/repo/dbz-legends-decomp/data projects/DbzLegends` → code 0, 25 fichiers, « TITLE.B: 6 load-script entries, 5 sprite groups », « TITLE.EXE: 24 title screen constants checked ». `git status --short` : seulement `?? .serena/` (dossier de l'auteur) ; `projects/` est ignoré (`.gitignore:55`). Aucun PNG ni fichier du disque dans `main...HEAD`.
  - Builds : `DbzLegendsConverter.slnx` 0 avertissement, 0 erreur, tests 50/50 ; `DbzLegendsAnalyser.slnx` 0 erreur, tests `PsxFormats.Tests` 6/6. Ses avertissements viennent de MGUI, PsxSdkMonogame, DbzLegendsRemaster, `PsxTools/TimLoader.cs` (inchangé) et `app.manifest` (WFO0003) ; aucun dans PsxFormats ni dans le convertisseur.
  - `openspec validate --all` : 2 passed, 0 failed.
  - Verifier : le rôle nommé `verifier` n'existe plus dans cette installation (pilotfish désinstallé le 2026-12-16). Agent ad hoc lancé avec la définition archivée (`~/.claude/backups/pre-pilotfish-uninstall-2026-12-16/agents/verifier.md`). Verdict **CONFIRMED** sur les 7 conditions : builds et tests, conversion et `git status`, cinématiques sans action en frames et cinématique de démarrage = id catalogue, constantes lues et refusées si l'instruction change (code 4, rien d'écrit) ou suivies si l'immédiat change (fondu 0,802 s → 1,605 s), fichier manquant (code 2, rien d'écrit) et usage (code 1), validation OpenSpec, scénarios des specs.
  - Corrigé après le verifier (P3) : un immédiat qui passe le contrôle d'instruction mais ne fait pas un état entier (pas du fondu à 7) faisait planter le programme après l'écriture des images. `Program` vérifie maintenant la chronologie (`TitleScreenTimeline.From`) avec la lecture des constantes : code 4, rien d'écrit. Test `ProgramTests` ; contrôle négatif : sans le correctif, il échoue.
  - Remarques P4 du verifier, traitées en 3.3 : `StartButtonMask` et `BlinkHiddenOffset` sont lus et vérifiés mais pas utilisés (le mapping écrit `Buttons.Start`, l'état caché est un `HideSprite`) ; `TitleScreenAssetWriter.LocalOriginBias = 128` et l'écran 320×240 sont des constantes du code et pas des lectures de TITLE.EXE.

## Points ouverts

- **Reproductibilité (tâche 2.2) :** `Texture`, `World`, `CutsceneAsset` et `StaticSpriteComponent` n'ont pas de constructeur qui prend leur id. Décision de l'auteur (2026-12-22) : pas de changement CasaEngine ; les ids de ces assets changent d'un lancement à l'autre, seuls les PNG et les ids des sprites sont stables. Depuis la 4.1, les entités et leurs `StaticSpriteComponent` ont aussi des ids stables (`Entity(Guid)`, et l'`id` passé à `Load`) ; restent variables les ids des textures, du monde et du composant de la caméra.

- **4.2, constat (pas une question) :** l'état 3 bascule le clignotement toutes les 8 frames (compteur 8, 16, …, 400) et passe au fondu de sortie à la frame 401, soit 25 tours. En 4.3, cela devient une `Sequence` imbriquée de `repeatCount` 24, dont la fin lance la sortie.
- **4.3, débloquée (2026-12-23) :** le changement CasaEngine `add-ui-screen-animations` est fusionné sur main et archivé (`2a872be57`, `openspec/changes/archive/2026-12-23-add-ui-screen-animations`). Son ADR est ADR-0345 ; main a aussi reçu `animate` et `wait_animations` (ADR-0334), qui bloquent les entrées pendant l'attente : l'écran titre utilise les animations nommées.

- **4.3, réponse de l'auteur (2026-12-23) :** oui au changement CasaEngine `add-ui-animation-document-writer` (écriture du document d'animation hors d'une interface vivante). Archivé le même jour : la 4.3 est débloquée.
- **4.3, réponse de l'auteur (2026-12-23), option B :** Start n'agit qu'après l'entrée, comme dans le jeu. L'entrée passe par `animate` et `wait_animations` (ADR-0334 de CasaEngine) ; spec « Écran titre animé », design décision 8 et tâche 4.3 révisés.

- **4.3, constat à signaler à CasaEngine :** une `UISequenceAnimation` qui se répète ne lance pas un enfant de durée nulle placé à la toute fin d'un tour (`UIAnimation.Advance` remet la séquence au début avant). Sans effet ici : chaque demi-tour pose son opacité en commençant.
- **4.3, réponse de l'auteur (2026-12-23) :** oui, retirer la dernière colonne et la dernière ligne de texels, que la console n'affiche jamais. Le défaut MGUI ci-dessus n'est pas à corriger pour l'instant.

## Workflow follow-up

- Recette de l'auteur de l'écran titre (tâche 4.3) : faite le 2026-12-23, « OK titre ».
- **4.3, réponse de l'auteur (2026-12-23) :** oui, l'entrée `start` du mapping de l'interface est aussi liée à la touche Entrée du clavier. C'est un choix du convertisseur, pas une donnée du jeu.
- `openspec archive add-casaengine-project-converter` après la fusion.
- Changements suivants : les écrans de SELECT.EXE, qui dépendront de `add-sprite-scale-rotation-tween` dans CasaEngineMonogame.
