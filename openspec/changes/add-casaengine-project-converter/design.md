# Design

## Context

Voir `proposal.md` (Why) et `specs/casaengine-project-converter/spec.md` (exigences).

État relevé dans les dépôts :

- **Les deux dépôts sont en .NET 9, donc compatibles.**
  - DBZ : `DbzLegendsAnalyser` et `DbzLegendsRemaster` ciblent `net9.0-windows7.0` (WinExe), et `PsxTools` est une bibliothèque `net9.0-windows7.0`.
  - CasaEngine : `DotNetVersion` = 9.0 (`Directory.Build.props:3`), et `CasaEngine.csproj` cible `net$(DotNetVersion)-windows`.
- **Décodeurs déjà présents dans `PsxTools`** : `LzssDecompressor`, `PsxImageDecoder`, `TimLoader`, `BinaryReaderHelper`. `PsxTools` référence les paquets `MonoGame.Framework.DesktopGL` et `MonoGame.Framework.WindowsDX` 3.8.*.
- **Structure de `TITLE.B`.** Elle est décrite par `docs/TITLE_B_FILE_FORMAT_ANALYSIS.md` : un en-tête, un script de chargement de 6 entrées, 5 groupes de sprites, des palettes. Elle est lue aujourd'hui dans le viewer `DbzLegendsAnalyser/Viewers/TITLE_B_View.cs`, et rejouée par le port (`DbzLegendsRemaster/TITLE_EXE/TitleImages.cs`, `TitleScreenTask.cs`).
- **Un projet CasaEngine** est un fichier `.json`, avec `FirstWorldLoaded`, `FirstScreenName`, `UIInputMapping`, `VirtualResolution` et `IsFixedTimeStep`, plus `AssetInfos.json`, des `.world`, des `.sprite`, des `.uiscreen` et leur XAML (modèle d'écran animé : `CasaEngineMonogame/Projects/PixelUiSample`, écran `Splash`).
- **Les sous-modules.** CasaEngine a ses propres sous-modules `MGUI` et `NvgSharp`. DBZ a déjà `custom-tools/MGUI` et `custom-tools/PsxSdkMonogame`.

## Goals / Non-Goals

**Goals**

- Une conversion reproductible : les mêmes fichiers d'entrée donnent le même projet, octet pour octet hors horodatage.
- Chaque valeur du projet généré a une origine traçable : un octet du fichier d'entrée, ou une constante lue à une adresse Ghidra.

**Non-Goals**

- La lecture directe de l'ISO.
- Les écrans de SELECT.EXE et les autres menus : des changements suivants.
- Le code de triche de l'écran titre (combinaison `0x1D0`), qui demande du code de jeu.
- L'enchaînement vers le menu suivant (LoadExec de SELECT.EXE) : le pilote s'arrête après le fondu de sortie.

## Decisions

Chaque décision ci-dessous est vérifiée contre la règle « moteur moderne » (`proposal.md`). Le convertisseur traduit les données du jeu d'origine en assets et en actions standard du moteur ; il ne reproduit aucun mécanisme de la PSX (VRAM, CLUT à l'exécution, semi-transparence PSX, comptage de frames).

1. **Sous-module `custom-tools/CasaEngineMonogame`**, épinglé sur un commit de `main` de CasaEngine, avec ses sous-modules initialisés en récursif.
   - *Alternatives :* une référence de projet par chemin local, ou un paquet NuGet. L'auteur a choisi le sous-module : le build est reproductible sur une autre machine, et la version de CasaEngine est fixée par le commit.
