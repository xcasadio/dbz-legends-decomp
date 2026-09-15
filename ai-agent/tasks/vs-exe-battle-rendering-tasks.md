# Plan agent IA — VS.EXE : écran de combat vide (décor, interface, combattants)

Plan d'exécution du chantier ouvert par le diagnostic du 2026-09-15. Ce diagnostic a été fait avec une sonde qui lance le portage sans fenêtre, par réflexion, et avec PCSX-Redux dans les états 3 (intro) et 7 (combat) ; ses résultats sont repris dans « État vérifié du dépôt ».
Les décisions D1 → D4 ci-dessous ont été arbitrées avec l'auteur (2026-09-08 et 2026-09-15) : **ce plan les applique, il ne les rediscute pas**.

Ce fichier doit être mis à jour pendant le travail : l'icône au début de chaque tâche indique son statut courant.

> **Quand écrire un plan** : dès que le travail demande plus d'un commit. En dessous, exécution directe avec le rapport de fin de tâche.
> **Avant d'écrire le plan** : poser toutes les questions en une seule fois ; ne rien inventer, ne rien supposer.
> **Après approbation** : exécution autonome, tâche par tâche ; arrêt uniquement sur ⚠️ Blocked.

## Objectif

Rendre l'écran de combat de VS.EXE conforme à la console. Les défauts sont corrigés dans l'ordre où ils masquent l'image :
1. le décor : sol, montagnes et nuages ;
2. la jauge POWER BALANCE et l'aura ;
3. l'interface par créneau : portraits, barres de vie et compteur ;
4. les corps des combattants, qui dépendent de la VM de flux d'animation.

Chaque correction se prouve par une image VRAM et un parcours de la table d'ordre, produits par le banc `--diag-vs` et comparés à PCSX-Redux au même moment. La caméra n'est pas en cause et n'est pas modifiée.

## État vérifié du dépôt (2026-09-15)

- **Arbre de travail.** Branche `analysis/vs-exe-ghidra` à `79a3870`. Fichiers non suivis : `.serena/`, `ghidra/dbz-legends.rep/idata/00/~00000006.db/changeB.grf` et `snapshotB.grf` (`git status --short`), à ne jamais indexer.
- **Caméra conforme.** Pendant l'intro, la sonde et PCSX-Redux (état 3) donnent :
  - la même translation (0, 325, 1702), le même décalage d'écran (160, 239) et H = 512 ;
  - `DAT_1f800128` = 0x450 dans le portage, 0x451 sur la console.
  - Des deux côtés, la matrice que lit la tâche du sol à son entrée est la matrice caméra. Côté console, elle est lue sur la pile à sp+0x30, après `ReadRotMatrix`, avec un point d'arrêt en 0x80051784.
- **Décor.** `VS_EXE_exe.cs:99-105` appelle `StageBackdrop.EnsureRegions()` (`StageBackdrop.cs:46`, corps vide). Cet appel doit enregistrer les régions de `StageBackdrop.cs:68` (0x800B7210) et `:180` (0x800B7484). Mais la classe n'a pas de constructeur statique explicite, donc l'appel n'exécute pas ses initialiseurs de champs.
  - Mesure : les deux régions s'enregistrent après les écritures de `FUN_800414ec`. Les 529 cases de la grille ont leurs sommets, code, tpage et clut à 0. Le drapeau 0x800B7216 reste à 0, donc la bande de montagnes ne se dessine jamais.
  - Si l'initialiseur est forcé avant `start()`, la case 0 prend les valeurs de la console : v3 = (0x100, 0, 0x100), code 0x2E, tpage 0x000B, clut 0x7880. Environ 150 cases sont alors chaînées, et l'image montre ciel, nuages, montagnes et sol.
- **Autres classes à région.** 15 classes de `VS_EXE/` déclarent un champ `RamRegion` sans constructeur statique explicite (`rg`) : AnimCmdAppearance, AnimCmdControl, AnimVmInterpreter, AnimVm, SceneTransition, Roster, MemoryCard, FighterCombat, SoundDriver, VS_EXE_exe, StageBackdrop, BattleScene, BattleCamera, CharacterPrimitives, BattleManager. Seule StageBackdrop est prouvée cassée.
- **Base de la table d'ordre.** `main` garde l'adresse dans le champ `VS_EXE_exe.DAT_8008d420` (`VS_EXE_exe.cs:134`, `internal`, écrit en `:412`).
  - Sept sites la relisent par `PsxRam.ReadI32(0x8008D420)`, qui répond 0 : `AnimCmdAppearance.cs:256`, `BattleManager.cs:2897`, `BattleManager.cs:4792-4795`, `MemoryCard.cs:1521`, `MemoryCard.cs:1836`, `SceneGeometry.cs:1739`.
  - Si la sonde recopie la valeur en RAM, les 4 quads de la jauge (ctx+0x2F84) sont dessinés.
- **Interface par créneau.** `BattleManager.cs:2895-2923` chaîne 5 paquets par créneau ; la sonde trouve 60 nœuds de longueur 0 hors de la table.
  - Leur constructeur est BLOCKED : c'est la fin de `FUN_800594b4`, de 0x80059640 à 0x80059E8C (`BattleManager.cs:5017-5033`, `:5231`, `:5238`).
  - Le bloc interne de `FUN_8005a104` est BLOCKED lui aussi (`BattleManager.cs:5402-5425`, `:5436`) : six POLY_FT4 par créneau, ancrés sur `DAT_80084578`, `DAT_8008457a` et `DAT_800845d0`, trois tables que le portage ne déclare pas.
- **Aura.** `SceneGeometry.cs:1739-1743` chaîne l'aura, par PsxRam, dans des paquets de `FighterSetup.DAT_8008da48`. Ce tableau est un `byte[]` simple, et son commentaire affirme que rien n'y fait d'AddPrim (`FighterSetup.cs:51-55`).
  - Sonde avec 0x8008D420 recopié en RAM : `RasterizeOrderingTable` s'arrête sur le lien 0x093F50, au seau 0x73E, et perd tout ce qui suit, jauge comprise. L'adresse 0x80093F50 vaut `DAT_8008da48` + 0x6508 et contient un POLY_GT4 (code 0x3E).
  - Si ce tableau est déclaré en `RamRegion`, le parcours va jusqu'au terminateur et atteint 48 primitives d'aura (tpage 0x00AE).
  - Le test de profondeur de l'aura lit `TITLE_EXE.GteScratch.DAT_1f800128` (`SceneGeometry.cs:1732`).
- **Corps des combattants.** `DrawFighterSprite` dessine `*(fighter+0x98)` (`FighterMotion.cs:133-134`).
  - Dans Ghidra, `AnimStreamOp_SelectSpriteFrame` (0x800554E8) écrit le champ [6] du bloc de sa liaison. La liaison 3 pointe sur `fighter+0x80`, donc ce champ est +0x98. `FUN_80055c6c` écrit aussi +0x98, mais seule la VM l'atteint.
  - `DispatchHitStreamRecord` est vide (`FighterCombat.cs:1654-1660`).
  - En combat, la sonde lit +0x98 = 0 pour les créneaux 0 et 6 ; la console (état 7) y a 0x801207A8 et 0x80129EA8.
  - Pendant l'intro, avant Start, la console n'affiche aucun combattant non plus (état 3).
- **VM de flux.** La table 0x80083C10 compte 26 entrées : 20 `AnimStreamOp_*`, soit 8 588 octets, et 6 natives (lecture PCSX-Redux ; noms et tailles donnés par Ghidra). Le commentaire `FighterCombat.cs:1574-1579` en annonce 16.
  - Natives portées : `FUN_80055c6c` (`FighterCombat.cs:1725`), `FUN_80055dc0` (`FighterCombat.cs:1796`), `FUN_80055dfc` (`SceneTransition.cs:1309`).
  - Natives sans corps : `SpawnAttackEventFromStream` 0x800432B0 (744 octets), `SpawnFighterAfterimage` 0x80026784 (260), `SnapAttackEventToAttacker` 0x80043284 (44).
- **Banc.** `--diag-vs` (`Validation/VsBootDiagnostic.cs`) ne produit ni image VRAM ni parcours de la table d'ordre ; `Validation/SelectIntroDiagnostic.cs:346` a un `DumpBmp` privé. La recette est `custom-tools/scripts/vs_acceptance.sh`.

## Décisions verrouillées

| Réf | Décision |
|---|---|
| D1 | Le chantier se fait sur la branche `analysis/vs-exe-ghidra` (auteur, 2026-09-15). |
| D2 | Travail par très petits lots, un commit à chaque lot (auteur, 2026-09-15). |
| D3 | Renommer dans Ghidra et dans le C# quand la preuve est certaine. Modifier Ghidra lui-même : `docs/types/DbzLegendsTypes.h` n'en est que le miroir, et les types vont dans l'archive `DbzLegendsTypes` (auteur, 2026-09-08). |
| D4 | Analyser les structures avant de translittérer les fonctions qui les prennent (auteur, 2026-09-08). |
| D5 | Analyser `FUN_800438c0` (structures, bons types, bons noms) avant de la translittérer, puis vérifier si cela change d'autres signatures et chercher d'autres structures. Sa translittération n'est pas planifiée pour l'instant (auteur, 2026-09-15). |
| D6 | Les nœuds de collision (auteur, 2026-09-15).<br>• Un seul type : `HitboxNode` de l'archive, porté à 0x3C, remplace `ParticleData`, `EntityNode`, `ListHead`, `ProximityNode` et `ProximityList`.<br>• `DAT_80083c78` est un `HitboxNode[2]`.<br>• La réconciliation s'applique à VS.EXE et à GAME.EXE, `EntityData` compris (le nœud y est à +0xE8), et l'auteur synchronise l'archive.<br>• Les quatre types de T5.6a sont dans l'archive, et les fonctions du décor sont créées.<br>• Restent : typer le décor ; retyper les champs de `FighterRecord` en `HitboxNode *` et `CollisionHull *` ; typer les globaux restants à la translittération.<br>• Translittérer `FUN_800438c0` en lots de 1 500 octets au plus, et aligner le C# sur les noms et signatures posés dans Ghidra. |
| D7 | Les « particules » de GAME.EXE sont des objets de décor : leurs types, fonctions et globaux prennent le nom StageProp dans VS.EXE et GAME.EXE (`StagePropPlacement`, `StagePropList`, `StagePropBreakEffect`, `g_stagePropNodes`, `SetupStageProps`, `UpdateStageProps`, `CreateStagePropBreakEffect`, `UpdateStagePropBreakEffect`) (auteur, 2026-09-15). |

Arbitrages de l'agent, à valider par l'auteur :

| Réf | Point |
|---|---|
| P1 | Ordre : banc, décor, région des combattants, base de la table d'ordre, aura, interface, VM de flux. La région des combattants passe avant la base de la table d'ordre : dans l'ordre inverse, le parcours casserait en combat et la jauge disparaîtrait. |
| P2 | Pour armer une région, déclarer un constructeur statique explicite dans la classe, dont l'initialisation a lieu à un moment précis. Pas d'accès factice à un champ, pas de `RunClassConstructor`. |
| P3 | Parmi les 14 autres classes à région, ne corriger que celles qu'une mesure prouve cassées. La mesure : lancer le banc sans puis avec les initialiseurs forcés, et comparer le contenu des régions. |
| P4 | Pour `DAT_8008d420`, les lecteurs utilisent le champ C#, qui reste le seul stockage de cette adresse. `main` n'écrit pas en plus la RAM PSX. |
| P5 | `FighterSetup.Resolve` reste dans la chaîne de `VS_EXE_exe.ResolveAddress`. Une écriture qui arrive avant l'initialiseur de la classe le déclenche par cette voie et tombe dans le même tampon. |
| P6 | Pour le banc, `DumpBmp` quitte `SelectIntroDiagnostic.cs` pour un utilitaire partagé de `Validation/`, plutôt qu'une seconde copie. |
| P7 | Un lot de translittération fait 1 500 octets de code au plus, sauf une boucle indivisible (T4.2). |
| P8 | Une tâche passe ✅ quand l'image VRAM du banc, prise à une image fixe, correspond à la capture PCSX-Redux du même moment : état 3 pour l'intro, état 7 pour le combat. La vérification dans la fenêtre du jeu, par l'auteur, ferme le chantier (T6.1). |
| P9 | Les 20 gestionnaires de la VM de flux vivent dans un nouveau fichier `VS_EXE/AnimStreamOps.cs` ; le répartiteur reste à côté de `FUN_800539d0`, renommé `StepAnimStream` (nom Ghidra). |
| P10 | `FUN_800438c0` est translittérée dans `VS_EXE/FighterCombat.cs`, à côté de `FUN_80045998`, `FUN_80045a38` et `FUN_80045814`, en `internal`, car `AnimCmd_AttSet` et les deux tests de coup l'appellent depuis d'autres fichiers. Le bouchon de `AnimCmdEffects.cs` disparaît au premier lot. |

## Règles d'exécution pour l'agent

- **Branche `analysis/vs-exe-ghidra`** (D1). Ne jamais committer sur `main`. Lancer les commits depuis la racine du dépôt.
- **Une seule tâche à la fois.**
  - Avant de commencer une tâche, remplacer son icône `⏳` par `🚧`.
  - À la fin, lancer la validation indiquée, remplacer l'icône par `✅`, `🧪` ou `⚠️`, et ajouter une courte note de validation sous la tâche.
  - Puis **créer un commit dédié**, qui inclut la mise à jour de ce fichier.
- **Un commit par tâche**, atomique et compilable, message en anglais au format `type(area): summary`. Le message suggéré est donné dans chaque tâche.
- **Ne jamais pousser.** Le merge sur `main` reste une décision humaine.
- **Ne rien inventer.**
  - Un décalage se confirme sur l'instruction. Un nombre d'arguments se lit sur les octets de l'appelant, slot de délai compris.
  - Une valeur attendue se lit dans PCSX-Redux ou dans Ghidra.
  - Sinon : passer la tâche en ⚠️ Blocked, écrire la question dans « Points ouverts », et **s'arrêter**.
- **Build obligatoire** dès que du C# est touché :
  - `dotnet build custom-tools/DbzLegendsAnalyser/DbzLegendsRemaster/DbzLegendsRemaster.csproj` sans erreur ;
  - puis `bash custom-tools/scripts/vs_acceptance.sh` : benches, vérificateurs et témoins.
  - Si le build est impossible, la tâche reste 🧪 avec la raison écrite.
- **Sous-module.** `custom-tools/PsxSdkMonogame` n'est pas modifié par ce plan. Si une tâche en a besoin, elle passe en ⚠️ Blocked.
- **Ne jamais laisser une tâche en 🚧** à la fin d'une session.
- **Ne jamais indexer** `ghidra/` ni `.serena/` : `git add` fichier par fichier, jamais `git add -A` ni `git add .`.
- **Langue** : ce plan en français ; code, commentaires, messages de commit et docs de `docs/` en anglais.

## Légende des statuts

- ⏳ Todo : pas encore commencé.
- 🚧 In progress : en cours de modification locale.
- 🧪 Needs testing : code écrit, validation incomplète ou en attente.
- ✅ Done : code validé, build/tests OK, commit effectué.
- ⚠️ Blocked : bloqué par une erreur non résolue ou une décision manquante.

## Validation globale

- `dotnet build custom-tools/DbzLegendsAnalyser/DbzLegendsRemaster/DbzLegendsRemaster.csproj` : 0 erreur.
- `bash custom-tools/scripts/vs_acceptance.sh` : benches, vérificateurs et témoins tenus, ou témoins mis à jour avec leur raison.
- `--diag-vs` avec Start :
  - à l'intro, l'image montre décor, jauge, portraits et barres de vie ;
  - en combat, les corps des combattants ;
  - le parcours de la table d'ordre va jusqu'au terminateur, sans aucun nœud de longueur 0 hors de la table.
- Vérification manuelle par l'auteur : lancer TITLE → SELECT → VS dans la fenêtre du jeu, puis comparer l'intro à l'état 3 de PCSX-Redux et le combat à l'état 7.

---

## Phase 0 — Plan

### ✅ T0.1 — Écrire le plan et l'index

- Objectif : ce fichier et sa ligne dans `ai-agent/README.md`.
- Fichiers : `ai-agent/tasks/vs-exe-battle-rendering-tasks.md`, `ai-agent/README.md`.
- Étapes :
  1. Écrire le plan à partir du diagnostic du 2026-09-15, selon `ai-agent/plan-template.md`.
  2. Ajouter le plan à l'index.
- Validation : les deux fichiers existent ; aucune modification hors de `ai-agent/`.
- Commit : `docs(ai-agent): plan the VS.EXE battle screen rendering fixes`
- Note de validation : plan et ligne d'index écrits ; rien d'autre modifié.

---

## Phase 1 — Mesurer

### ✅ T1.1 — Image VRAM et parcours de la table d'ordre dans `--diag-vs`

- Objectif : pouvoir prouver chaque correction par une image et par des comptes reproductibles.
- Fichiers : `Validation/VsBootDiagnostic.cs`, `Validation/SelectIntroDiagnostic.cs`, un nouvel utilitaire de `Validation/` (P6).
- Étapes :
  1. Déplacer `DumpBmp` dans l'utilitaire partagé ; `SelectIntroDiagnostic` l'appelle depuis cet utilitaire.
  2. Avec `DBZ_VRAM_DUMP=<images>`, écrire les deux tampons de dessin (320×480) aux images demandées.
  3. Envelopper `LibGpu.DrawOTagIntHandler`. Le rapport donne les primitives visitées par plage d'adresses, les nœuds de longueur 0 hors de la table, et le premier lien non résolu avec son seau. La rastérisation reste inchangée.
  4. Afficher, en fin de course, le champ +0x98 des combattants actifs.
