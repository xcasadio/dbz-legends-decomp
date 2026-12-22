# Proposal

## Règle moteur moderne

Toute décision suit cette règle : le jeu et les features s'implémentent comme dans un moteur de jeu moderne (Unity, Unreal, Godot). On ne recrée pas le fonctionnement de la PSX ; on n'ajoute au moteur aucune exception de feature qui ne soit pas « moderne » ; on ne contourne pas les features du moteur dans la DLL gameplay (décision de l'auteur du 2026-12-22).

## Why

Les menus de DRAGON BALL Z LEGENDS doivent être refaits dans CasaEngine.Editor. Il faut pour cela un projet CasaEngine qui contient les images, les sprites, les mondes et les cinématiques du jeu d'origine.

Écrire ce projet à la main recopierait des centaines de valeurs : rectangles de sprites, palettes, positions, durées, pas d'animation. Aucune de ces recopies ne serait vérifiable.

Un convertisseur lit les ressources du jeu et génère ce projet. Tant qu'il n'existe pas, aucun écran ne peut être refait. L'écran titre (TITLE.EXE et `SUB/TITLE.B`) sert de pilote : il est le mieux documenté (`docs/tasks/TITLE_EXE_*.md`, `docs/TITLE_B_FILE_FORMAT_ANALYSIS.md`).

Un menu est un écran d'interface, pas un monde : décision de l'auteur du 2026-12-22 (option B). L'écran titre devient donc un écran MGUI piloté par les données (`.uiscreen` et XAML), animé par les animations de MGUI. Le changement CasaEngine `add-ui-screen-animations` apporte ce qui manquait : animations déclarées dans le `.uiscreen`, commande liée à une entrée, délai par la fin d'une animation.

## What Changes

- **CasaEngineMonogame devient un sous-module git** de ce dépôt (décision de l'auteur du 2026-12-22). Le convertisseur référence ses bibliothèques pour écrire les assets dans le format exact du moteur.
- **Un seul MGUI, celui de CasaEngine** (décision de l'auteur du 2026-12-22). Le sous-module `custom-tools/MGUI` est retiré, et DbzLegendsAnalyser référence `custom-tools/CasaEngineMonogame/MGUI`. Ce MGUI (`fc6d712`) descend du commit épinglé aujourd'hui (`004a7a7`), et les six projets MGUI utilisés y existent.
- **Un nouvel outil console C#** dans `custom-tools/`, le convertisseur :
  - il prend en entrée le dossier des fichiers extraits du disque (`data/`, ignoré par git) et en sortie le dossier du projet généré ;
  - plus tard, il lira directement l'ISO ; ce changement ne le fait pas.
- **Réutilisation du code existant, sans duplication.** Les décodeurs dont le convertisseur a besoin (`LzssDecompressor`, `BinaryReaderHelper`, le décodage des pixels de `PsxImageDecoder`) passent de `PsxTools` dans une nouvelle bibliothèque sans MonoGame, `PsxFormats`, que `PsxTools`, les viewers et le convertisseur utilisent. La lecture de la structure de `TITLE.B` (script de chargement, groupes de sprites), qui vit aujourd'hui dans le viewer `TITLE_B_View`, passe dans `PsxFormats`, et le viewer l'utilise depuis là.
- **Projet généré pour l'écran titre** :
  - le projet et son `AssetInfos.json` ;
  - les images du fond 320×240 et de l'atlas 256×256, décodées avec leurs palettes ;
  - un `.sprite` par sprite des 5 groupes de `TITLE.B` ;
  - un écran d'interface (`.uiscreen` et son XAML) qui rejoue l'écran titre :
    - les sprites sont des `Image` du XAML ;
    - les bandes noires sont des `Image` en `BlendType="Subtractive"` ;
    - fondu d'entrée et de sortie par `fade_screen` ;
    - glissements et clignotement de PRESS START par les `ui_animations` ;
    - sortie sur Start par `input_commands` ;
    - délai d'inactivité par la `completed_command` de l'animation, sans minuteur ;
  - le projet ouvre cet écran au démarrage (`FirstScreenName`) sur un monde vide, avec le mapping d'entrées de l'interface (`UIInputMapping`).
  - Le monde à entités et les cinématiques des tâches 4.1 et 4.2 sont retirés par la tâche 4.3.
- **Valeurs d'animation lues dans `data/TITLE.EXE`**, jamais recopiées dans le code (décision de l'auteur du 2026-12-22). Chaque constante est lue à son adresse prouvée dans Ghidra. Le convertisseur vérifie que l'instruction attendue s'y trouve, et s'arrête sur une erreur qui nomme l'adresse sinon.
- **Temps, pas frames** (décision de l'auteur du 2026-12-22) : les durées et les pas par frame du jeu sont convertis en secondes et en unités par seconde, avec la cadence PSX mesurée. Le projet généré n'utilise aucune action comptée en frames.
- **Le projet généré est ignoré par git** (décision de l'auteur du 2026-12-22) : il se reconstruit à partir de `data/` avec le convertisseur.

## Capabilities

### New Capabilities

- `casaengine-project-converter` : générer, à partir des fichiers extraits du disque de DBZ Legends, un projet CasaEngine ouvrable dans l'éditeur. Pour ce changement, cela couvre l'écran titre : images, sprites et écran d'interface animé, avec des valeurs d'animation lues dans l'exécutable d'origine et converties en temps.

### Modified Capabilities

Aucune.

## Impact

- **Nouveau sous-module** `custom-tools/CasaEngineMonogame`, avec ses propres sous-modules MGUI et NvgSharp. **Sous-module retiré** : `custom-tools/MGUI`.
- **Références modifiées** : `DbzLegendsAnalyser/DbzLegendsAnalyser.csproj` (4 `ProjectReference`) et `DbzLegendsAnalyser.slnx` (6 projets du dossier `/MGUI/`) pointent vers `custom-tools/CasaEngineMonogame/MGUI`.
- **Nouveau projet** `custom-tools/DbzLegendsConverter/` (nom proposé), ajouté à `custom-tools/DbzLegendsAnalyser/DbzLegendsAnalyser.slnx` ou à une solution à part (voir le design).
- **Code existant modifié** : DbzLegendsAnalyser s'adapte à la version plus récente de MGUI si son build l'exige ; les décodeurs cités passent de `PsxTools` dans `PsxFormats`, qui reçoit aussi le lecteur de structure de `TITLE.B` ; `PsxTools` garde la création des `Texture2D` (`PsxTextureFactory`), et `DbzLegendsAnalyser/Viewers/TITLE_B_View.cs` s'en sert.
- **`.gitignore`** : le dossier du projet généré.
- **Documentation** : un document du convertisseur dans `docs/`.
- **Dépend du changement CasaEngine `add-ui-screen-animations`** (dépôt CasaEngineMonogame). La tâche 4.3 reste ⚠️ tant que ce changement n'est pas archivé ; le pointeur du sous-module `custom-tools/CasaEngineMonogame` avance alors sur le commit qui le contient.