2. **Un seul MGUI, celui de CasaEngine** (décision de l'auteur). Le sous-module `custom-tools/MGUI` est retiré (`git submodule deinit`, `git rm`, entrée de `.gitmodules`). `DbzLegendsAnalyser.csproj` et `DbzLegendsAnalyser.slnx` pointent vers `../CasaEngineMonogame/MGUI/...`.
   - Ce MGUI est plus récent : son commit `fc6d712` descend de `004a7a7`, vérifié avec `git merge-base --is-ancestor`. Les six projets référencés (`MGUI.Core`, `MGUI.FontStashSharp`, `MGUI.MonoGame.Integration`, `MGUI.MonoGame.LegacyRenderer`, `MGUI.Rendering.Abstractions`, `MGUI.Shared`) y existent.
   - Si l'API a changé, DbzLegendsAnalyser est adapté a minima, sans autre refactor.
   - Conséquence : la version de MGUI de DbzLegendsAnalyser suit désormais le commit épinglé de CasaEngine.
3. **Un projet console à part**, `custom-tools/DbzLegendsConverter/DbzLegendsConverter.csproj` (`net9.0-windows`), avec sa propre solution `DbzLegendsConverter.slnx`. Il référence `PsxFormats` (décision 5) et les projets runtime de CasaEngine nécessaires (au minimum `CasaEngine.csproj`).
   - *Alternative :* l'ajouter à `DbzLegendsAnalyser.slnx`.
   - *Rejetée parce que :* construire l'analyseur obligerait alors à construire CasaEngine et ses sous-modules.
4. **Écriture des assets par le code de CasaEngine.** Les `.sprite`, `.world`, `.uiscreen`, le XAML et `AssetInfos.json` sont écrits par les sérialiseurs du moteur, jamais par du JSON ou du XAML écrit à la main. Le `.uiscreen` passe par `EditorAssetJsonSerializer` (`SaveUIScreenAsset`). Le XAML passe par `UIScreenXamlSerializer.Serialize(UIScreenDocument)` de `CasaEngine.EditorServices`, dont la tâche 4.3 vérifie l'usage hors de l'éditeur. La première tâche vérifie, pour chaque type d'asset, qu'un chemin d'écriture existe hors de l'éditeur. S'il en manque un, la tâche passe ⚠️ et un changement CasaEngine est proposé, sans contournement.
5. **Une bibliothèque de formats sans MonoGame, `PsxFormats`** (décision de l'auteur du 2026-12-22, option (a) du blocage de la tâche 1.1).
   - Projet `custom-tools/DbzLegendsAnalyser/PsxFormats/PsxFormats.csproj`, `net9.0`, sans aucun paquet. L'espace de noms reste `PsxTools`, pour ne toucher aucun appelant des types déplacés.
   - Il reçoit `LzssDecompressor` et `BinaryReaderHelper`, déplacés tels quels, et `PsxImageDecoder` sans MonoGame : ses types (`PsxClut`, `PsxPixelMode`, `PsxImageLayout`, `PsxImageFormat`) et `DecodeToRgba`, qui rend des octets RGBA.
   - `PsxTools` référence `PsxFormats` et garde la création des textures : `PsxTextureFactory.DecodeToTexture2D` a la signature de l'ancien `PsxImageDecoder.DecodeToTexture2D` et appelle `DecodeToRgba`. Les appels des viewers sont renommés, sans autre changement.
   - Il reçoit aussi le lecteur de `TITLE.B` (`TitleBLoader`, nom proposé) : en-tête, script de chargement, groupes de sprites, palettes, et le rectangle de chaque sprite dans son atlas. `TITLE_B_View` l'appelle au lieu de son code actuel.
   - Les autres décodeurs de `PsxTools` (`TimLoader`, `StgTxDecoder`, `StgMdLoader`, `ChBinVisuals`) restent où ils sont : le convertisseur n'en a pas besoin. Les déplacer est un changement suivant.
   - Le convertisseur référence `PsxFormats`, jamais `PsxTools`, donc un seul MonoGame, celui de CasaEngine, est chargé dans son processus.
   - *Alternatives rejetées par l'auteur :* aligner `PsxTools` sur DesktopGL 3.8.5.1 seul, ou accepter la résolution actuelle.
   - Le changement se valide par le build des deux solutions et par l'affichage des viewers, identique avant et après.
6. **Constantes lues dans `TITLE.EXE`.**
   - Une table du convertisseur donne, pour chaque valeur : son nom, son adresse Ghidra, le motif attendu de l'instruction (opcode et registres masqués) et le champ immédiat à extraire.
   - L'offset dans le fichier se calcule avec l'adresse de chargement `t_addr` lue dans l'en-tête PS-X EXE, pas avec une valeur recopiée.
   - Le relevé des adresses est fait dans la session principale, avec Ghidra, en partant des annotations `GHIDRA:` de `TitleScreenTask.cs` (UpdateTitleScreen @0x80021E28). Chaque adresse est vérifiée par ReVa avant d'entrer dans la table.
7. **La cadence d'images de l'écran d'origine est mesurée, pas supposée.**
   - Elle vaut la fréquence verticale NTSC divisée par l'intervalle VSync de la boucle de l'écran titre.
   - L'intervalle se lit dans le code (l'argument du `VSync` appelé par la boucle, adresse Ghidra), puis il est confirmé dans PCSX-Redux en comptant les frames d'une durée connue.
   - La fréquence NTSC est une constante matérielle, citée avec sa source dans la doc. Le disque est SLPS, donc japonais et NTSC.
   - Tant que la mesure n'est pas faite, la tâche de la cinématique reste ⚠️.
8. **L'écran titre est un écran d'interface animé** (décision de l'auteur du 2026-12-22, option B ; remplace la traduction en cinématiques des tâches 4.1 et 4.2). Toutes les durées sont des secondes, issues des frames du jeu divisées par la cadence mesurée (décision 7) :
   - fondu d'entrée et de sortie : `fade_screen` du `.uiscreen`, dans `on_open_command` pour l'entrée ;
   - glissements : des actions `animate` de `on_open_command` (ADR-0334 de CasaEngine) sur `RenderTransform.Translation` des groupes, de la position de départ à la position finale, en `n / cadence` secondes, retardées de la durée du fondu (`delay_seconds`). Un `wait_animations` les suit : il retient la liste, et avec elle `input_commands`, jusqu'à la fin des glissements. Start n'agit donc qu'à l'état 3, comme dans le jeu (décision de l'auteur du 2026-12-23, option B) ;
   - clignotement de PRESS START : une `Sequence` imbriquée (`Opacity` à 0, attente, `Opacity` à 1, attente : caché d'abord, comme dans le jeu). L'état 3 bascule toutes les 8 frames et passe au fondu de sortie à la frame 401 : 25 cycles, soit `repeatCount` 24 (`repeatCount` compte les tours après le premier) ;
   - deux retards d'une frame sont retirés (décision de l'auteur du 2026-12-23, « OK audit »), parce qu'ils viennent seulement de l'ordre d'exécution du code (`UpdateTitleScreen @ 0x80021E28`). L'état 0 ne fait que s'initialiser : la lumière part de 0 à la frame 0 et est pleine à la frame 16, les glissements vont de la frame 16 à la frame 20, mais l'écran généré les lançait à 17. Le dernier basculement est à la frame 400, et la frame 401 ne fait que changer d'état. L'enchaînement et l'inactivité de Start pendant l'entrée ne changent pas ;
   - délai d'inactivité : la fin de l'animation, qui lance sa `completed_command` (le fondu de sortie) ; il n'y a pas de minuteur ;
   - sortie sur Start : `input_commands` lie l'entrée `start` du mapping de l'interface à la même commande de sortie. Cette entrée lit Start sur la manette et Entrée au clavier (décision de l'auteur du 2026-12-23 ; Entrée est un choix du convertisseur, pas une donnée du jeu) ;
   - l'animation du clignotement part de `on_open_command` (`play_animation`), après le `wait_animations` ;
   - la commande de sortie finit par `close_screen` : la fermeture annule l'animation du clignotement, dont la fin relancerait sinon la sortie après une sortie par Start ;
   - les `animate` et la commande de sortie s'écrivent par les types du moteur (`UIScreenActionData`) ; le document d'animation de `ui_animations` s'écrit par `UIAnimationSerializer.Serialize(UIAnimation, IReadOnlyDictionary<UIAnimation, string>)`, livré par le changement CasaEngine `add-ui-animation-document-writer`.
   - Une `Sequence` imbriquée compte pour toute sa durée depuis la correction MGUI faite dans `add-ui-screen-animations` (tâche 6.1 de ce changement).
9. **Les bandes soustractives.** D'après `docs/tasks/TITLE_EXE_STATUS.md:102-106`, les deux bandes échantillonnent le texel `0xFFFF` (bit de semi-transparence posé), que la tâche titre téléverse elle-même, avec `abr = 2` (soustraction) : ce sont les barres noires. Ce texel ne vient donc pas de `TITLE.B`. Le convertisseur génère cette petite image blanche et cite l'adresse du téléversement. Les bandes sont des `Image` du XAML en `BlendType="Subtractive"`, le mélange soustractif standard de MGUI dans CasaEngine (déjà utilisé par `Projects/PixelUiSample`). Le mode `Mode2` de la semi-transparence PSX de CasaEngine n'est pas utilisé : la règle « moteur moderne » interdit de recréer le fonctionnement PSX. L'écart visuel éventuel avec une capture de PCSX-Redux est noté, pas corrigé par une feature PSX.
10. **Le dossier de sortie par défaut est `projects/DbzLegends/`** à la racine du dépôt, ignoré par une ligne de `.gitignore`.
11. **Les sprites du titre sont entiers** (décision de l'auteur du 2026-12-23, « OK audit » ; remplace la réponse de 4.3 du même jour). La console n'affiche pas la dernière ligne ni la dernière colonne ; on les garde quand elles appartiennent au dessin. Pixels regardés, sprite par sprite :
   - fond gauche (256×240) : la colonne 255 continue l'image, dont la suite est le fond droit ; gardée. Fond droit : 65 colonnes dans le fichier, mais l'image s'arrête à la 64e ; la 65e n'existe pas, et serait hors de l'écran ;
   - logo (4 morceaux), PRESS START, moitiés droites du copyright : bord dessiné ou transparent ; gardé. Le bord droit de `title-logo-0` coupe le cercle ン, dont la suite est dans `title-logo-3` ;
   - moitiés gauches du copyright (161 de large) : la colonne 160 est opaque et blanche d'un bout à l'autre, comme toute la partie vide de l'image à partir de x 160. C'est le trait parasite ; retiré.

   Le critère automatique est simple : une dernière ligne ou colonne est retirée quand elle est opaque et d'une seule couleur sur toute sa longueur. Contrôles négatifs testés : ligne transparente, ligne à moitié vide, ligne de deux couleurs. L'ancrage ne bouge pas, et un texel fait un pixel. Seule exception : les deux moitiés gauches du copyright gardent leur largeur de 161 pixels à l'écran avec 160 texels, comme avant, parce que les moitiés droites commencent à x 161 et qu'un trou d'un pixel couperait 社. Captures avant et après regardées dans CasaEngine.Launcher : ni trait, ni trou, dessins au même endroit.

## Risks / Trade-offs

- [DbzLegendsAnalyser passe à une version plus récente de MGUI et peut ne plus compiler ou s'afficher différemment] → la tâche du sous-module construit l'analyseur, le lance, et vérifie à l'écran les viewers utilisés. Une adaptation qui dépasse quelques lignes passe en ⚠️ avec la question.
- [MonoGame en plusieurs variantes dans un même processus : `PsxTools` référence DesktopGL et WindowsDX 3.8.*, et CasaEngine épingle DesktopGL 3.8.5.1] → conflit mesuré à la tâche 1.1 ; résolu par la décision 5 : le convertisseur ne référence que `PsxFormats`, sans MonoGame.
- [Le moteur n'écrit un PNG qu'à partir d'une texture de la carte graphique (`SaveAsPng`)] → le convertisseur encode ses PNG lui-même, avec `ZLibStream` de .NET et un CRC-32 écrit à la main, sans nouvelle dépendance ni `GraphicsDevice`.
- [Une constante peut être écrite en deux instructions (`lui` et `ori`) ou calculée] → la table accepte un motif sur plusieurs instructions. Une valeur calculée à l'exécution ne se lit pas : elle est signalée et passe en question.
- [L'écart entre 59.94 Hz et une cadence d'affichage différente sur PC] → aucun : CasaEngine avance par le temps, et le projet reproduit la durée et non le nombre d'images.
- [Un chemin d'écriture d'asset peut n'exister que dans l'éditeur] → décision 4 : ⚠️ et changement CasaEngine, sans contournement.
- [Le placement d'une `Image` MGUI ne suit pas forcément l'origine d'un `.sprite`] → la tâche 4.3 vérifie si MGUI applique l'origine du sprite. Sinon, la position XAML se calcule depuis le coin haut-gauche (`(localX − 128, localY − 128)` depuis l'origine du groupe, tâche 2.2), sans feature ajoutée au moteur.
- [La mise à l'échelle de l'interface diffère de celle d'un monde] → la comparaison avec PCSX-Redux est refaite à la tâche 4.3.

## Migration Plan

Pas de migration. Pour revenir en arrière : annuler les commits du changement et retirer le sous-module (`git submodule deinit`, puis `git rm`). Le projet généré, ignoré par git, se supprime simplement.

## Open Questions

- Le nom définitif du projet (`DbzLegendsConverter`) et celui du lecteur (`TitleBLoader`) peuvent changer en revue sans toucher à la spec.