- Validation :
  - build 0 erreur ;
  - `--diag-vs 900` avec Start à l'image 300 donne l'état de référence avant correction, relevé dans la note ;
  - la recette est inchangée (`--diag-select 400` = 49396).
- Commit : `test(vs): dump VRAM and walk the ordering table from --diag-vs`
- Note de validation :
  - **Code.** `DumpBmp` est devenu `Validation/VramBmp.cs`, appelé par `SelectIntroDiagnostic`. `--diag-vs` gère `DBZ_VRAM_DUMP` (fichiers `vs_vram_f<frame>.bmp`, ajoutés au `.gitignore`), parcourt la table à chaque DrawOTag par le gestionnaire installable, puis rastérise comme avant, et affiche +0x98 des créneaux occupés.
  - **Build et recette.** Build 0 erreur. `vs_acceptance.sh` : benches 14/14, vérificateurs 5/5, `--diag-select 400` = 49396, témoins `--diag-vs` inchangés (phases 2..9 = 1200, sprites 15120/7198).
  - **État de référence avant correction.** `--diag-vs 900`, Start à l'image 300, poignée de main par défaut :
    - image 240 : 0 primitive ;
    - images 600 et 897 : 43 primitives, toutes dans le tas mémoire, image VRAM vide ;
    - aucun lien coupé ;
    - +0x98 à 0 pour les créneaux 0, 1, 2, 6, 7 et 8.

---

## Phase 2 — Décor

### ✅ T2.1 — Armer les régions de StageBackdrop avant l'écriture de la grille

- Objectif : sol, bande de montagnes et nuages dessinés dès l'intro.
- Fichiers : `VS_EXE/StageBackdrop.cs`, `VS_EXE/VS_EXE_exe.cs` (commentaire d'`ArmRegions`).
- Étapes :
  1. Déclarer un constructeur statique explicite dans `StageBackdrop` (P2), avec sa justification.
  2. Corriger les commentaires d'`EnsureRegions` et d'`ArmRegions`, qui promettaient déjà cet effet.
- Validation :
  - banc sans Start, image 240 : ciel, nuages, montagnes et sol ;
  - case 0 de la grille : code 0x2E, tpage 0x000B, clut 0x7880 ;
  - environ 150 cases et les 8 quads de la bande sont chaînés au seau 0x78 ;
  - recette.
- Commit : `fix(vs): arm the stage backdrop regions before the grid is seeded`
- Note de validation :
  - **Code.** `static StageBackdrop() { }` est déclaré, et les commentaires d'`EnsureRegions` et d'`ArmRegions` sont corrigés. Le second dit maintenant qu'une classe à région atteinte par tâche a besoin de ce constructeur. L'initialiseur de `VS_EXE_exe` tourne avant que `FUN_800414ec` n'écrive `DAT_8008d394` (`VS_EXE_exe.cs:1178`), donc avant la boucle de la grille.
  - **Build et banc.** Build 0 erreur. `--diag-vs 300` sans Start, `DBZ_VRAM_DUMP=240` : la table d'ordre contient 139 primitives (131 en 0x800Bxxxx et 8 en 0x800Cxxxx, la queue de la grille), sans lien coupé ; l'image montre ciel, nuages, montagnes et sol.
  - **Grille.** La sonde du diagnostic, sans rien forcer, lit la case 0 : v3 = (0x100, 0, 0x100), code 0x2E, tpage 0x000B, clut 0x7880, et le drapeau 0x800B7216 vaut 1. Ce sont les valeurs lues sur la console.
  - **Recette.** `vs_acceptance.sh` : 14/14, 5/5, 49396, témoins `--diag-vs` inchangés.

### ✅ T2.2 — Les 14 autres classes à région

- Objectif : savoir quelles autres classes perdent des écritures, et corriger celles-là (P3).
- Fichiers : les classes prouvées cassées ; `Validation/VsBootDiagnostic.cs` si le mode de comparaison y est ajouté.
- Étapes :
  1. Lancer le banc deux fois, d'abord sans initialiseurs forcés, puis avec les initialiseurs de toutes les classes à région forcés avant `start()`. Comparer le contenu de chaque région en fin de course.
  2. Corriger comme en T2.1 chaque classe dont la région diffère entre les deux courses.
- Validation : plus aucune région ne diffère entre les deux courses ; recette.
- Commit : `fix(vs): arm every VS.EXE region before its first write` (ou `test(vs): compare region contents with forced type initializers` si aucune classe n'est cassée)
- Note de validation :
  - **Mesure**, faite avec la sonde du diagnostic, sans modifier le banc. Scénario : 1 300 yields, Start au yield 300. Dans l'ordre :
    - empreintes FNV de chaque région à 7 instants, avec et sans les 50 initialiseurs de `VS_EXE` forcés ; deux courses normales donnent des empreintes identiques, donc le démarrage est déterministe ;
    - détecteur d'accès précoces, qui enveloppe le résolveur de PsxRam et relève la pile d'appel du premier accès. Témoin négatif, initialiseurs forcés : aucun accès.
  - **Deux pertes prouvées, corrigées.**
    - `EffectSystem.FUN_80042054(8, 0)`, appelée par `main` au démarrage, écrit 0xFFFF et 0x1111 dans sa pile 0x807FFD60 avant que la région n'existe. Les écritures sont perdues et le `LoadImage` qui suit ne lit rien. Correction : constructeur statique explicite dans `EffectSystem`.
    - Le quad de fondu 0x800C3BFC est écrit par ce même appel, mais sa région appartient à `SceneTransition`, que le combat n'initialise jamais. Les écritures partent dans l'image, que l'`AddPrim` de `FUN_800411b4` ne peut pas atteindre. Correction : `SceneTransition.EnsureRegions()` et un constructeur statique, appelés depuis `ArmRegions`. Le commentaire d'`EffectSystem` qui affirmait qu'aucune région ne couvrait ce quad est corrigé.
  - **Collision corrigée dans la foulée.** `EffectSystem` et `SceneTransition` partageaient la base synthétique 0x807FFD60, et `FUN_800297b0` écrit son propre tableau puis le relit par adresse ; armer les deux classes au démarrage rendait la collision systématique. La pile d'`EffectSystem` passe à 0x807FFD50, qu'aucun autre code n'utilise (`rg`).
  - **Après correction.** Plus aucun accès précoce sur ces régions. Le quad de fondu et les deux piles ont les mêmes empreintes en course normale et en course forcée (yields 30, 300 et 1 200).
  - **Restent, sans perte.**
    - Les lectures anticipées de `CharacterPrimitives` sont servies par l'image, qui contient les mêmes octets.
    - Le chevauchement de régions `MemoryCard`/`BattleManager` (O4) n'est pas atteint pendant le combat.
    - Deux lectures viennent de la sonde elle-même.
    - Limite de la mesure : les accès qui passent directement par `LibGpu.RamResolve` ne sont pas vus.
  - **Banc** (`--diag-vs 900`, Start à 300) :
    - image 240 inchangée ; image 600 : le décor en combat ;
    - 182 primitives, parcours complet ;
    - +0x98 toujours à 0, jusqu'à T5.1.
  - **Recette.** Build 0 erreur ; 14/14, 5/5, 49396, témoins inchangés.
  - **Commit** : `fix(vs): arm the fade quad and effect frame regions before main's boot writes`.

---

## Phase 3 — Jauge et aura

### ✅ T3.1 — Déclarer les fiches combattants comme région

- Objectif : que le rastériseur résolve les primitives chaînées dans `FighterSetup.DAT_8008da48`.
- Fichiers : `VS_EXE/FighterSetup.cs`.
- Étapes :
  1. Déclarer `DAT_8008da48` par `RamRegion(0x8008DA48, 0xB610)`, et corriger le commentaire réfuté (`FighterSetup.cs:51-52`).
  2. Garder `FighterSetup.Resolve` dans la chaîne (P5).
- Validation :
  - `python custom-tools/scripts/check_duplicate_symbols.py` : aucun stockage contenu dans la nouvelle région ;
  - comptes du banc inchangés ;
  - recette.
- Commit : `fix(vs): declare the fighter slots as a RamRegion so their primitives resolve`
- Note de validation :
  - **Code.**
    - `DAT_8008da48` est déclaré par `LibGpu.RamRegion(0x8008DA48, 0xB610)`, avec un constructeur statique explicite (P2).
    - Le commentaire réfuté est remplacé par la mesure du lien 0x093F50.
    - `FighterSetup.Resolve` reste dans la chaîne (P5), et son commentaire explique pourquoi.
    - Le paragraphe d'en-tête « WIRING GAP », devenu faux, est corrigé.
  - **Doublons.** `check_duplicate_symbols.py` : 0 stockage contenu dans une région. Ses deux angles morts préexistants (`TITLE_EXE/LoadingScreen.cs`, `VS_EXE/SoundDriver.cs`) ne touchent pas ce bloc.
  - **Parcours avec aura.** La sonde a recopié la base de la table d'ordre en RAM et la profondeur d'aura, comme le feront T3.2 et T3.3. Start au yield 600, rien d'enregistré à la main. À l'image 360, le parcours atteint le terminateur et les 48 primitives d'aura : 38 POLY_GT4 (code 0x3E) et 10 POLY_GT3 (code 0x36), tpage 0x00AE.
  - **Build et banc.** Build 0 erreur. `--diag-vs 900` : 182 primitives à l'image 897, parcours complet ; comptes inchangés.
  - **Recette.** 14/14, 5/5, 49396, témoins inchangés.

### ✅ T3.2 — Lire la base de la table d'ordre dans le champ de main

- Objectif : ranger dans la vraie table la jauge POWER BALANCE, les quads par créneau, `pri_set` et l'écran de carte mémoire.
- Fichiers : `VS_EXE/AnimCmdAppearance.cs`, `VS_EXE/BattleManager.cs`, `VS_EXE/MemoryCard.cs`, `VS_EXE/SceneGeometry.cs`.
- Étapes :
  1. Remplacer les sept lectures `PsxRam.ReadI32(0x8008D420)` par `VS_EXE_exe.DAT_8008d420` (P4), et retirer les constantes devenues inutiles.
  2. Mettre à jour les commentaires qui décrivent cette lecture à 0 (`BattleManager.cs:2884-2886`, `:4543-4547`, `MemoryCard.cs:190-198`).
- Validation :
  - banc sans Start, image 240 : la jauge est dessinée ;
  - banc avec Start, en combat : le parcours va jusqu'au terminateur, avec l'aura (tpage 0x00AE) et la jauge ;
  - recette.
- Commit : `fix(vs): read the ordering-table base from main's own global`
- Note de validation :
  - **Code.** Les sept lectures lisent maintenant `VS_EXE_exe.DAT_8008d420`. Les trois constantes de classe (`AnimCmdAppearance`, `MemoryCard`, `SceneGeometry`) et les deux constantes locales de `BattleManager` sont supprimées, avec leurs commentaires PARTIAL et REPORTED. Les commentaires de `BattleManager` et les en-têtes de `MemoryCard` et `SceneGeometry` sont mis à jour. `rg` ne trouve plus aucune lecture de 0x8008D420.
  - **Banc sans Start, image 240.** 143 primitives : les 4 quads de la jauge dans le tas et 139 primitives de décor. Parcours complet. 60 nœuds de longueur 0 restent hors table : ce sont les paquets par créneau que T4.2 construira. L'image montre la jauge POWER BALANCE sur le décor.
  - **Banc avec Start à l'image 300.**
    - Image 597 : 234 primitives, dont 48 d'aura (0x8009xxxx).
    - Image 897 : 362 primitives (0x0001xxxx : 47, 0x8008xxxx : 35, 0x8009xxxx : 141, décor : 139).
    - Parcours complet. L'image 600 montre la jauge et une aura. +0x98 reste à 0 (T5.1).
  - **Recette.** Build 0 erreur ; 14/14, 5/5, 49396, témoins inchangés.

### ✅ T3.3 — Test de profondeur de l'aura sur la copie VS.EXE

- Objectif : supprimer la lecture de `TITLE_EXE.GteScratch.DAT_1f800128` depuis VS.EXE.
- Fichiers : `VS_EXE/SceneGeometry.cs`.
- Étapes :
  1. Vérifier dans Ghidra que le test lit l'adresse 0x1F800128.
  2. Lire `VS_EXE_exe.DAT_1f800128`, la valeur que `FUN_800411b4` calcule à chaque image.
- Validation :
  - `rg "TITLE_EXE\." custom-tools/DbzLegendsAnalyser/DbzLegendsRemaster/VS_EXE` ne trouve plus que des commentaires ;
  - le nombre de primitives d'aura en combat est relevé dans la note ;
  - recette.
- Commit : `fix(vs): gate the fighter aura on VS.EXE's own depth offset`
- Note de validation :
  - **Ghidra et image.** `RenderFighterAuraPass` (0x80033C64) teste `DAT_1f800128 < 0x800 - lVar3`. Instructions : `lui $v1,0x1f80` en 0x80033EC8, puis `lw $v1,0x128($v1)` en 0x80033ECC.
  - **Code.**
    - `SceneGeometry` lit maintenant `VS_EXE_exe.DAT_1f800128`.
    - Le commentaire qui justifiait la copie de TITLE, en la disant seule déclaration du mot, est remplacé.
    - Le commentaire de `VS_EXE_exe.DAT_1f800128`, qui disait que personne ne le relisait, liste maintenant ses lecteurs.
  - **`rg "TITLE_EXE\."` dans VS_EXE.** Il ne reste que des commentaires : `PrimitivePools.cs:27`, `TaskSystem.cs:15`, `:30` et `:65`.
  - **Banc.** Primitives d'aura inchangées par rapport à T3.2 : 48 à l'image 597, 35 + 141 à l'image 897. Le banc démarre directement dans VS.EXE, donc la copie de TITLE y valait 0. Dans la fenêtre du jeu, elle contenait la dernière valeur calculée par TITLE.EXE.
  - **Recette.** Build 0 erreur ; 14/14, 5/5, 49396, témoins inchangés.

---

## Phase 4 — Interface par créneau

### ✅ T4.1 — Typer les quads d'interface de FUN_800594b4 dans Ghidra

- Objectif : une décompilation lisible des écritures de 0x80059640 à 0x80059E8C (D4).
- Sources : Ghidra `/VS.EXE` (`FUN_800594b4`, 2 528 octets). Fichiers : `docs/types/DbzLegendsTypes.h` si un type change.
- Étapes :
  1. Retyper en `POLY_FT4 *` les pointeurs que le décompilateur montre en `char *` ou `undefined2 *`, puis vérifier chaque décalage sur les instructions.
  2. Nommer `DAT_80083e30`, `DAT_80083e40` et `DAT_80084220` si leur rôle est prouvé, et la fonction si le sien l'est.
- Validation : la décompilation se lit en `p->champ` ; décalages confirmés sur l'image ; aucun C# touché.
- Commit : `feat(vs): type the per-slot HUD quads in FUN_800594b4`
- Note de validation :
  - **Types créés ou modifiés dans Ghidra**, catégorie `/` comme `BattleContext`. Ils sont à déplacer dans l'archive par l'auteur, comme en O1 du plan d'analyse.
    - `SlotHudRecord`, 0x1C0 octets : un en-tête de 0x30 octets qui ne déclare que les demi-mots dont un accès est lu, puis `POLY_FT4 quad[10]`.
    - `BattleContext.slotDisplay` devient `SlotHudRecord[12]`, de 0x20 à 0x1520.
    - `POLY_FT4 quad_2dcc[11]` couvre 0x2DCC..0x2F83. Il remplace `pad_2dcc` et les seize demi-mots `field_2f3c`..`field_2f7e`, qui sont les x/y des paquets 9 et 10 (0x2F34 et 0x2F5C). Le tableau finit à 0x2F84, où commencent les quatre quads d'`InitCentralGaugeBar`.
    - Taille totale inchangée, 0x3034 (`get-structure-info`). Miroir `DbzLegendsTypes.h` mis à jour.
  - **Prototype.** `void FUN_800594b4(BattleContext *ctx)` : `FUN_80055ee0` passe en a0 le contexte de la tâche (0x80055F00), la valeur même qu'il range dans `DAT_8008d320` (0x80055F04). La variable locale `local_38` est typée `SlotHudRecord *`.
  - **Table 0x80084220** typée `byte[18]` : neuf paires u/v, avec pour seul lecteur `FUN_800594b4` (0x80059D58..0x80059D8C). Le faux symbole de chaîne `s_H_HPH_HpHpH0XPH_X_80084221` disparaît.
  - **Lecture de la décompilation.**
    - Se lisent maintenant en champs : les paquets (`local_38->quad`, `pPVar14[2].r0`..`v3`), `ctx->quad_2dcc`, `ctx->slotRecord[i].status` et `ctx->field_2dc4 = 1`.
    - Restent bruts : les écritures faites par le registre curseur s3 et les curseurs de boucle. Le décompilateur ne sait pas exprimer un pointeur au milieu d'un enregistrement ; il imprime s3 comme `&ctx->slotDisplay[0].quad[1].v3`, soit l'enregistrement + 0x7D, ce qui confirme la carte. Ces décalages ont été relevés instruction par instruction (0x800597C4..0x80059E5C) et servent de source à T4.2.
  - **Aucun nom posé.**
    - `DAT_80083e30` et `DAT_80083e40` n'alimentent que les champs +0x18..+0x22, dont le sens n'est pas prouvé.
    - La table 0x80084220 est prouvée comme origines u/v de `quad_2dcc[0..8]`, mais un nom ne ferait que répéter le champ.
    - La fonction mêle plusieurs rôles : semis du roster, curseurs, copie des drapeaux, quads.
  - **C#.** Aucun fichier touché.

### ✅ T4.2 — Construire les portraits et les barres de vie

- Objectif : construire les paquets par créneau que `RunBattleManagerFrame` chaîne déjà, 5 par créneau.
- Fichiers : `VS_EXE/BattleManager.cs`.
- Étapes :
  1. Translittérer 0x80059640..0x80059CE8 (1 704 octets, une boucle, P7) dans `FUN_800594b4`.
  2. Retirer le BLOCKED correspondant.
- Validation :
  - banc : plus de nœud de longueur 0 hors de la table ;
  - image de l'intro : portraits et barres de vie aux positions de la capture PCSX-Redux (état 3) ;
  - recette.
- Commit : `feat(vs): build the per-slot portrait and life-bar quads`
- Note de validation :
  - **Plage réelle : 0x80059808..0x80059CEC.** Le 0x80059640 de l'étape venait de l'ancien commentaire BLOCKED, mais la boucle des triplets qui s'y trouve était déjà portée. À chaque tour :
    - l'en-tête : +0x12/+0x14 et +0x18..+0x22, avec la double écriture de +0x18/+0x1A gardée dans l'ordre machine ;
    - puis les dix POLY_FT4 : SetPolyFT4, SetSemiTrans et SetShadeTex, u/v, clut et tpage, et les huit sommets du premier paquet à -100.
    Chaque écriture a été relevée instruction par instruction.
  - **Code aussi touché.**
    - Constantes `Dat80083e30Address` et `Dat80083e40Address` ajoutées.
    - L'en-tête de la fonction ne déclare plus BLOCKED que la queue.
    - Le paramètre C# `param_1` devient `ctx`, comme le prototype Ghidra de T4.1 (D3) : 21 occurrences, limitées à la fonction.
  - **Banc sans Start**, poignée de main par défaut : 203 primitives, dont 64 dans le tas (4 quads de jauge et 60 paquets par créneau). Aucun nœud de longueur 0 hors table, parcours complet. L'image montre portraits, barres de vie et portrait de la cible pour les trois combattants de chaque équipe.
  - **Banc avec la poignée de main de la console** (mode 1, roster 1,0,0,4,0,0), image 240 : même disposition que la capture PCSX-Redux de l'état 3, une ligne par équipe avec portrait, barres et portrait adverse. Seule la variante de décor diffère.
  - **Banc avec Start à 300** : 294 puis 422 primitives, parcours complet, témoins inchangés.
  - **Recette**, relancée après le renommage : build 0 erreur ; 14/14, 5/5, 49396, témoins inchangés.

### ✅ T4.3 — Le compteur

- Objectif : l'élément numérique construit de 0x80059CF4 à 0x80059E8C, et `CtxTallyValue = 1`.
- Fichiers : `VS_EXE/BattleManager.cs`.
- Étapes :
  1. Translittérer les deux boucles (408 octets) et l'écriture finale.
  2. Retirer le BLOCKED correspondant.
- Validation :
  - les paquets que ces boucles construisent, dont les adresses sont relevées dans Ghidra, ont une longueur non nulle au banc ;
  - recette.
- Commit : `feat(vs): build the numeric tally quads and announce them ready`
- Note de validation :
  - **Plage réelle : 0x80059CF0..0x80059E5C**, l'écriture `sh 1, 0x2DC4(ctx)` comprise ; l'épilogue suit jusqu'à la fin de la fonction. Les paquets sont les onze `quad_2dcc` de T4.1 :
    - neuf POLY_FT4 : tpage 0x19, clut 0x7985, u/v tirés des neuf paires de `BYTE_ARRAY_80084220` (chaque octet lu deux fois, comme l'image), y 0xA8/0xB8 ;
    - deux POLY_FT4 : tpage 0x1E, clut 0x7985, v 0xE0/0xFF, y 0xA8/0xB8, sans écriture de u, comme l'image.
    Les x restent au code par image. Écritures relevées instruction par instruction, à partir du registre s0 = paquet + 0x1A.
  - **Code aussi touché.** Constante `Dat80084220Address` ajoutée ; l'en-tête de `FUN_800594b4` passe à CLOSED.
  - **Sonde** (scratchpad `vscam`, lecture des paquets à ctx+0x2DCC après l'armement) : paquets 0 à 8 de longueur 9, code 0x2C, tpage 0x19, clut 0x7985, u0 = 48, 64, 80, 96, 112, 112, 48, 80, 64, v0 à 72 ou 88 ; paquets 9 et 10 en tpage 0x1E, v 224/255 ; ctx+0x2DC4 = 1.
  - **Banc** : 203 primitives sans Start, 294 puis 422 avec Start à 300, parcours complet, aucun nœud de longueur 0 hors table.
  - **Recette** : build 0 erreur ; 14/14, 5/5, 49396 ; phases 2..9 = 1200, sprites 15120/7198.

### ✅ T4.4 — Le groupe de six quads de FUN_8005a104

- Objectif : les six POLY_FT4 par créneau (créneaux 0 à 5), ancrés sur `DAT_80084578`, `DAT_8008457a` et `DAT_800845d0`.
- Sources : Ghidra `/VS.EXE`. Fichiers : `VS_EXE/BattleManager.cs`, et la classe propriétaire des trois tables (O1).
- Étapes :
  1. Établir dans Ghidra le rôle et le propriétaire des trois tables (O1), puis les déclarer une seule fois.
  2. Translittérer le bloc interne et retirer le BLOCKED.
- Validation :
  - banc : les paquets `ctx + créneau × 0xF0 + 0x16D0` sont construits ;
  - image de l'intro comparée à l'état 3 ;
  - recette.
- Commit : `feat(vs): build the six-quad groups of slots 0..5`. Le message prévu disait « per-fighter HUD group » ; il a été corrigé, car les groupes ne couvrent que les créneaux 0 à 5 et ne sont jamais dessinés (voir la note).
- Note de validation :
  - **O1 résolu, dans Ghidra et dans l'image.**
    - `DAT_80084578`/`DAT_8008457a` : paires (x, y) de demi-mots, foulée 4. `FUN_8005a104` en lit une seule, à l'indice du demi-mot `DAT_800845d0`. Cet indice vaut 0 dans l'image comme dans la RAM de PCSX-Redux (contexte à 0x00017EE4, en état 1) : l'ancre est la paire 0, x 136 et y -112, au-dessus du haut de l'écran.
    - Propriétaire : `BattleManager`, puisque `FUN_8005a104` est le seul lecteur dans le code désassemblé. Les trois adresses y sont déclarées une seule fois, en constantes lues par PsxRam.
    - `find-cross-references` ne montrait que ce lecteur, à tort. Un balayage brut des deux blocs .text trouve trois autres lectures `lhu` à indice calculé (0x80058DFC, 0x80058E24, 0x80058E48), dans 0x80058CC0..0x800594B3. Ghidra n'a pas désassemblé cette plage, et rien dans l'image ne l'atteint : ni jal/j, ni paire lui/addiu, ni mot de données. Voir O6.
  - **Types Ghidra**, catégorie `/` comme en T4.1.
    - `BattleContext.pad_16d0` devient `POLY_FT4 quad_16d0[6][6]`, `pad_1c70[4004]`, `ushort field_2c14[12]`, cinq `undefined2 field_2c2c`..`field_2c5c[6]` et `pad_2c68[248]`. Taille inchangée, 0x3034, aucun champ perdu (`get-structure-info`).
    - Prototype `void FUN_8005a104(BattleContext *ctx)` : `FUN_80055ee0` passe le contexte en a0, dans le slot de délai de l'appel (0x80055F24).
    - `RunBattleRound` et `RunBattleManagerFrame` se lisent maintenant en `ctx->field_2c14[i]` et `ctx->quad_16d0[i][5]`. Miroir `DbzLegendsTypes.h` mis à jour.
  - **Code.** Bloc interne translittéré instruction par instruction (0x8005A150..0x8005A56C) : cinq demi-mots par créneau, puis les paquets 0, 1, 2, 3 et 5, le 4 étant sauté par `addiu $s1,$s1,80`. BLOCKED retiré, `param_1` renommé `ctx`, liste des champs du contexte complétée en tête de `BattleManager.cs`.
  - **Ces paquets ne sont jamais dessinés, sur console non plus.**
    - Les seules instructions `addiu 0x16D0` de l'image sont celles de `FUN_8005a104`, de `RunBattleManagerFrame` (0x8005B324, qui ne réécrit que le rgb et le portrait du paquet 5) et deux dans la plage non désassemblée.
    - Les AddPrim de `RunBattleManagerFrame` ne prennent que `slotDisplay` et `quad_2dcc`.
    - Dans la RAM de PCSX-Redux, chaque paquet construit a une longueur 9, un code 0x2C et une adresse de chaînage nulle.
  - **Comparaison à la console.** Sonde à l'image 240 : les 1 644 octets de ctx+0x16D0..0x1C6F et de ctx+0x2C14..0x2CDF sont identiques à la RAM de PCSX-Redux. Les vidages VRAM de la sonde sont identiques avant et après la tâche. La comparaison de l'image de l'intro à l'état 3 se réduit donc à cette identité : rien ne change à l'écran.
  - **Banc.**
    - Sans pression : 203, 217 et 210 primitives aux images 237, 597 et 897.
    - Avec la pression 0x0800 à l'image 300 : 203, 294 et 422, comme en T4.3.
    - Parcours complet, aucun nœud de longueur 0 hors table, toujours 64 primitives dans le tas.
  - **Contrôle des doublons**, mode strict : 0 problème bloquant.
  - **Recette** : build 0 erreur ; 14/14, 5/5, 49396 ; phases 2..9 = 1200, sprites 15120/7198. Build complet sans incrément : aucun avertissement dans le code ajouté.

---

## Phase 5 — VM de flux d'animation

Gabarit commun à toutes les tâches de la phase :
1. Translittérer chaque gestionnaire depuis Ghidra, avec le prototype `(byte *payload, AnimStreamHeader *stream, ushort **restartPtr)`, dans `VS_EXE/AnimStreamOps.cs` (P9).
2. Le brancher dans `DispatchHitStreamRecord`.
3. Relancer le banc avec Start.
4. Quand un flux utilise le gestionnaire pendant la course, relever son payload et son effet dans PCSX-Redux, avec un point d'arrêt sur son entrée, et les comparer au portage.

### ✅ T5.1 — Répartiteur et images de sprite

- Objectif : les corps des combattants dessinés.
- Fichiers : `VS_EXE/FighterCombat.cs`, `VS_EXE/AnimStreamOps.cs`.
- Étapes :
  1. Faire répartir les index 0 à 19 par `DispatchHitStreamRecord`. Un index pas encore porté reste sans effet, marqué BLOCKED.
  2. Corriger le compte de 16 entrées du commentaire, et renommer `FUN_800539d0` en `StepAnimStream` (D3).
  3. Translittérer `AnimStreamOp_SelectSpriteFrame` (612 octets) et `AnimStreamOp_AdvanceSpriteFrame` (428).
- Validation :
  - banc avec Start : +0x98 non nul pour les combattants actifs (sur la console : 0x801207A8, 0x80129EA8) ;
  - image en combat : les corps des combattants sont dessinés ;
  - recette.
- Commit : `feat(vs): dispatch the animation stream and select sprite frames`
- Note de validation :
  - **Structure d'abord (D4).** Les deux gestionnaires travaillent sur un bloc de 0x2C octets, `stream->vmBindings[payload[0]]`. Il est créé dans Ghidra sous le nom `SpriteAnimBlock`, catégorie `/`, à déplacer dans l'archive. Les variables locales des deux gestionnaires sont retypées.
    - Les noms ne décrivent que la mécanique des deux fonctions : `groupTable`, `delayTable`, `sequenceTable`, `spriteGroup`, `frameDelays`, `sequence`, `sequenceId`, `frameCount`, `frameIndex`, `delayCountdown`. Les autres restent neutres : `table_04`, `table_10`, `field_14`, `field_1c`.
    - Chez le combattant, le bloc va de +0x80 à +0xAB. Chez l'événement d'attaque, il va de +0x10 à +0x3B. Dans les deux cas, il finit là où commence le champ connu suivant, et son +0x18 est le `spriteGroup` dessiné.
    - Miroir `DbzLegendsTypes.h` mis à jour. Son commentaire rattachait aussi 0x80083C10 à « la table de 51 opcodes » de `check_vs_dispatch.py`, qui est en fait `g_animStreamDispatchTable` (0x800822F4) : corrigé.
  - **Code.**
    - `DispatchHitStreamRecord` lit le mot de la table 0x80083C10 par PsxRam et bascule sur l'adresse, pas sur l'indice : l'ordre de la table ne vit que dans l'image.
    - Les entrées 2 et 3 sont portées dans le nouveau `VS_EXE/AnimStreamOps.cs` (P9). Les 18 autres gestionnaires et les 6 natives (entrées 20 à 25) restent BLOCKED, chacun avec sa tâche. Une adresse hors des 26 lève une exception.
    - `FUN_800539d0` devient `StepAnimStream` (D3) dans `FighterCombat.cs` ; ses appels sont renommés dans `FighterSubstitution.cs` et `FighterTask.cs`. Les commentaires qui annonçaient 16 entrées non analysées sont corrigés.
  - **PCSX-Redux, pendant un combat** (contexte 0x00017EE4, mode 1, roster 1,0,0,4,0,0).
    - Entrée de `SelectSpriteFrame` : payload 0x80021992, drapeaux 0x08, séquence 6, rangée de délais 0. Le flux est l'espace de `UpdateHitEffectTask` (0x800436D0), créé par `FUN_800437ec`, dont la liaison 0 vaut +0x10.
    - Au retour (0x80053A6C), les 14 champs du bloc valent ce que le code porté calcule à partir des tables lues : entre autres `spriteGroup` 0x8007F3AC (= `groupTable[0x24]`), `frameCount` 5, `frameIndex` 0 et `delayCountdown` 0.
    - Un point d'arrêt en écriture sur +0x98 du combattant du créneau 0 s'arrête dans `FUN_80055c6c` (native 22, `sw` à 0x80055D58), appelée depuis `FUN_80055dc0` (native 20). Cette native relit le bloc directement à +0x80..+0xAA du combattant, ce qui confirme son emplacement. Son câblage est prévu en T5.8.
  - **Banc avec la poignée de main de la console** (`--diag-vs 900 1 1 0 0 4 0 0`, pression 0x0800 à l'image 300).
    - +0x98 vaut 0x801207A8 au créneau 0, 0x80129EA8 au créneau 6, et 0 aux créneaux 1, 2, 7 et 8 : c'est la RAM de PCSX-Redux pour les six créneaux.
    - Phases 2..9 à 400, sprites 13520/6473, parcours complet.
    - L'image 880 montre un seul corps au centre ; la capture PCSX-Redux du même combat n'en montre qu'un aussi. Seule la variante de décor diffère.
  - **Banc par défaut, pression à l'image 300.**
    - +0x98 est non nul pour les six créneaux.
    - 300, 420 et 428 primitives aux images 597, 879 et 897. Parcours complet, aucun nœud de longueur 0 hors table.
    - L'image 880 montre les corps des deux combattants actifs, avec leur aura.
  - **Recette** : build 0 erreur ; 14/14, 5/5, 49396 ; phases 2..9 = 1200.
    - Les sprites passent de 15120/7198 à 15120/8398. Les +1200 quads sont les corps des deux combattants actifs, 2 par image sur les 600 images qui suivent la pression.
    - Le texte du témoin dans `vs_acceptance.sh` sera mis à jour en T6.1.
    - Aucun avertissement du build dans les fichiers touchés.

### ✅ T5.2 — Contrôle du flux

- Objectif : `AnimStreamOp_BranchIf` (652 octets), `AnimStreamOp_JumpStream` (52), `AnimStreamOp_BranchOnFrame` (256), `AnimStreamOp_Nop` (8).
- Fichiers : `VS_EXE/AnimStreamOps.cs`, `VS_EXE/FighterCombat.cs`.
- Étapes : gabarit commun de la phase 5.
- Validation : banc sans exception, et comptes des phases et des sprites sans régression inexpliquée ; recette.
- Commit : `feat(vs): port the animation stream control opcodes`
- Note de validation :
  - **Code.** Les quatre gestionnaires sont translittérés instruction par instruction dans `AnimStreamOps.cs` (968 octets, P7) et branchés aux entrées 5, 11, 14 et 19 du répartiteur.
    - Aucun type nouveau : ils ne lisent que `AnimStreamHeader` et les octets du payload.
    - La table des 11 tests de `BranchIf` (0x800208B4) a été relue dans l'image ; ses adresses tombent sur les tests lus dans les instructions.
  - **Deux comportements de la console ne sont pas reproductibles, et le code le dit.**
    - `BranchIf` en mode 0x30 ne charge rien : la console compare alors t1, jamais initialisé, à a2 = &local_18. Les tests 1 à 10 lèvent une exception dans ce mode ; le test 0 (toujours) et les tests 11 à 15 (jamais) sont gardés. Aucun des 7 enregistrements `BranchIf` des 20 flux d'effets de l'EXE n'utilise ce mode : ils utilisent 0x00, 0x01 et 0x02.
    - `BranchOnFrame` avec une période nulle : l'image piège par `break 7` ; le portage lève une exception.
  - **`JumpStream`** écrit la moitié basse de `local_18[0]` (`sh`) et garde la moitié haute, comme l'image. `StepAnimStream` restaurait déjà `streamPtr` depuis `local_18[0]`.
  - **PCSX-Redux, même combat qu'en T5.1.**
    - `BranchIf` sur le combattant du créneau 0 : payload 0x80103CEE `02 07 01 00 | 00000080 | FC3C1080`. Mode 0x02, liaison 7 = `flagsB` (+0x134), b = 0x80000000, image 1, cible 0x80103CFC.
    - `flagsB` valait 0x04000002, bit 31 à 0, donc le test 2 réussit. Au retour dans `StepAnimStream` : `frame` 1 (au lieu de 2) et `streamPtr` 0x80103CEE, soit la cible moins 14, ce que calcule le code porté.
    - `JumpStream` et `BranchOnFrame` : aucun appel en 15 s de combat avec un point d'arrêt sur chaque entrée. Les flux d'effets de l'EXE ne les utilisent pas non plus (opcodes présents : 0, 2, 3, 4, 5, 6, 8 et 18). Pas de comparaison console possible pour ces deux-là à ce stade.
  - **Banc par défaut, pression à l'image 300.**
    - Sans exception ; phases 2..9 = 1200, sprites 15120/8398, comme en T5.1.
    - Table d'ordre : 300, 428 et 420 primitives aux images 597, 879 et 897 (T5.1 : 300, 420, 428). Parcours complet, aucun nœud de longueur 0 hors table.
    - Les deux derniers comptes changent de quelques primitives, ce qui est le seul effet attendu de branchements qui modifient désormais l'image et le curseur des flux.
  - **Banc avec la poignée de main de la console.**
    - Sans exception ; +0x98 identique à la console pour les six créneaux ; phases 400, sprites 13520/6473, comme en T5.1.
    - Table d'ordre : 237, 284 et 284 primitives (T5.1 : 237, 284, 276).
  - **Recette** : build 0 erreur ; 14/14, 5/5, 49396 ; phases 2..9 = 1200 ; sprites 15120/8398. Aucun avertissement du build dans les fichiers touchés.

### 🧪 T5.3 — Données du flux

- Objectif : `AnimStreamOp_ModifyBinding` (1 000 octets, table de sauts 0x8002086C), `AnimStreamOp_StoreRandom` (328), `AnimStreamOp_StoreDistance` (128).
- Fichiers : `VS_EXE/AnimStreamOps.cs`, `VS_EXE/FighterCombat.cs`.
- Étapes : gabarit commun de la phase 5.
- Validation : banc sans exception ; bit 0x100000 de `flagsA` posé par ModifyBinding au moins une fois pendant une attaque, comme sur la console ; recette.
- Commit : `feat(vs): port the animation stream data opcodes`
- Note de validation :
  - **Code.** `AnimStreamOp_ModifyBinding`, `AnimStreamOp_StoreRandom` et `AnimStreamOp_StoreDistance` sont translittérés instruction par instruction dans `AnimStreamOps.cs` (1 456 octets, P7) et branchés aux entrées 12, 13 et 15.
    - `ModifyBinding` : 18 cas, par la table de sauts 0x8002086C relue dans l'image ; un indice de 18 ou plus ne fait rien (`sltiu 18`).
    - Appelés : `Kernel.rand()` (0x80079B4C), tiré avant toute lecture du payload comme dans l'image, et `AnimCmdMesh.DistanceBetweenPositions` (0x80045CF4), déjà porté.
    - `StoreRandom` sur un intervalle vide : l'image piège par `break 7`, le portage lève une exception.
  - **Diagnostic ajouté au banc.** `FighterCombat.DiagStreamOpCalls` compte les entrées dans le répartiteur par indice de table, entrées BLOCKED comprises, et `--diag-vs` les affiche (`Validation/VsBootDiagnostic.cs`).
  - **Le critère `flagsA` ne peut pas être observé avant T5.6 (O7).**
    - Dans la RAM de PCSX-Redux, 12 enregistrements `ModifyBinding` font un OU de 0x00100000 dans la liaison 24 (`flagsA`), entre 0x80103014 et 0x80104A08.
    - Neuf suivent le même schéma : `HitTestBoundNode` [8..13], puis `BranchIf` mode 0x02 sur le bit 31 de `flagsB` [8..14], qui saute par-dessus le OU quand il n'y a pas eu de coup. Les trois autres ne testent que le bit 25 de `flagsB`, à l'image 1.
    - Banc avec attaque (`DBZ_PAD_SCRIPT="300:800,540:1020,542:0"`) : `ModifyBinding` est appelé 1 077 fois, `StoreRandom` 96 fois et `StoreDistance` 306 fois ; `HitTestBoundNode`, encore BLOCKED, est atteint 9 fois.
    - `flagsB` reste à 0 en cumulé, et `flagsA` vaut 0x7004000E en cumulé, sans le bit 0x100000 : exactement la valeur du même banc sur le build T5.2. Le bit ne peut apparaître qu'une fois le test de coup porté.
  - **PCSX-Redux.** Aucun appel des trois gestionnaires en 15 s de combat, ni après une pression de TRIANGLE sur la manette 1. Pas de comparaison console dans cette session.
  - **Banc avec la poignée de main de la console** (pression 0x0800 à l'image 300) : sans exception ; +0x98 identique à la console pour les six créneaux ; phases 400, sprites 13520/6473 ; 284 primitives à l'image 897, parcours complet.
  - **Recette** : build 0 erreur ; 14/14, 5/5, 49396 ; phases 2..9 = 1200 ; sprites 15120/8398. Build complet : aucun avertissement dans le code ajouté (les CS8632 de `VsBootDiagnostic.cs` portent sur des `string?` déjà présents).
  - **Statut 🧪** : tout est validé sauf le critère `flagsA`, qui attend le test de coup de T5.6.
  - **Revérifié en T5.6 (O7).** Sur le même banc, le cumul de `flagsA` contient maintenant le bit 0x100000 (0x70302DDF). Le banc ne dit pas quel enregistrement le pose : l'attribution à `ModifyBinding` reste à mesurer.

### ✅ T5.4 — Mouvement, lot 1

- Objectif : `AnimStreamOp_IntegrateBounded` (628 octets), `AnimStreamOp_AimAtTarget` (404), `AnimStreamOp_ApplyVectorAlongAngles` (348).
- Fichiers : `VS_EXE/AnimStreamOps.cs`, `VS_EXE/FighterCombat.cs`.
- Étapes : gabarit commun de la phase 5.
- Validation : banc sans exception ; positions des combattants en combat relevées dans la note ; recette.
- Commit : `feat(vs): port the first animation stream motion opcodes`
- Note de validation :
  - **Code.** Les trois gestionnaires sont translittérés instruction par instruction dans `AnimStreamOps.cs` (1 380 octets, P7) et branchés aux entrées 0, 1 et 4.
    - Appelés déjà portés : `AnimCmdMesh.ComputeYawPitchToTarget`, `FighterCombat.FUN_80045af0`, `EffectSystem.FUN_80045b70` (le `LookupSpriteCell` de Ghidra) et `EffectSystem.FUN_800461fc` (`RotateVectorByAngles`). `AimAtTarget` fait un OU du mot entier que rend `FUN_80045b70` ; l'image montre que ce retour est un octet étendu par zéros (`lbu` puis `andi 0xFFFF`), ce qui rend le retour `byte` du portage exact.
    - `ApplyVectorAlongAngles` passe à `RotateVectorByAngles` l'adresse de deux tampons de sa pile (les angles à sp+16, un VECTOR à sp+24). Le portage leur donne une région de pile synthétique à 0x807FFD38 (0x18 octets), juste sous le plus bas des blocs existants (0x807FFD50), armée par un constructeur statique explicite (P2). Contrôle strict des doublons : 43 régions, aucun stockage contenu dans une autre.
  - **Banc.** `--diag-vs` affiche maintenant la position (+0x114) des créneaux occupés (`Validation/VsBootDiagnostic.cs`).
  - **Banc par défaut, pression 0x0800 à l'image 300.**
    - Sans exception ; phases 2..9 = 1200, sprites 15120/8398, inchangés. Entrées 0, 1 et 4 appelées 119, 1 048 et 81 fois.
    - Positions à la fin : 0:(160,0,0), 1:(-47,0,14), 2:(-28,0,-18), 6:(-160,0,0), 7:(-138,0,73), 8:(-65,0,-41).
    - Table d'ordre : 252, 292 et 292 primitives aux images 597, 879 et 897 (T5.2 : 300, 428, 420). Parcours complet, aucun nœud de longueur 0 hors table.
    - L'image 880 montre les combattants répartis sur le terrain au lieu d'être groupés au centre : la baisse du nombre de primitives suit ce déplacement.
  - **Banc avec la poignée de main de la console.** Sans exception ; +0x98 identique à la console ; phases 400 ; sprites 13520/6222 (T5.3 : 6473) ; 214, 249 et 226 primitives. Le créneau 0 finit à (160,0,0) et le créneau 6 à (322,0,0). L'image 880 montre les deux combattants écartés, là où T5.1 montrait Goku seul au centre.
  - **Banc avec attaque.** Sans exception ; `flagsB` vaut maintenant 0x00000087 en cumulé (0 avant T5.4), bit 31 toujours jamais vu (O7).
  - **PCSX-Redux.** Dans le combat chargé, positions des créneaux 0 (-20468, 0, -26391) et 6 (-19958, 0, -26383), à un moment sans rapport avec le banc. Aucun appel à `IntegrateBounded` en 15 s, ni en maintenant DROITE sur la manette 1 : pas de comparaison console dans cette session.
  - **Recette** : build 0 erreur ; 14/14, 5/5, 49396 ; phases 2..9 = 1200 ; sprites 15120/8398. Aucun avertissement du build dans `AnimStreamOps.cs` ni `FighterCombat.cs`.

### ✅ T5.5 — Mouvement, lot 2, et son

- Objectif : `AnimStreamOp_ApplyRotatedVector` (292 octets), `AnimStreamOp_PlaceAtRotatedOffset` (716), `AnimStreamOp_PlayVoiceTone` (80), `AnimStreamOp_PlaySoundCue` (88).
- Fichiers : `VS_EXE/AnimStreamOps.cs`, `VS_EXE/FighterCombat.cs`.
- Étapes : gabarit commun de la phase 5.
- Validation : banc sans exception ; recette.
- Commit : `feat(vs): port the remaining motion and sound stream opcodes`
- Note de validation :
  - **Code.** Les quatre gestionnaires sont translittérés instruction par instruction dans `AnimStreamOps.cs` (1 176 octets, P7) et branchés aux entrées 7, 10, 17 et 18.
    - `ApplyRotatedVector` dispose sa pile comme `ApplyVectorAlongAngles` (angles à sp+16, VECTOR à sp+24) et partage sa région synthétique, renommée `RotateVectorFrameAddress`. Les deux ne peuvent pas s'imbriquer : seul le répartiteur les appelle, et ils n'appellent que `RotateVectorByAngles`.
    - `PlaceAtRotatedOffset` enchaîne `PushMatrix`, `RotMatrix`, `SetRotMatrix`, `SetTransMatrix` (l'ordre de l'image), `RotTrans` et `PopMatrix` sur des variables C#. Deux DEVIATION sont documentées dans le code.
      - Les trois écarts saturés que l'image écrit dans sa pile (sp+24..sp+29) sans jamais les relire ne sont pas calculés.
      - Le demi-mot haut du second mot écrit vient de sp+22, que la fonction n'écrit jamais : il vaut 0 ici, comme pour les autres lectures de pile non initialisée du portage.
    - `PlayVoiceTone` : l'image charge a2 avant d'appeler `FUN_8005f480`, mais celle-ci met a2 à 0 (0x8005F4C8, slot de délai toujours exécuté) avant toute lecture ; l'appel C# à deux paramètres est donc exact.
    - `PlaySoundCue` n'appelle `FUN_8005ef20` que si le mot d'état du contexte n'a aucun des bits 0x04000004.
  - **Banc par défaut, pression 0x0800 à l'image 300.**
    - Sans exception ; phases 2..9 = 1200, sprites 15120/8398, inchangés. Entrées 7, 10, 17 et 18 appelées 23, 10, 15 et 5 fois.
    - 252 primitives aux images 597, 879 et 897 ; parcours complet, aucun nœud de longueur 0 hors table.
    - Positions à la fin : 0:(160,0,0), 1:(-46,-100,-2), 2:(-140,0,-88), 6:(-160,0,0), 7:(-46,-100,34), 8:(-161,0,-101).
  - **Banc avec la poignée de main de la console.** Sans exception ; +0x98 identique à la console ; phases 400 ; sprites 13520/5804 (T5.4 : 6222) ; 207, 201 et 201 primitives ; créneau 6 à (160,0,-60) (T5.4 : (322,0,0)).
  - **Banc avec attaque.** Sans exception ; phases 1200 ; sprites 15120/8281 (T5.4 : 8398) ; créneau 0 à (64,0,0) ; `flagsB` 0x00000087 en cumulé, bit 31 toujours jamais vu (O7).
  - **Lecture.** Les nouveaux gestionnaires s'exécutent (compteurs ci-dessus) et déplacent des combattants (positions) ; les quads et les primitives des deux scénarios qui bougent changent avec eux. Le témoin de la recette, mesuré sur le banc par défaut, ne change pas.
  - **PCSX-Redux.** Pas de comparaison console dans cette session.
  - **Recette** : build 0 erreur ; 14/14, 5/5, 49396 ; phases 2..9 = 1200 ; sprites 15120/8398. Build complet : aucun avertissement dans `AnimStreamOps.cs` ni `FighterCombat.cs`.

### ✅ T5.6a — Analyser FUN_800438c0 (D5)

- Objectif : établir dans Ghidra les paramètres, les enregistrements et les types de `FUN_800438c0` (0x800438C0..0x8004512F), dont dépendent T5.6 et T5.7, sans modifier le C#.
- Sources : Ghidra `/VS.EXE` (`FUN_800438c0`, ses appelants et ses appelés), `custom-tools/scripts/struct_fields.py`. Fichiers : `docs/types/DbzLegendsTypes.h` si un type change.
- Étapes :
  1. Relever tous les sites d'appel dans l'image (balayage brut des deux blocs .text) et ce que chacun passe en a0..a3 et en cinquième argument.
  2. Dériver la carte des champs de chaque paramètre pointeur et celle de l'enregistrement renvoyé.
  3. Typer dans Ghidra ce que les accès prouvent (prototype, structures, variables locales) ; ne nommer que ce qu'un rôle prouve (D3).
- Validation : la décompilation se lit en champs ; chaque décalage et chaque largeur sont confirmés sur les instructions ; aucun C# touché.
- Commit : `feat(vs): type the proximity-list segment cast FUN_800438c0`
- Note de validation (2026-09-15) :
  - **Rôle.** Ce n'est pas une résolution de zone d'attaque mais une coupe par segment. La fonction renvoie le nœud dont la coque croise le segment `origin` → `origin + delta` au plus près de `origin`, écrit le point dans `hit->vx/vy/vz` et sa distance dans `hit->pad`, ou renvoie 0 sans toucher `hit`. En mode 1 elle parcourt toute la liste. Sinon elle pousse la dalle de sol `g_groundCellNode` et parcourt les cellules de 512 unités le long du segment ; le mode 0 retire la dalle à la fin.
  - **Appels**, par balayage brut de l'image : `AnimCmd_AttSet` (0x8003D1A0) et `AnimStreamOp_HitTestProximityLists` (0x80054320) passent comme mode l'indice de liste (0 ou 1), avec la liste 0x80083C78 + indice × 0x3C. `AnimStreamOp_HitTestBoundNode` (0x800547C4) passe le mode 1 et une liste d'un seul nœud construite sur sa pile. HitTestProximityLists passe le même `SVECTOR` pour `origin` et `hit`.
  - **Types créés dans `/`, à déplacer dans l'archive** : `CollisionFace` (0x38), `CollisionHull` (0x3A : un compte, puis les faces), `ProximityNode` (0x3C) et `ProximityList` (0x3C). Les tailles tiennent par pavage :
    - les deux coques de l'image : les combattants à 0x80101BA4 (6 faces, une boîte de 50 unités), la dalle à 0x80082D74 (2 triangles à y = 0) ;
    - les 256 nœuds pris de 0x3C en 0x3C à 0x800B35DC, et `g_groundCellNode`, qui s'arrête à l'objet référencé à 0x80082E24 ;
    - la paire de têtes de liste, indexée de 0x3C en 0x3C.
  - **Largeurs, relues sur les instructions** : liste +0/+4 en mots ; `origin` et `delta` en demi-mots +0/+2/+4 ; `hit` écrit en demi-mots +0..+6 ; nœud +0 et +0x10 en mots, +0x14/+0x16/+0x1C/+0x1E/+0x20 en demi-mots signés ; `mode` lu en mot à s8+0xD8.
  - **Appliqué dans Ghidra** :
    - les prototypes `ProximityNode *FUN_800438c0(ProximityList *list, SVECTOR *origin, SVECTOR *delta, SVECTOR *hit, int mode)`, `void FUN_80045998(ProximityList *list, ProximityNode *node, CollisionHull *hull)` et `void FUN_80045a38(ProximityList *list, ProximityNode *node)` ;
    - `g_groundCellNode` (0x80082DE8) et `g_groundCellHull` (0x80082D74, sa deuxième face à 0x80082DAE), typés et nommés ;
    - 29 variables locales nommées et un commentaire d'en-tête qui décrit l'algorithme.
    - `local_ac` et `local_a4` gardent leur nom brut : la marche en diagonale réutilise ces emplacements comme facteurs de signe.
    - Les fonctions ne sont pas renommées : D3 exige le même nom dans le C#, et cette tâche ne touche pas au C#.
  - **Avertissement de Ghidra.** Les trois prototypes affichent « Unknown calling convention », comme `AnimCmd_AttSet`, car l'outil refuse `__stdcall` dans la signature. Le stockage est juste : `mode` est bien lu dans la pile.
  - **Laissé à T5.6b** :
    - les globaux 0x80083C78 et 0x80101BA4, que le C# nomme ;
    - l'enchâssement du nœud dans `FighterRecord`, où `hitStamp` est lu octet par octet ;
    - le code sans fonction à 0x8003FF80 (une tâche) et à 0x80040184 (qui construit les 256 nœuds, sans appelant trouvé) ;
    - la signature C# du bouchon (`int, int, short[], short[], uint`).
  - **C#** : aucun fichier touché (`git status`).

### ✅ T5.6b — Impact sur les autres signatures et structures voisines (D5)

- Objectif : vérifier si les types de T5.6a changent la signature ou la lecture d'autres fonctions (appelants, appelés, autres utilisateurs des mêmes enregistrements), et relever les structures que l'analyse fait découvrir.
- Sources : Ghidra `/VS.EXE`. Fichiers : `docs/types/DbzLegendsTypes.h`.
- Étapes :
  1. Pour chaque type de T5.6a, lister les fonctions qui le prennent ou le renvoient, et comparer leur prototype Ghidra et leur signature C#.
  2. Relever les structures voisines découvertes et les typer quand les accès les prouvent.
  3. Consigner chaque signature C# prouvée fausse ; sa correction est planifiée à part, pas faite ici.
- Validation : la liste des signatures vérifiées avec le résultat de chaque comparaison ; aucun C# touché.
- Commit : `feat(vs): check the signatures and records around FUN_800438c0`
- Note de validation (2026-09-15) :
  - **Signatures comparées, Ghidra contre C#.**
    - `FUN_800438c0` : `ProximityNode *(ProximityList *list, SVECTOR *origin, SVECTOR *delta, SVECTOR *hit, int mode)` contre `private static int FUN_800438c0(int, int, short[], short[], uint)` (`AnimCmdEffects.cs:1352`). **Prouvée fausse** :
      - `delta` et `hit` sont des adresses, pas des tableaux gérés ;
      - `hit` reçoit quatre demi-mots, alors que l'appel de `AnimCmd_AttSet` lui passe un `short[3]` (`AnimCmdEffects.cs:619`) ;
      - `AnimStreamOp_HitTestProximityLists` passe la même adresse pour `origin` et `hit`, ce que des tableaux ne peuvent pas exprimer ;
      - la méthode est privée à `AnimCmdEffects.cs`, alors que les deux tests de coup en ont besoin.
      - `mode` en `uint` ne change rien, puisqu'il vaut 0 ou 1.
    - `FUN_80045998` `(ProximityList *, ProximityNode *, CollisionHull *)`, `FUN_80045a38` `(ProximityList *, ProximityNode *)` et `FUN_80045814` `(ProximityNode *node)` : conformes à `FighterCombat.cs:1526`, `:1553` et `:1441`, où les adresses sont des `int`.
    - `FUN_80045130` `short (ProximityList *list, ushort stamp, SVECTOR *center, ushort radius)` : conforme à `EffectSystem.cs:257`, sauf le retour. L'image le lit en `lh`, le C# le déclare `ushort` ; comme il vaut 0 ou 1, cela n'a aucun effet.
    - `FUN_80055dfc` `void (FighterRecord *fighter, void *data)` : `SceneTransition.cs:1346` ne déclare qu'un paramètre. Son seul chemin d'appel en passe deux, et le second, chargé dans la fente de délai, n'est pas lu. Aucun effet.
    - `AnimCmd_AttSet`, `AnimCmd_HitzSet` et `StepFighterAnimAndProximity` : conformes (`AnimCmdEffects.cs:599`, `:1200`, `FighterTask.cs:1176`). Les appels de `FighterSubstitution.cs:139` et `:500` passent bien `fighter + 0xF8`, 0x80083CB4 et 0x80101BA4.
    - `AnimStreamOp_HitTestBoundNode` et `AnimStreamOp_HitTestProximityLists` n'ont pas de corps C# (BLOCKED) : rien à comparer.
  - **Typé dans Ghidra.**
    - Les prototypes de `FUN_80045130`, `FUN_80045814` et `FUN_80055dfc`.
    - Les variables locales de `FUN_80045130` (`node`, `minCellX/Z`, `maxCellX/Z`, `stamped`), `AnimCmd_HitzSet` (`node`), `AnimStreamOp_HitTestBoundNode` (`boundNodeList`, `boundNode`, `savedNext`, `savedPrev`, `hitNode`, `hitNodeBinding`) et `AnimStreamOp_HitTestProximityLists` (`hitNode`, `hitNodeBinding`).
    - Les commentaires d'en-tête de `FUN_80045130` et `FUN_80045814`.
    - Les décompilations se lisent en champs.
  - **Découvert.**
    - `StepAnimStream` appelle chaque entrée de la table 0x80083C10 avec `(payload, stream, &restart)`, mais les natives (entrées 20 à 25) attendent `(enregistrement, donnée)`. Deux gestionnaires les appellent ainsi, avec la donnée au mot de payload+2 (plus `streamBase` quand il est positif ou nul) et l'indice de native au mot de payload+6 :
      - `AnimStreamOp_CallNative` (entrée 6), avec `stream->vmBindings[payload[0]]` ;
      - `AnimStreamOp_CallNativeOnStream` (entrée 9), avec `stream`.
      Les prototypes `(enregistrement, donnée)` de l'auteur sont donc justes. À reprendre en T5.8, qui branche ces entrées.
    - `hitTargetLink` (+0xF4) contient un `ProximityNode *` : `FUN_80055dfc` efface le bit 31 de `flagsB` quand il vaut le nœud de l'adversaire (`opponentTaskNode->context + 0xF8`). Aucune instruction ne l'écrit directement. Mais `binding_38` y pointe (variable de VM 10), et les deux tests de coup rangent le nœud touché dans `vmBindings[payload[4]]` quand le bit 2 de leur drapeau est posé. Que les flux d'attaque choisissent l'indice 10 reste une question de données, non vérifiée.
    - `opponentListLink` (+0x60), que `UpdateFighter` remplit avec `&opponent->listNext`, est la variable de VM 20. Le nœud que `HitTestBoundNode` isole est `vmBindings[payload[10]]` : ses `next` et `prev` sont sauvés, mis à zéro, puis rétablis.
    - Le code sans fonction à 0x8003FF80..0x800405A0 : voir O9.
  - **Non typé, avec la raison** (voir O10).
    - Les champs de `FighterRecord` (`listNext`, `listPrev`, `hitTargetLink` et `opponentListLink` en `ProximityNode *`, `hitHullTable` en `CollisionHull *`) : `FighterRecord` vient de l'archive, et les quatre types de T5.6a sont encore dans le programme.
    - Les globaux 0x80083C78 (`ProximityList[2]`), 0x80101BA4 (une `CollisionHull` suivie de 5 faces) et 0x800B35DC (`ProximityNode[256]`) : Ghidra nomme une donnée typée d'après son type (`VECTOR_801faa84` dans `AnimCmd_AttSet`), alors que le C# emploie les noms `DAT_` (D3).
  - **C#** : aucun fichier touché.

### ✅ T5.6c — Réconcilier le nœud de collision avec l'archive (D6)

- Objectif : un seul type pour le nœud de collision dans VS.EXE et GAME.EXE, le `HitboxNode` de l'archive porté à 0x3C, et le type de `DAT_80083c78`.
- Sources : Ghidra `/VS.EXE` et `/GAME.EXE` ; `docs/structure-ch-bin-files.history.md` (§29 et §30.12) ; `docs/STG_MD_FILE_FORMAT_ANALYSIS.md`. Fichiers : `docs/types/DbzLegendsTypes.h`.
- Étapes :
  1. Établir le type de `DAT_80083c78` et relever les types de l'archive qui décrivent déjà le nœud.
  2. Porter `HitboxNode` à 0x3C avec les champs prouvés ; retyper les prototypes, les variables et les données des deux programmes ; réparer `EntityData` dans GAME.EXE.
  3. Supprimer les types remplacés.
- Validation : plus aucun usage des types retirés ; une seule définition de `HitboxNode` par programme ; `EntityData` et `GameState` gardent leur taille ; aucun C# touché.
- Commit : `feat(vs): merge the collision node types into HitboxNode`
- Note de validation (2026-09-15) :
  - **Le type de `DAT_80083c78`.**
    - La zone contient deux enregistrements de 0x3C octets, bornés par la table d'opcodes avant et par l'objet de 0x80083CF0 après.
    - Seuls +0 et +4 servent. Dans VS.EXE, 14 accès ont été recensés en suivant les registres ; GAME, SP et TITLE ont la même paire.
    - La foulée de 0x3C est prouvée trois fois : `idx * 0x3C` dans `AnimCmd_AttSet`, `+= 0x3C` dans `HitTestProximityLists`, `s1 + 60` dans `AnimCmd_HitzSet`.
    - `HitTestBoundNode` réserve sur sa pile deux blocs de 0x40 octets : sa liste d'un seul nœud, et la sauvegarde de next/prev du nœud qu'il isole.
    - Décision de l'auteur : `HitboxNode[2]`.
  - **L'archive décrivait déjà ce nœud**, en quatre versions contradictoires : `ListHead` (8 octets), `EntityNode` et `HitboxNode` (0x24), `ParticleData` (0x3C). T5.6a ne les avait pas vues : ReVa n'ouvre pas l'archive, et ces types ne vivaient que dans GAME.EXE.
  - **`HitboxNode` porté à 0x3C.**
    - Gardés : `next`, `unknown_0x08`, `cellX` et `cellZ`.
    - `prev` remplace `unknown_0x04`.
    - `ownTaskNode` est un `TaskNode *` dans VS.EXE et un `Task *` dans GAME.EXE.
    - `hull` remplace `vertexData` et devient un `CollisionHull *`.
    - `hitStamp` remplace `hitFlags` : `FUN_80045130` compare sa valeur, ce n'est pas un jeu de bits.
    - `unknown_0x1A` devient un octet signé.
    - `pos` remplace `baseX/Y/Z`, puis vient `rot`.
  - **VS.EXE.**
    - `HitboxNode` est créé dans `/auto_structs`.
    - Prototypes posés pour `FUN_800438c0`, `FUN_80045998`, `FUN_80045a38`, `FUN_80045130`, `FUN_80045814`, et `FUN_8004059c`, que l'auteur a créée.
    - 14 variables sont retypées.
    - `g_groundCellNode`, `HitboxNode_ARRAY_80083c78` et `HitboxNode_ARRAY_800b35dc` sont typés.
    - `ProximityNode` et `ProximityList` sont supprimés.
  - **GAME.EXE.**
    - `HitboxNode` est recréé dans `/auto_structs`, et `CollisionFace` et `CollisionHull` sont créés.
    - `EntityRuntimePointers` perd `dataPtr21` et `dataPtr22`, qui étaient next/prev du nœud (0xD4 → 0xCC).
    - `EntityData` porte désormais le nœud à +0xE8, soit GameState+0xF8, l'adresse que passe `UpdateEntityListAndScript`. Les tailles d'`EntityData` (0x3014) et de `GameState` (0x4010) sont inchangées.
    - Prototypes posés pour `QueryAttackZoneList`, `RegisterHitboxInList`, `InsertNodeToList`, `RemoveNodeFromList` et `NormalizeNodeRotation`, dont les noms sont gardés.
    - `HitboxNode_ARRAY_800892d4`, `g_particleArray`, `g_groundCellNode` et `g_groundCellHull` sont typés.
    - `EntityNode`, `ListHead` et `ParticleData`, avec son typedef `ParticleArray`, sont supprimés.
    - Une quarantaine de fonctions lisent maintenant `entityNode.pos` et `entityNode.rot` au bon décalage.
  - **Contrôles.** Chaque reconstruction est comparée champ par champ avec la définition sauvée. Les décompilations des deux programmes ne contiennent plus aucun usage des types retirés.
  - **À reporter par l'auteur dans l'archive.**
    - `HitboxNode` n'est associé à l'archive dans aucun des deux programmes : il a été créé dans VS.EXE et recréé dans GAME.EXE, car reconstruire l'exemplaire associé laissait une copie parasite.
    - `CollisionFace` et `CollisionHull` de GAME.EXE sont des copies locales.
    - La reconstruction a perdu le commentaire de `EntityRuntimePointers.charPointer5` : « charPointers[5] from BattleGlobalState (6th character object pointer) ».
    - `EntityRuntimePointers` et `EntityData` sont passés en disposition alignée.
    - `Task` (GAME.EXE) et `TaskNode` (VS.EXE) décrivent le même en-tête.
  - **C#** : aucun fichier touché.

### ✅ T5.6d — Retyper les liens de nœud de FighterRecord (D6)

- Objectif : `listNext`, `listPrev`, `hitTargetLink` et `opponentListLink` en `HitboxNode *`, et `hitHullTable` en `CollisionHull *`, sans enchâsser le nœud.
- Sources : Ghidra `/VS.EXE`. Fichiers : `docs/types/DbzLegendsTypes.h`.
- Étapes :
  1. Sauver la définition de `FighterRecord`, la mettre à jour sous son nom, puis comparer chaque champ (décalage, taille, type, nom) avec la sauvegarde.
  2. Mettre le miroir à jour.
- Validation :
  - `FighterRecord` garde 0x240 octets et ses 123 champs aux mêmes décalages, et seuls les cinq types changent ;
  - les fonctions qui lisent ces champs les voient comme `HitboxNode *` et `CollisionHull *`. Le transtypage de `&fighter->listNext` reste, puisque la disposition est à plat ;
  - aucun C# touché.
- Commit : `feat(vs): type the fighter's collision node links`
- Note de validation (2026-09-15) :
  - **`FighterRecord` reconstruit sous son nom.**
    - Il garde 0x240 octets, et ses 123 champs, comparés un à un avec la définition sauvée, ont les mêmes décalages et les mêmes noms.
    - Seuls changent `opponentListLink`, `hitTargetLink`, `listNext` et `listPrev` (`void *` devient `HitboxNode *`) et `hitHullTable` (`short *` devient `CollisionHull *`).
    - Le type reste associé à l'archive, sans doublon.
  - **Lecteurs.** Les mêmes dix lignes ont été relevées avant et après.
    - `DeliverPendingHitEvent` passe de `*(uint *)(*(int *)((int)attacker->hitTargetLink + 0xc) + 8)` à `attacker->hitTargetLink->ownTaskNode->context`.
    - `FUN_80055dfc` compare maintenant deux `HitboxNode *`.
    - `UpdateFighter` et `UpdateHeldFighter` rangent `(HitboxNode *)&opponent->listNext`.
    - `StepFighterAnimAndProximity` et `ActivateFighterInSlot` gardent le transtypage de `&fighter->listNext`, comme prévu.
    - `hitHullTable` n'a pas de lecteur direct.
  - **Miroir.** Les cinq déclarations de `FighterRecord` sont mises à jour.
  - **À reporter par l'auteur.** `FighterRecord`, qui vient de l'archive, pointe désormais sur `HitboxNode`, qui n'y est pas encore associé.
  - **C#** : aucun fichier touché.

### ✅ T5.6e — Typer le décor de collision (D6, D7, O9, O11)

- Objectif : typer les enregistrements que lisent `FUN_80040184`, `FUN_8003ff80` et `FUN_8004059c`, et poser leurs prototypes. Il s'agit de la table des coques (entrées de 8 octets : coque, sorte), de la liste de placements (un compte, puis des entrées de 6 octets : indice, x, z) et du contexte de la tâche que crée `FUN_8004059c`.
- Sources : Ghidra `/VS.EXE` et `/GAME.EXE` (`MeshTableEntry`, `ParticleNodeEntry` et `ParticleNodeList` de l'archive ; `FUN_800402d8` et `RenderAndUpdateParticles`) ; `docs/STG_MD_FILE_FORMAT_ANALYSIS.md`. Fichiers : `docs/types/DbzLegendsTypes.h`.
- Étapes :
  1. Comparer les types de l'archive aux accès. GAME.EXE a deux types `MeshTableEntry`. Celui de `/auto_structs` (8 octets : `meshDataOffset`, `type`) est bien celui que lisent `InitBattleStageAssets` et `FUN_800402d8`. L'homonyme de 0x1C octets à la racine est un autre type, que la recherche par nom renvoie en premier. `ParticleNodeList`, lui, range un pointeur là où les entrées suivent le compte.
  2. Corriger les types existants plutôt que d'en créer d'autres. Demander à l'auteur quand un nom contredit les preuves : les « particules » sont des objets de décor à coque, détruits quand on les touche.
  3. Poser les prototypes dans les deux programmes.
- Validation : les trois fonctions et leurs jumelles de GAME.EXE se lisent en champs ; aucun C# touché.
- Commit : `feat(vs): type the collision scenery records`
- Note de validation (2026-09-15) :
  - **Types.** VS.EXE et GAME.EXE ont, dans `/auto_structs`, `StagePropPlacement` (6 octets), `StagePropList` (8 : le compte, puis les placements à la suite) et `StagePropBreakEffect` (0x80). VS.EXE reçoit aussi un `MeshTableEntry` de 8 octets, comme celui de GAME.EXE. Dans GAME.EXE, `ParticleNodeEntry` et `ParticleNodeList` sont supprimés ; ReVa n'y trouvait plus de référence.
  - **Fonctions** (VS.EXE / GAME.EXE) :
    - 0x80040184 / 0x800402D8 : `void SetupStageProps(MeshTableEntry *meshTable, StagePropList *placements)` ;
    - 0x8003FF80 / 0x800400D4 : `void UpdateStageProps(void)` ;
    - 0x8004059C / 0x800406F0 : `void CreateStagePropBreakEffect(HitboxNode *node)` ;
    - 0x80040684 / 0x800407D8 : `void UpdateStagePropBreakEffect(void)`.
  - **Variables.** Le contexte des deux fonctions de débris devient `StagePropBreakEffect *effect`, et le pointeur de placements `placement`. Dans GAME.EXE, `particleIndex` devient `nodeIndex`.
  - **Globaux.** 0x800B35DC (VS.EXE) et 0x800C0CFC (GAME.EXE) s'appellent `g_stagePropNodes`.
  - **Relecture.** Les huit décompilations lisent les enregistrements en champs : `meshTable[placement->meshIndex].type`, `placement->posX`, `effect->node->hull`, `effect->pos[i]`, `effect->scale`, `effect->frame`. GAME.EXE lie bien le `MeshTableEntry` de 8 octets, pas l'homonyme de 0x1C. Les décompilations de GAME.EXE ne contiennent plus aucun « Particle ».
  - **Limite.** Les parcours du tableau de nœuds restent en décalages (`g_stagePropNodes[0].unknown_0x2C[iVar6 + -0x12]`). L'assembleur adresse chaque champ par une constante plus un compteur de 0x3C, que la décompilation ne rattache pas au champ ; aucun type ne change cette lecture.
  - **Assembleur** (VS.EXE, même forme dans GAME.EXE) :
    - pour une sorte autre que 2, `SetupStageProps` écrit `unknown_0x1A = 1` sur le nœud suivant, pas sur celui du placement : s5 avance d'un nœud en tête de boucle (0x8004022C), avant l'écriture (0x80040500) ;
    - la boucle de fin remet `hull` à 0 sur chaque nœud inutilisé, mais `unknown_0x1A` sur le seul nœud dont l'indice vaut le compte de placements (0x8004055C) ;
    - le miroir et la doc le notent ; le portage devra le reproduire.
  - **À reporter par l'auteur.**
    - L'archive : ajouter les trois types StageProp et retirer `ParticleNodeEntry` et `ParticleNodeList`, car ReVa n'ouvre pas l'archive.
    - GAME.EXE garde `g_particleArray` comme étiquette secondaire à 0x800C0CFC : ReVa pose une étiquette primaire mais ne sait pas en retirer une.
  - **Doc.** `docs/STG_MD_FILE_FORMAT_ANALYSIS.md` prend les noms StageProp, lit la sorte 2 comme un objet de 2 × 2 cellules, et nomme `InitBattleStageAssets`.
  - **C#** : aucun fichier touché. `PsxTools/StgMdLoader.cs` garde sa classe `StgParticle`, hors de ce plan.

### ✅ T5.6f — Aligner le C# sur Ghidra (D6)

- Objectif : reporter dans le C# les noms et signatures posés dans Ghidra par T5.6a à T5.6e, sans changer le comportement.
- Fichiers : `VS_EXE/FighterCombat.cs`, `VS_EXE/EffectSystem.cs`, `VS_EXE/SceneTransition.cs`, `VS_EXE/AnimCmdEffects.cs`, `VS_EXE/FighterTask.cs`, `VS_EXE/FighterSubstitution.cs`.
- Étapes :
  1. Relever les écarts :
     - les noms des paramètres (`list`, `node`, `hull`, `stamp`, `center`, `radius`) ;
     - le second paramètre de `FUN_80055dfc` ;
     - le retour `short` de `FUN_80045130` ;
     - les constantes et commentaires qui citent `DAT_80083c78`, `DAT_80083cb4` et `DAT_80083cb8`, désormais `HitboxNode_ARRAY_80083c78`.
  2. Corriger chaque écart.
- Validation : build 0 erreur ; recette, témoins inchangés.
- Commit : `refactor(vs): align the collision list code with the Ghidra names`
- Note de validation (2026-09-15) :
  - **Portée.** T5.6e est ⚠️ (O11), donc l'alignement couvre les changements de Ghidra de T5.6a à T5.6d, dans VS.EXE. Le dépôt n'a pas de portage C# de GAME.EXE, et TITLE_EXE ne cite aucun des noms changés.
  - **Signatures.**
    - `FUN_80045998(list, node, hull)`, `FUN_80045a38(list, node)` et `FUN_80045814(node)`, dans `FighterCombat.cs`.
    - `short FUN_80045130(list, stamp, center, radius)`, dans `EffectSystem.cs`. Le retour passe de `ushort` à `short` ; il ne vaut que 0 ou 1.
    - `FUN_80055dfc(fighter, data)`, dans `SceneTransition.cs`. `data` est déclaré parce que l'appelant le charge, mais la fonction ne le lit pas ; aucun appel C# n'existe encore (T5.8).
    - Le bouchon `FUN_800438c0(list, origin, delta, hit, mode)` garde ses types jusqu'à T5.6g.
  - **Variables**, avec les noms que Ghidra leur donne maintenant.
    - `FUN_80045130` : `minCellX/Z`, `maxCellX/Z`, `stamped` et `node`.
    - `AnimCmd_AttSet` : `origin`, `hitNode`, `mode`, `pvVar4`, `iVar3`, `SStack_30` et `SStack_28`.
    - `AnimCmd_HitzSet` : `cmd`, `center`, `sVar3`, `node`, `pvVar4` et `pvVar7`. Son `iVar3` portait trois rôles ; il est séparé en `center`, `sVar3` et `pvVar4`, comme dans Ghidra.
  - **Globaux.**
    - Une seule constante, `FighterCombat.HitboxNode_ARRAY_80083c78Address`, remplace les trois constantes privées d'`AnimCmdEffects.cs` et les quatre littéraux `0x80083cb4` de `FighterTask.cs` et `FighterSubstitution.cs`.
    - La liste 1 est à +0x3C, et son premier nœud à +0x40.
    - `0x80101ba4` reste littéral, car Ghidra ne l'a pas typé (O10).
  - **Commentaires.** « attack-zone » devient la coupe par segment et le tampon par rayon. Les champs cités sont ceux de `HitboxNode` et de `FighterRecord`.
  - **Méthode.** Un script renomme fonction par fonction et vérifie un décompte attendu pour chaque remplacement ; le diff a été relu en entier. Une citation historique de la signature décompilée d'`AnimCmd_HitzSet` a été rétablie après coup.
  - **Recette.**
    - Build 0 erreur ; 14/14, 5/5, 49396 ; phases 2..9 = 1200 ; sprites 15120/8398, inchangés.
    - Le build, relancé après la dernière retouche de commentaire, donne 0 erreur et aucun avertissement dans les six fichiers.
  - **Complément après T5.6e.** Les en-têtes de `FUN_80045814`, `FUN_80045998` et `FUN_80045a38` citaient `FUN_80040184` et `FUN_8003ff80` ; ils citent désormais `SetupStageProps` et `UpdateStageProps`. Seuls des commentaires changent ; build 0 erreur.

### ✅ T5.6g — FUN_800438c0, lot 1 : 0x800438C0..0x80043E4B (1 420 octets)

- Objectif : poser la signature par adresses (`HitboxNode *FUN_800438c0(HitboxNode *list, SVECTOR *origin, SVECTOR *delta, SVECTOR *hit, int mode)`) et translittérer le premier bloc ; le reste de la fonction lève BLOCKED.
- Fichiers : `VS_EXE/FighterCombat.cs` (P10), `VS_EXE/AnimCmdEffects.cs` (retrait du bouchon, appel de `AnimCmd_AttSet` avec un tampon de quatre demi-mots).
- Étapes :
  1. Confirmer sur les instructions que le lot s'arrête à la cible de branchement 0x80043E4C.
  2. Translittérer dans l'ordre machine des lectures et des écritures.
  3. Brancher `AnimCmd_AttSet` sur la nouvelle méthode.
- Validation : build 0 erreur ; recette.
- Commit : `feat(vs): port FUN_800438c0, part 1`
- Note de validation (2026-09-15) :
  - **Coupe.** 0x80043E4C est bien une cible de branchement (`j 0x80043e4c` à 0x80045078) ; le lot finit sur `sw $v1,184($s8)` à 0x80043E48. Il sort par 0x80043E4C, en tombant, et par 0x80043F38, où saute le mode 1 (`j` à 0x80043A34).
  - **Signature.** `internal static int FUN_800438c0(int list, int origin, int delta, int hit, int mode)`, dans `FighterCombat.cs`, par adresses. Le bouchon d'`AnimCmdEffects.cs` laisse place à une note NO LONGER DECLARED HERE.
  - **Corps.** Le lot suit les instructions, avec les noms de Ghidra pour les cases du cadre s8 :
    - le retour sur liste vide en mode 1 ;
    - les copies d'origin et de delta, `hitDistSq`, `local_28`, `node`, `firstNode` et `noHit` ;
    - les deux pentes, avec leurs `break 7` et `break 6` levés avant la division C# ;
    - les cellules de fin, puis de départ, et les deux pas ;
    - la poussée de `g_groundCellNode`, avec `hitStamp` et `pos.vy` à 0.
  - **Sorties.** Les deux lèvent une `InvalidOperationException` marquée BLOCKED, jusqu'à T5.6k.
  - **Globaux.** `g_groundCellNodeAddress` (0x80082DE8) et `g_groundCellHullAddress` (0x80082D74), constantes privées annotées `GHIDRA:`.
  - **AnimCmd_AttSet.** L'appel à 0x8003D1A0 place le delta à sp+32 et le point de coup à sp+40. Ces deux SVECTOR vivent dans `RAM_attSetFrame`, une région de 0x10 octets à 0x807FFD28, juste sous `RotateVectorFrameAddress` (0x807FFD38). AttSet écrit le delta par le tableau, ce qui arme la région avant que l'appelé la lise par adresse, et relit le point de coup de la même façon.
  - **Appelants**, relevés dans Ghidra : `AnimCmd_AttSet` (0x8003D1A0), `AnimStreamOp_HitTestProximityLists` (0x80054320) et `AnimStreamOp_HitTestBoundNode` (0x800547C4). Les deux tests de coup passent la même adresse pour origin et pour hit.
  - **Recette.**
    - Build 0 erreur, sans avertissement dans les deux fichiers touchés ; 14/14, 5/5, 49396 ; phases 2..9 = 1200 ; sprites 15120/8398, inchangés.
    - Le banc s'arrête sur « budget epuise », avec Start seul comme avec `DBZ_PAD_SCRIPT="300:800,540:1020,542:0"` : aucun appel n'atteint la partie BLOCKED.
  - **Risque jusqu'à T5.6k.** Le bouchon renvoyait 0. Le corps lève maintenant une exception dès qu'`AnimCmd_AttSet` appelle `FUN_800438c0`, sauf en mode 1 sur une liste vide. Les deux bancs n'en font aucun en 900 images ; une partie plus longue, dans la fenêtre, peut en faire.

### ✅ T5.6h — FUN_800438c0, lot 2 : 0x80043E4C..0x800443BF (1 396 octets)

- Objectif : translittérer le deuxième bloc ; le reste lève BLOCKED.
- Fichiers : `VS_EXE/FighterCombat.cs`.
- Étapes : 1. Confirmer la coupe à la cible de branchement 0x800443C0, ou la déplacer à la plus proche sans dépasser P7. 2. Translittérer.
- Validation : build 0 erreur ; recette.
- Commit : `feat(vs): port FUN_800438c0, part 2`
- Note de validation (2026-09-15) :
  - **Coupe.** 0x800443C0 est une cible de branchement : `j 0x800443c0` à 0x80044610 y ramène la boucle d'arêtes. Le lot finit sur `sh $zero,52($s8)` à 0x800443BC.
  - **Corps.**
    - `g_groundCellNode` va au centre de la cellule courante.
    - Le filtre des nœuds : hors mode 1, la cellule courante ; puis 0x400 au plus d'origin en x, z et y, x et z étant dépliés à travers le repli de 16 bits dans le sens de delta.
    - Pour chaque face : le test de plan, le test de direction et les tableaux d'arêtes.
  - **Noms.** Les cases que Ghidra ne nomme pas prennent son nommage de pile, `local_XX` avec XX = 0xC8 moins le décalage s8. L'en-tête de la fonction donne leur correspondance avec les `iVar` et `sVar` de Ghidra.
  - **Sorties.** 0x800443C0 (en tombant), 0x80044878, 0x800448A4, 0x800448A8 et 0x800448C4 lèvent BLOCKED. Le `j 0x80045080` de 0x80043E54 n'est atteint par aucun branchement.
  - **Recette.** Build 0 erreur, sans avertissement dans `FighterCombat.cs` ; 14/14, 5/5, 49396 ; phases 2..9 = 1200 ; sprites 15120/8398, inchangés.

### ✅ T5.6i — FUN_800438c0, lot 3 : 0x800443C0..0x800448A7 (1 256 octets)

- Objectif : translittérer le troisième bloc ; le reste lève BLOCKED.
- Fichiers : `VS_EXE/FighterCombat.cs`.
- Étapes : 1. Confirmer la coupe à la cible de branchement 0x800448A8. 2. Translittérer.
- Validation : build 0 erreur ; recette.
- Commit : `feat(vs): port FUN_800438c0, part 3`
- Note de validation (2026-09-15) :
  - **Coupe.** 0x800448A8 est une cible de branchement : les filtres de nœuds de 0x80043F2C, 0x80044044, 0x80044120 et 0x80044184 y sautent. Le lot finit sur le `nop` de 0x800448A4, où sort la boucle de faces (`j` à 0x800441AC).
  - **Corps.**
    - Le test des arêtes.
    - Le paramètre du croisement (`-local_b4 / local_b0`), ses trois coordonnées et sa distance au carré ; chaque division lève ses `break 7` et `break 6` avant la division C#.
    - La mise à jour du coup le plus proche : `noHit`, `hitNode`, `local_28`, `hitDistSq`, `hitX`, `hitY` et `hitZ`.
    - La face suivante, `face` + 0x38.
  - **Sorties.** 0x800448A8 et 0x800448C4 lèvent BLOCKED. Les boucles de faces (0x80044194) et d'arêtes (0x800443C0) tournent désormais dans la fonction.
  - **Recette.** Build 0 erreur, sans avertissement dans `FighterCombat.cs` ; 14/14, 5/5, 49396 ; phases 2..9 = 1200 ; sprites 15120/8398, inchangés.

### ✅ T5.6j — FUN_800438c0, lot 4 : 0x800448A8..0x80044DFB (1 364 octets)

- Objectif : translittérer le quatrième bloc ; le reste lève BLOCKED.
- Fichiers : `VS_EXE/FighterCombat.cs`.
- Étapes : 1. Confirmer la coupe à la cible de branchement 0x80044DFC. 2. Translittérer.
- Validation : build 0 erreur ; recette.
- Commit : `feat(vs): port FUN_800438c0, part 4`
- Note de validation (2026-09-15) :
  - **Coupe.** 0x80044DFC est une cible de branchement (`beq` à 0x80044DE0) ; le lot finit sur `sh $v0,106($s8)` à 0x80044DF8.
  - **Corps.**
    - Le nœud suivant (`node->next`), qui revient au test de nœud nul de 0x80043EBC.
    - La fin de liste. Elle sort vers 0x80045080 quand un coup a été trouvé, en mode 1, ou quand delta n'a ni x ni z ; elle sort vers 0x80045084 après la cellule de fin.
    - Les distances de `walkX` et `walkZ` au prochain bord de cellule, `toCellEdgeX` et `toCellEdgeZ`.
    - Les pas droits, et le premier cas du pas en diagonale.
  - **DEVIATION.** `slopeZX`, `slopeXZ`, `endCellX`, `endCellZ`, `stepX` et `stepZ` sont déclarés en tête avec 0. C# exige une valeur sur les chemins où l'image laisse ces cases non écrites (le mode 1, et les pentes quand delta n'a pas à la fois x et z), et ces chemins ne les lisent jamais.
  - **Sorties.** 0x80044DFC (en tombant), 0x80044E04, 0x80044ED0, 0x80045024, 0x80045080 et 0x80045084 lèvent BLOCKED.
  - **Recette.** Build 0 erreur, sans avertissement dans `FighterCombat.cs` ; 14/14, 5/5, 49396 ; phases 2..9 = 1200 ; sprites 15120/8398, inchangés.

### ✅ T5.6k — FUN_800438c0, lot 5 : 0x80044DFC..0x8004512F (820 octets)

- Objectif : translittérer le dernier bloc et retirer le dernier BLOCKED de la fonction.
- Fichiers : `VS_EXE/FighterCombat.cs`.
- Étapes :
  1. Translittérer.
  2. Écrire une sonde de réflexion dans le scratchpad, sur le modèle du banc existant. Elle lance des segments contre la boîte d'un combattant et contre la dalle de sol, en mode 0 et en mode 1.
- Validation :
  - build 0 erreur ;
  - pour chaque segment de la sonde, le nœud renvoyé, le point de croisement et la distance égalent le calcul fait à la main ;
  - recette.
- Commit : `feat(vs): port FUN_800438c0, part 5`
- Note de validation (2026-09-15) :
  - **Corps.** Les autres cas du pas en diagonale (0x80044E04 et 0x80044ED0), l'ajout de 0x80 aux cellules sous -0x40, le retour à 0x80043E4C, puis la sortie. En mode 0, `FUN_80045a38` détache `g_groundCellNode` ; sans coup, la fonction rend 0 ; sinon `hit` reçoit le point et `SquareRoot0(hitDistSq)` dans `pad`, et la fonction rend `hitNode`. Il ne reste aucun BLOCKED dans la fonction.
  - **DEVIATION étendue.** `hitNode`, `hitX`, `hitY` et `hitZ` reçoivent aussi une valeur initiale C#. Ils ne sont lus que quand `noHit` est faux, et seuls leurs stockages de 0x80044828 le rendent faux.
  - **Sonde.** `scratchpad/t56k` est une console qui charge la DLL construite par réflexion ; le dépôt n'est pas touché. Chaque segment est calculé à la main à partir des coques de l'image : la dalle a deux triangles de normale (0, -10, 0), la boîte a x et z dans [-25, 25], y dans [-50, 0] et des normales de ±2500.
    - A (mode 0, liste vide) : la dalle, (100, 0, 50), distance 100 ; la tête est vide après.
    - B (mode 0, liste vide, pas droit vers la cellule (1, 0)) : la dalle, (600, 0, 100), distance 200.
    - C (mode 0, liste vide, pas en diagonale vers la cellule (1, 1)) : la dalle, (600, 0, 600), distance 283.
    - D (mode 1, liste vide) : 0 d'emblée, `hit` intact.
    - E (mode 1, boîte en (1000, 0, 2000), cellule (1, 3)) : la boîte, (975, -25, 2000), distance 75.
    - F (mode 1, la même ligne au-dessus de la boîte) : 0, `hit` intact.
    - G (mode 0, le segment de E) : la boîte, au même point ; la dalle est détachée, la tête pointe de nouveau la boîte et `box->prev` vaut 0.
    - Les sept correspondent. Témoin négatif : avec une distance attendue fausse pour A (`--negative`), la sonde signale 1 échec.
  - **Recette.** Build 0 erreur, sans avertissement dans `FighterCombat.cs` ; 14/14, 5/5, 49396 ; phases 2..9 = 1200 ; sprites 15120/8398, inchangés.
  - **Suite.** T5.6 est débloquée (O8).

### ✅ T5.6 — Coups, lot 1 : HitTestBoundNode

- Objectif : `AnimStreamOp_HitTestBoundNode` (1 180 octets), qui pose le bit 31 de `flagsB` quand un coup touche.
- Fichiers : `VS_EXE/AnimStreamOps.cs`, `VS_EXE/FighterCombat.cs`.
- Étapes : gabarit commun de la phase 5.
- Validation :
  - banc avec Start et attaque : `DeliverPendingHitEvent` est appelée, les contributions à la jauge sont non nulles, et la jauge centrale bouge ;
  - recette.
- Commit : `feat(vs): port the bound-node hit test so hits reach the gauge`
- Blocage (2026-09-15), voir O8 : `HitTestBoundNode` ne détecte un coup que si `FUN_800438c0` renvoie un pointeur non nul, et le portage n'a de cette fonction qu'un bouchon BLOCKED qui renvoie 0. Aucune tâche du plan ne la porte. Rien n'a été modifié pour T5.6. **Levé (2026-09-15)** : T5.6g à T5.6k ont porté `FUN_800438c0` en entier.
- Note de validation (2026-09-15) :
  - **Code.** `AnimStreamOp_HitTestBoundNode` est translittéré instruction par instruction dans `AnimStreamOps.cs` (1 180 octets, P7) et branché à l'entrée 16.
    - Le bit 31 de la liaison payload[0] est effacé ; la table de coups vient du mot +0x1C de la liaison payload[1] ; le nœud de la liaison payload[10] est isolé (next et prev sauvés, mis à 0, rétablis à la fin) ; la rotation autour de y va dans `MATRIX_80084ca4`.
    - Pour chaque entrée : le delta tourné, l'origine égale à la base plus le décalage tourné, puis `FUN_800438c0` en mode 1 sur la liste d'un seul nœud. Le premier coup pose le bit 31 et, selon les drapeaux, écrit le nœud touché, le point de coup avec sa distance, le croisement relatif à la base, et le delta moins ce croisement.
  - **Cadre.** `boundNodeList`, `local_98` et `local_90` passent par adresse. Une région de 0x90 octets à 0x807FFC98 garde la disposition du cadre depuis sp+24, juste sous le bloc d'`AnimCmd_AttSet` ; la classe a déjà un constructeur statique explicite (P2).
  - **Matrice.** Le SDK prend des objets MATRIX : la rotation est réécrite à 0x80084CA4, et la translation que charge `SetTransMatrix` est relue de là. `AnimCmdMesh.DAT_80084ca4` passe de `private` à `internal`, pour garder une seule déclaration de cette adresse.
  - **Banc avec Start et attaque** (`DBZ_PAD_SCRIPT="300:800,540:1020,542:0"`, 900 images, arrêt sur « budget epuise ») :
    - l'entrée 16 tourne 89 fois (9 fois quand elle était BLOCKED, T5.3) ;
    - le bit 31 de +0x134 est vu, `DeliverPendingHitEvent` est appelée 54 fois et `AddSlotGaugeContribution` 46 fois ;
    - la contribution du créneau 2 vaut 114, et `CtxCentralGauge` finit à 13308 ;
    - avant T5.6, `flagsB` restait à 0 en cumulé sur ce banc (T5.3), donc ni la racine B ni le semeur ne tournaient.
  - **Console.** Dans PCSX-Redux (slot 7, en combat), l'entrée 16 a été arrêtée sur son entrée (payload 0x80102DF2 : `07 03 00 04 0a 0b 01 0c 01 01 14 1e`, flux 0x0001B648), après `FUN_800438c0`, et au retour. La sonde `scratchpad/t56/replay` recopie dans le portage la mémoire lue à l'entrée, lance le gestionnaire, et compare 476 octets à ceux du retour.
    - Identiques : le mot de drapeaux (0x80000082), les mots de la liaison 4 ((10, -30, 0) puis 0x101), le nœud touché (0x0001B02C), le point de coup (957, -30, 0), le delta moins le croisement (60, 30, 0), les liens rétablis du nœud adverse et `MATRIX_80084ca4`.
    - Un seul octet diffère : la distance du coup, 35 dans le portage et 34 sur la console. La console a appelé `SquareRoot0` avec 1225 (a0 = 0x4C9 au retour), et celui du portage rend la racine entière exacte (O12).
    - L'état trouvé dans l'émulateur a été sauvé dans le slot 8, puis rechargé à la fin.
  - **O7.** Sur le banc avec attaque, le cumul de `flagsA` vaut maintenant 0x70302DDF, bit 0x100000 compris (0x7004000E en T5.3). Le banc ne dit pas quel enregistrement pose ce bit, donc T5.3 reste 🧪.
  - **Recette.** Build 0 erreur, sans avertissement dans les trois fichiers ; 14/14, 5/5, 49396 ; phases 2..9 = 1200 ; sprites 15120/8398, inchangés, puisque le banc de recette n'attaque pas.

### ✅ T5.7 — Coups, lot 2 : HitTestProximityLists

- Objectif : `AnimStreamOp_HitTestProximityLists` (1 192 octets).
- Fichiers : `VS_EXE/AnimStreamOps.cs`, `VS_EXE/FighterCombat.cs`.
- Étapes : gabarit commun de la phase 5.
- Validation : banc sans exception ; recette.
- Commit : `feat(vs): port the proximity-list hit test`
- Note de validation (2026-09-15) :
  - **Code.** `AnimStreamOp_HitTestProximityLists` est translittéré instruction par instruction dans `AnimStreamOps.cs` (1 192 octets, P7) et branché à l'entrée 8.
    - Même lancer que `HitTestBoundNode`, à travers les deux listes de `HitboxNode_ARRAY_80083c78` : les bits 0x60 de payload[10] choisissent la liste 0 (0x20), la liste 1 (0x40) ou les deux, chacune dans le mode de son indice.
    - Un coup sur le nœud de sol (`ownTaskNode` à -1) pose aussi 0x10000000 dans le mot de drapeaux.
    - Ses deux SVECTOR (sp+24 et sp+32) ont une région de 0x10 octets à 0x807FFC88, juste sous celle de `HitTestBoundNode`.
    - Le commentaire de `AnimCmdMesh.DAT_80084ca4` cite désormais ses deux utilisateurs.
  - **Banc avec Start et attaque** : arrêt sur « budget epuise » ; l'entrée 8 tourne 232 fois ; le cumul de `flagsB` vaut 0xB0040087, avec le bit 28 que pose un coup sur le sol (0xA0060087 après T5.6) ; `DeliverPendingHitEvent` est appelée 66 fois (54 après T5.6) et `AddSlotGaugeContribution` 46 fois ; `CtxCentralGauge` finit à 13308.
  - **Console.** Dans PCSX-Redux (slot 7), trois appels de l'entrée 8 ont été relevés après `FUN_800438c0`, tous des ratés : les deux combattants sont éloignés.
    - La sonde `scratchpad/t57/replay` rejoue le premier (payload 0x801045BE, drapeaux 0x56, liste 1 seule, flux 0x0001AF34) à partir de la mémoire lue à son entrée.
    - Les 980 octets comparés au retour sont identiques : les deux enregistrements de combattant, les têtes de liste, `g_groundCellNode` et `MATRIX_80084ca4`. Les deux SVECTOR du cadre valent (182, 0, 0) et (80, 0, 0), comme sur la console après l'appel.
    - Témoin négatif : avec un octet de matrice attendu faux (`--negative`), la sonde signale 1 écart.
    - Aucun appel avec coup n'a été capturé. La branche de coup est celle de `HitTestBoundNode`, rejouée en T5.6 ; le bit du sol n'est vu qu'au banc du portage.
    - L'état trouvé dans l'émulateur (slot 8) a été rechargé à la fin.
  - **Recette.** Build 0 erreur, sans avertissement dans les trois fichiers ; 14/14, 5/5, 49396 ; phases 2..9 = 1200 ; sprites 15120/8398, inchangés.

### ✅ T5.8 — Natives, lot 1

- Objectif : `AnimStreamOp_CallNative` (108 octets), `AnimStreamOp_CallNativeOnStream` (88), `SnapAttackEventToAttacker` (44), `SpawnFighterAfterimage` (260).
- Fichiers : `VS_EXE/AnimStreamOps.cs`, `VS_EXE/FighterCombat.cs`, et le fichier qui porte déjà les natives voisines si l'une y appartient.
- Étapes : gabarit commun de la phase 5 ; brancher les index de natives 20 à 25, dont trois sont déjà portées.
- Validation : banc sans exception ; recette.
- Commit : `feat(vs): port the native-call stream opcodes and two natives`
- Note de validation (2026-09-15) :
  - **Code.** `AnimStreamOp_CallNative` et `AnimStreamOp_CallNativeOnStream` sont translittérés dans `AnimStreamOps.cs` et branchés aux entrées 6 et 9 : les vingt gestionnaires sont portés.
    - Les deux lisent l'indice de native au mot de payload+6 et la donnée au mot de payload+2, plus `streamBase` quand elle est positive ou nulle, dans l'ordre de l'image. a0 vaut la liaison payload[0] pour l'entrée 6, et le flux pour l'entrée 9. Rien ne borne l'indice.
    - `FighterCombat.CallStreamNative` tient lieu de `jalr` : il aiguille sur l'adresse lue dans `PTR_FUN_80083c60` (0x80083C60, entrées 20 à 25) et lève une exception sur toute autre adresse. Une entrée 20 à 25 atteinte directement par `StepAnimStream` y passe aussi, avec (payload, flux) comme dans l'image.
    - `SpawnFighterAfterimage` et `SnapAttackEventToAttacker` sont portés dans `FighterCombat.cs`, et les trois natives déjà portées sont branchées (`FUN_80055dc0`, `FUN_80055c6c`, `SceneTransition.FUN_80055dfc`). `SpawnAttackEventFromStream` (native 21) reste BLOCKED jusqu'à T5.9.
    - L'en-tête de `EffectSystem.FUN_80042f74` disait « zéro appelant » : deux natives l'appellent, `SnapAttackEventToAttacker` (jal à 0x80043298) et `SpawnAttackEventFromStream` (jal à 0x80043384). Il est corrigé.
  - **Mesure.** Une sonde temporaire (lignes sur stderr, retirées ensuite ; `git diff --stat` identique avant et après) compte les appels sur les deux bancs, avec les mêmes chiffres :
    - 1 349 appels de native, autant que les entrées 6 (1 275) et 9 (74) réunies ;
    - native 20 : 1 136 ; 21 : 74 (BLOCKED) ; 22 : 84 ; 23 : 4 ; 24 : 51 ; 25 : aucun ;
    - les quatre appels de `SpawnFighterAfterimage` prennent un enregistrement (retour 256).
  - **Témoin de sprites.** Il passe de 15120/8398 à 15140/8418 sur la recette, et de 15120/8281 à 15140/8301 sur le banc avec attaque. La sonde attribue tout l'écart aux images rémanentes : `UpdateAfterimagesTask` dessine 20 fois, pour 20 appels et 20 quads du dessineur, soit les cinq images du décompte de chacun des quatre enregistrements. T6.1 met à jour le texte de la recette.
  - **Banc avec Start et attaque** : arrêt sur « budget epuise », sans exception. Coups et jauge inchangés : entrée 16 89 fois, entrée 8 232 fois, `DeliverPendingHitEvent` 66, `AddSlotGaugeContribution` 46, `CtxCentralGauge` 13308, cumul de `flagsB` 0xB0040087.
  - **Non exercé.** Aucun banc n'atteint la native 25, car aucun événement d'attaque n'est créé (`CreateAttackEventTask` 0). `SnapAttackEventToAttacker` et `FUN_80042f74` ne tournent donc pas encore dans le portage ; T5.9 porte le créateur d'événements.
  - **Recette.** Build 0 erreur, sans avertissement dans les trois fichiers ; 14/14, 5/5, 49396 ; phases 2..9 = 1200 ; sprites 15140/8418.

### ✅ T5.9a — Tâches d'événement d'attaque : les quatre corps manquants

- Objectif : `FUN_80042854` (340 octets), `FUN_80042bf8` (316), `FUN_80042d34` (272) et `FUN_80042e44` (304), les entrées des tâches que `SpawnAttackEventFromStream` crée pour les valeurs 0x1B, 8, 1 et 2 de `spawnData[0]` (O2).
- Fichiers : `VS_EXE/FighterCombat.cs`, après `UpdateAttackEventTask` ; `docs/types/DbzLegendsTypes.h` et la structure `AttackEventRecord` de Ghidra (D4).
- Étapes : gabarit commun de la phase 5. Les quatre ont la forme d'`UpdateAttackEventTask`, déjà porté : même enregistrement de 0xC0 octets, flux avancé seulement hors pause de la VM, dessin par `DrawSpriteGroup`, suppression de la tâche par elle-même. Leur branchement à `CreateTask` vient avec T5.9.
- Validation : build ; recette inchangée, puisque rien ne les appelle avant T5.9.
- Commit : `feat(vs): port the four attack-event task bodies`
- Note de validation (2026-09-15) :
  - **O2.** La table de sauts de `SpawnAttackEventFromStream` (29 mots à 0x80020710, garde `spawnData[0] - 1 < 0x1D`) donne cinq entrées : 1 `FUN_80042d34`, 2 `FUN_80042e44`, 8 `FUN_80042bf8`, 0x1B `FUN_80042854`, 0x1D `UpdateAttackEventTask`. Les 24 autres mots pointent sur le retour, 0x8004357C. Seul `UpdateAttackEventTask` avait un corps C#.
  - **Code.** Les quatre corps sont translittérés dans `FighterCombat.cs`, après `UpdateAttackEventTask`, sans appelant jusqu'à T5.9. Chacun lit son enregistrement au +8 de `g_CurrentTask`, fait avancer le flux hors pause de la VM (bit 0 de `DAT_800b305a`), dessine par `DrawSpriteGroup` et se supprime quand le demi-mot +4 vaut 0 :
    - `FUN_80042854` recalcule +0x7E par `LookupSpriteCell` (`EffectSystem.FUN_80045b70`) avant et après le flux, et en tire les drapeaux de dessin ;
    - `FUN_80042bf8` fait de même avec `FUN_80045af0`, sans drapeaux ;
    - `FUN_80042d34` ne fait que le flux et le dessin ;
    - `FUN_80042e44` prend son échelle à +0xB4/+0xB8, et se supprime aussi quand l'octet pointé par +0x98 diffère de +0x7F.
  - **a0 à l'entrée d'une tâche.** `ExecuteTaskList` appelle la tâche (`jalr` à 0x800537A0) avec a0 = le demi-mot de drapeaux du nœud (+0x02, `lhu` à 0x80053708). Quand la VM est en pause, `FUN_80042854` et `UpdateAttackEventTask` passent ce mot comme drapeaux de dessin (tranche de délai `sll v0, a0, 16`). Le portage le lit donc. `UpdateAttackEventTask` le supposait non initialisé et passait 0 ; ce lot le corrige.
  - **Types (D4).** `AttackEventRecord` gagne `field_7f`, `binding_98`, `field_ac`, `field_b0`, `scaleX` et `scaleY`, dans Ghidra et dans `DbzLegendsTypes.h`, à la place de `pad_7f`, `pad_98` et `pad_ac`. Les autres champs gardent offset, taille et type ; la structure reste empaquetée, de 0xC0 octets, associée à l'archive `DbzLegendsTypes`, que l'auteur resynchronise. La décompilation de `SpawnAttackEventFromStream` affiche les nouveaux noms.
  - **Banc avec Start et attaque** : arrêt sur « budget epuise », sans exception, compteurs inchangés. Aucun événement d'attaque n'est créé, donc aucun des quatre corps ne tourne encore.
  - **Recette.** Build 0 erreur, sans avertissement dans `FighterCombat.cs` ; 14/14, 5/5, 49396 ; phases 2..9 = 1200 ; sprites 15140/8418, inchangés.

### ✅ T5.9 — Natives, lot 2 : SpawnAttackEventFromStream

- Objectif : `SpawnAttackEventFromStream` (744 octets).
- Fichiers : `VS_EXE/FighterCombat.cs`, le fichier des événements d'attaque du portage (O2) ; les commentaires de `VS_EXE/EffectSystem.cs` et `VS_EXE/BattleScene.cs` ; l'affichage de `Validation/VsBootDiagnostic.cs`.
- Étapes :
  1. Vérifier O2 : fait, voir T5.9a.
  2. Appliquer le gabarit commun de la phase 5.
- Validation : banc avec attaque : événement d'attaque créé ; recette.
- Commit : `feat(vs): port SpawnAttackEventFromStream`
- Note de validation (2026-09-15) :
  - **Code.** `SpawnAttackEventFromStream` est translittéré dans `FighterCombat.cs`, avant `CreateAttackEventTask`, et branché comme native 21 dans `CallStreamNative` : plus aucune native n'est BLOCKED.
    - `spawnData[0]` choisit l'entrée par la table de 0x80020710. Le lanceur enregistre l'entrée choisie par `TaskSystem.RegisterCallback`, puis crée la tâche comme `CreateAttackEventTask` (id 0, liste 0xB, 0xC0 octets).
    - L'enregistrement est rempli dans l'ordre de l'image, avec les champs typés en T5.9a. La paire d'échelle du type 2 peut venir de `DAT_8008d53c` : le portage lit le champ `BattleScene.DAT_8008d53c`, puisque la seule écriture de l'image (0x8003569C, dans `FUN_80035030`) y est portée et que le mot initial de l'image vaut 0.
    - Deux compteurs de diagnostic (`DiagSpawnAttackEventCalls`, `DiagSpawnAttackEventTasks`) sont affichés par `--diag-vs`. Les commentaires de `EffectSystem.FUN_80042f74` et de `BattleScene.DAT_8008d53c` citent le nouveau lecteur.
  - **Banc avec Start et attaque** : arrêt sur « budget epuise », sans exception.
    - La native 21 tourne 58 fois et crée 58 tâches : type 1 8 fois, type 8 35 fois, type 0x1D 15 fois. Les types 2 et 0x1B n'apparaissent pas, donc `FUN_80042e44` et `FUN_80042854` ne sont pas encore exercés.
    - `UpdateAttackEventTask`, qui ne tournait jamais, tourne 160 fois et appelle `FUN_8004ee48` (racine A) 3 fois.
    - Le combat change : `CtxCentralGauge` 13776 (13308 avant), `DeliverPendingHitEvent` 51 (66), `AddSlotGaugeContribution` 37 (46), positions et commandes de l'IA différentes.
  - **Mesure.** Une sonde temporaire (lignes sur stderr ; empreinte SHA-1 de `FighterCombat.cs` et `git diff --stat` identiques avant et après) donne les mêmes chiffres sur les deux bancs :
    - natives : 20 1 167 fois, 21 58, 22 43, 23 aucune, 24 37, 25 56 ; `SnapAttackEventToAttacker` fait donc tourner `FUN_80042f74`, que le lanceur appelle aussi 15 fois (octet 2 égal à 3) ;
    - dessins des tâches d'événement : `UpdateAttackEventTask` 160 appels et 160 quads, `FUN_80042bf8` 220 et 220, `FUN_80042d34` 81 et 122.
  - **Témoin de sprites.** Il passe de 15140/8418 à 15581/8900 sur la recette, et de 15140/8301 à 15581/8783 sur le banc avec attaque, soit +441 appels et +482 quads. Les tâches d'événement en dessinent +461 et +502 ; les −20 restants sont les quatre images rémanentes de T5.8, que plus rien ne crée (native 23 : aucun appel).
  - **Recette.** Build 0 erreur, sans avertissement dans les fichiers touchés ; 14/14, 5/5, 49396 ; phases 2..9 = 1200 ; sprites 15581/8900.

---

## Phase 6 — Clôture

### 🧪 T6.1 — Recette et vérification dans la fenêtre du jeu

- Objectif : mettre à jour les témoins de la recette, puis obtenir la validation manuelle de l'auteur.
- Fichiers : `custom-tools/scripts/vs_acceptance.sh`, ce plan, `ai-agent/README.md`.
- Étapes :
  1. Relancer la recette, et mettre à jour les témoins qui ont changé en notant pourquoi.
  2. Demander à l'auteur de lancer TITLE → SELECT → VS dans la fenêtre du jeu.
- Validation : recette verte ; confirmation de l'auteur, la tâche restant en 🧪 jusque-là.
- Commit : `test(vs): update the VS acceptance witnesses after the rendering fixes`
- Note de validation (2026-09-15) :
  - **Recette relancée** : build 0 erreur ; 14/14, 5/5, 49396 ; phases 2..9 = 1200 ; sprites 15581/8900.
  - **Témoins mis à jour** dans `vs_acceptance.sh` :
    - sprites 15120/7198 devient 15581/8900. Le témoin est passé à 15120/8398 avec les corps des combattants (T5.1), à 15140/8418 avec les images rémanentes (T5.8), puis à 15581/8900 avec les tâches d'événement d'attaque, moins les images rémanentes que plus rien ne crée (T5.9) ;
    - l'appui de la recette, `DBZ_PAD_PRESS_MASK=0x0800`, est Start et non R1 (`PadInputBackend.Start = 0x0800`, `R1 = 0x0008`). Le commentaire et le bandeau le disent maintenant.
  - **Reste** : l'auteur lance TITLE → SELECT → VS dans la fenêtre du jeu. La tâche reste en 🧪 jusqu'à sa confirmation.

---

## Points ouverts

À trancher pendant l'exécution, ou à remonter en ⚠️ Blocked si la réponse manque.

| Réf | Sujet | Tâche concernée |
|---|---|---|
| O1 | **Résolu en T4.4.** Propriétaire et rôle de `DAT_80084578`, `DAT_8008457a` et `DAT_800845d0`. Réponse : paires (x, y) de l'ancre des groupes de six quads ; `FUN_8005a104` lit la paire 0 (136, -112) et reste le seul lecteur dans le code désassemblé. Les trois constantes sont déclarées dans `BattleManager.cs`. Détail dans la note de T4.4. | T4.4 |
| O2 | **Résolu au début de T5.9.** `SpawnAttackEventFromStream` crée une tâche de 0xC0 octets sur la liste 0xB, dont l'entrée dépend de `spawnData[0]` : 1 `FUN_80042d34`, 2 `FUN_80042e44`, 8 `FUN_80042bf8`, 0x1B `FUN_80042854`, 0x1D `UpdateAttackEventTask` ; toute autre valeur ne crée rien. Seul `UpdateAttackEventTask` avait un corps dans le portage : le plan est étendu par T5.9a, qui porte les quatre autres. | T5.9, T5.9a |
| O3 | Dans la fenêtre du jeu, une bande de sol reste visible, alors que le banc sans fenêtre n'en montre aucune. Cet écart n'est pas expliqué ; le reconfirmer après T2.1. | T2.1, T6.1 |
| O4 | La région `RAM_local_a8` de `MemoryCard` (0x807FFF40, 64 octets, `MemoryCard.cs:269-271`) est contenue dans le tampon de jauge de `BattleManager` (0x807FFEC0..0x807FFFBF, `BattleManager.cs:4470`). Si l'initialiseur de `MemoryCard` tourne, sa région répond pour les 0x40 octets du milieu du tampon ; mesuré avec tous les initialiseurs forcés, les empreintes des deux régions divergent. Le combat n'atteint pas `MemoryCard`. À corriger avant de passer par les écrans de carte mémoire : quelle adresse lui donner ? | T2.2, hors combat |
| O5 | Seul `PsxHeap` libère une région (`LibGpu.RamRelease` en `PsxHeap.cs:65` et `:84`). Les régions enregistrées par TITLE.EXE et SELECT.EXE restent donc dans la table quand VS.EXE démarre dans la fenêtre du jeu, alors que le banc démarre directement dans VS.EXE. Vérifier si l'une d'elles recouvre une adresse de VS.EXE ; c'est une piste pour O3. | O3, T6.1 |
| O6 | La plage 0x80058CC0..0x800594B3 de VS.EXE (2 036 octets, entre `BuildSlotDigitQuads` et `FUN_800594b4`) n'est pas désassemblée dans Ghidra, et un balayage de l'image ne trouve rien qui l'atteigne. Elle porte des prologues à 0x80058CC0 et 0x8005932C, n'appelle rien, lit les tables d'ancrage de T4.4 et ctx+0x2C2C..0x2C44, écrit ctx+0x2C50/0x2C5C, et touche d'autres décalages du contexte jusqu'à 0x2CC8. Le portage n'en a pas besoin, puisque rien ne l'exécute. Faut-il la désassembler et la typer dans le plan d'analyse Ghidra ? Au passage, ReVa signale aussi du code sans fonction définie à 0x8003CDE4. | Plan d'analyse Ghidra |
| O7 | Le critère de T5.3 (bit 0x100000 de `flagsA` posé par `ModifyBinding` pendant une attaque) ne peut pas être observé avant T5.6. Dans le flux d'attaque, le OU suit `HitTestBoundNode` et un `BranchIf` sur le bit 31 de `flagsB`, et au banc, `HitTestBoundNode` est atteint 9 fois mais reste BLOCKED. À revérifier en T5.6 ; T5.3 reste 🧪 jusque-là.<br>**Revérifié (T5.6)** : le cumul de `flagsA` contient maintenant le bit 0x100000 (0x70302DDF, contre 0x7004000E en T5.3). Le banc ne compte pas les OU par enregistrement : l'attribution à `ModifyBinding` reste à mesurer, et T5.3 reste 🧪. | T5.3, T5.6 |
| O8 | `HitTestBoundNode` (T5.6) et `HitTestProximityLists` (T5.7) ne détectent un coup que si `FUN_800438c0` renvoie un pointeur non nul. Or le portage n'a de cette fonction qu'un bouchon BLOCKED qui renvoie 0 (`AnimCmdEffects.cs:1351`) ; un troisième appelant est à 0x8003D1A0. Elle couvre 0x800438C0..0x8004512F (un seul `jr ra`, à 0x80045128), soit environ 6 250 octets et 481 lignes décompilées. Ghidra la type `undefined4 *FUN_800438c0(int *, ushort *, ushort *, undefined2 *, int)` ; ses appelés sont `FUN_80045998` et `FUN_80045a38` (déjà portés) et `SquareRoot0`. Aucune tâche du plan ne la porte, et elle dépasse P7. Décision de l'auteur (D5) : l'analyser d'abord, en T5.6a (ses types) puis T5.6b (l'impact sur les autres signatures et les structures voisines) ; sa translittération n'est pas planifiée pour l'instant. T5.6a a montré que ce n'est pas une résolution de zone d'attaque mais une coupe par segment à travers une liste de proximité.<br>**Mise à jour (D6)** : la translittération est planifiée en cinq lots, T5.6g à T5.6k, et T5.6 reste ⚠️ jusqu'au dernier.<br>**Résolu (T5.6k)** : la fonction est translittérée en entier dans `FighterCombat.cs`, et une sonde a vérifié sept segments ; T5.6 est débloquée. | T5.6, T5.6g à T5.6k, T5.7 |
| O9 | Trois fonctions de VS.EXE n'ont pas de définition dans Ghidra, aux prologues 0x8003FF80, 0x80040184 et 0x8004059C. Un balayage de l'image ne trouve ni appel ni pointeur vers 0x80040184.<br>• 0x80040184 construit jusqu'à 256 nœuds (`HitboxNode` depuis T5.6c), pris de 0x3C en 0x3C à 0x800B35DC, et les pousse sur la liste 0 (0x80083C78). Il lit une table d'entrées de 8 octets (coque, sorte) et une liste de placements (compte, puis entrées de 6 octets : indice, x, z). La sorte 2 ajoute trois nœuds qui couvrent un carré de 2 × 2 cellules, reliés au premier par l'octet +0x1A (4, puis -1, -2 et -3). Il crée ensuite la tâche 0x8003FF80.<br>• Cette tâche dessine chaque objet (`FUN_80051758` avec `rot`, puis `FUN_80051920` sur le bloc désigné par le mot qui précède la coque).<br>• Quand l'octet de tampon d'un nœud est non nul, la tâche reporte ce tampon sur le premier nœud de l'objet. Pour le premier nœud lui-même, elle le détache (`FUN_80045a38`) et appelle 0x8004059C, qui crée une tâche.<br>Faut-il créer ces fonctions et typer ces enregistrements dans le plan d'analyse Ghidra, comme le demande O6 pour son code ?<br>**Réponse (D6)** : l'auteur a créé les trois fonctions ; le typage du décor est la tâche T5.6e. | T5.6e |
| O10 | Une fois `CollisionFace`, `CollisionHull`, `ProximityNode` et `ProximityList` déplacés dans l'archive :<br>• (a) Faut-il retyper, dans `FighterRecord`, `listNext`, `listPrev`, `hitTargetLink` et `opponentListLink` en `ProximityNode *`, et `hitHullTable` en `CollisionHull *` ?<br>• (b) Faut-il plutôt enchâsser un `ProximityNode` à +0xF8 ? Cela renommerait `pos`, `rot`, `cellX` et leurs voisins dans tout Ghidra, alors que rien ne montre encore que +0x124..+0x133 appartiennent au nœud.<br>• (c) Faut-il typer les globaux 0x80083C78, 0x80101BA4 et 0x800B35DC dès maintenant, ce qui change leurs étiquettes Ghidra, ou lors de la translittération de `FUN_800438c0`, en même temps que les noms C# (D3) ?<br>**Réponse (D6)** :<br>• (a) oui, c'est T5.6d ;<br>• (b) non ;<br>• (c) `DAT_80083c78` est typé à la demande de l'auteur (T5.6c), avec le tableau du décor, et 0x80101BA4 attend la translittération. | T5.6c, T5.6d |
| O11 | **Les noms du décor (bloque T5.6e).** Les « particules » de GAME.EXE (`ParticleNodeEntry`, `ParticleNodeList`, `g_particleArray`, `RenderAndUpdateParticles`, `CreateParticleEffect`) sont des objets de décor :<br>• des maillages de STGxMD.B posés en x/z, chacun avec une coque de collision ;<br>• détruits quand un coup les tamponne ;<br>• qui laissent trois débris et un son. La tâche de débris `FUN_80040684` a un contexte de 0x80 octets : le nœud, trois rotations, trois positions, trois échelles et un compteur d'images.<br>Faut-il renommer ces types et fonctions, par exemple en `StagePropPlacement`, `StagePropList`, `g_stagePropNodes`, `UpdateStageProps`, `CreateStagePropBreakEffect` et `StagePropBreakEffect` ? Ou faut-il garder les noms « Particle » et ne corriger que les dispositions ?<br>Par ailleurs, `docs/STG_MD_FILE_FORMAT_ANALYSIS.md` lit la sorte 2 comme un maillage animé, alors que le code en fait un objet étalé sur 2 × 2 cellules.<br>**Réponse (D7)** : renommer en StageProp. T5.6e applique ces noms dans les deux programmes, et `docs/STG_MD_FILE_FORMAT_ANALYSIS.md` lit désormais la sorte 2 comme un objet de 2 × 2 cellules. | T5.6e |
| O12 | **`SquareRoot0`, portage contre console.** `LibGte.SquareRoot0` (sous-module PsxSdkMonogame) rend la racine entière exacte, et son en-tête admet un écart d'une unité avec la table de la console. T5.6 le mesure : la console rend 34 pour 1225, le portage 35. Cette valeur finit dans `hit->pad` de `FUN_800438c0`, puis dans la liaison 11 du combattant. Faut-il reproduire la table de la console dans le SDK ? | T5.6, T5.7 |

## Hors périmètre

- La caméra, conforme à la console.
- Les tâches d'effets créées par adresse sans corps (`EffectSystem.cs:1407`, `:1447`), les écrans de fin de manche et de sauvegarde, et libsnd.
- Le plan d'analyse Ghidra (`vs-exe-ghidra-analysis-tasks.md`), qui continue à part.
- Toute modification du sous-module `custom-tools/PsxSdkMonogame`.
