# Plan agent IA — VS.EXE : terminer l'analyse Ghidra par très petits lots

Plan d'exécution du chantier dont la méthode est décrite dans [VS_EXE_STRUCTURES.md](../../docs/tasks/VS_EXE_STRUCTURES.md).
Les décisions D1 → D6 ci-dessous ont été arbitrées avec l'auteur (2026-09-08 et 2026-09-15) : **ce plan les applique, il ne les rediscute pas**.

Ce fichier doit être mis à jour pendant le travail : l'icône au début de chaque tâche indique son statut courant.

> **Quand écrire un plan** : dès que le travail demande plus d'un commit. En dessous, exécution directe avec le rapport de fin de tâche.
> **Avant d'écrire le plan** : poser toutes les questions en une seule fois ; ne rien inventer, ne rien supposer.
> **Après approbation** : exécution autonome, tâche par tâche ; arrêt uniquement sur ⚠️ Blocked.

## Objectif

Finir, dans le programme Ghidra `/VS.EXE`, ce qui empêche encore de lire le code du jeu : corriger les deux types faux,
créer les fonctions que Ghidra n'a pas reconnues, typer les contextes de tâche, nommer et typer les fonctions `FUN_`
restantes, nommer les globaux lus par le jeu et les champs anonymes des enregistrements. Chaque nom décisif est repris
dans le portage C# et chaque type est reflété dans `docs/types/DbzLegendsTypes.h`. Un lot = une tâche = un commit.

## État vérifié du dépôt (2026-09-15)

- Branche de départ `main` à `b462959 update ghidra` ; seul fichier non suivi : `.serena/` (`git status --short`), à ne jamais indexer.
- La connexion MCP de ReVa échoue au démarrage de session, mais son endpoint répond (`curl http://127.0.0.1:8080/mcp/message` → HTTP 400) ; un client JSON-RPC sur cet endpoint pilote les 88 outils.
- `/VS.EXE` compte 308 fonctions dans le code du jeu (0x80020000..0x800632C4), dont 181 encore `FUN_` et 178 au prototype par défaut (`get-functions` en mode verbose).
- `AttackEventRecord` mesure 0xC4 dans l'archive alors que `CreateAttackEventTask` appelle `CreateTask(UpdateAttackEventTask, 0, 0xb, 0xc0, …)` : le champ `vmBindings` y est déclaré deux fois (dans `AnimStreamHeader`, 0x10 octets, et juste après).
- `BattleContext` mesure 0x2D64 alors que sa tâche est créée avec 0x3034 octets (`BattleState.cs:29`) et que `RunBattleRound` écrit `ctx[0x1816]`, soit +0x302C.
- 60 blocs de code atteints par pointeur ne sont pas des fonctions : 23 cibles de la table de la VM d'animation (0x80083C10), 19 de la table de la VM de script (0x800822F4), 10 points d'entrée de tâche, 8 callbacks (`get-undefined-function-candidates`, puis vérification d'appartenance aux fonctions).
- 8 contextes de tâche sans type : tailles 0x7C, 0xC, 0xC, 0x5C, 4, 0x58, 0x60 et 0x194 (appels à `CreateTask` décompilés).
- 914 globaux `DAT_`/`PTR_` sont lus par le code du jeu, pour 3 352 références (`find-cross-references` sur chaque symbole).
- Champs anonymes : `FighterRecord` 66, `AttackEventRecord` 22, `SlotRecord` 4, `BattleContext` 4 zones couvrant 96 % de sa taille (`get-structure-info`).
- 5 types restent dans la catégorie `/` du programme au lieu de l'archive : `AnimStreamHeader`, `BattleContext`, `FighterAuraRecord`, `SlotRecord`, `TaskNode`.
- Aucun projet de test ne couvre le portage VS_EXE : `TestStgLoader.csproj` ne compile que `StgMdLoader.cs`.
- Pas d'`AGENTS.md` à la racine ; les règles du dépôt sont dans `.github/copilot-instructions.md`.

## Décisions verrouillées

| Réf | Décision |
|---|---|
| D1 | Le périmètre est VS.EXE seulement (auteur, 2026-09-15). |
| D2 | Travail par très petits lots, un commit à chaque lot (auteur, 2026-09-15). |
| D3 | Les types vont dans l'archive `DbzLegendsTypes`, pas dans un dossier du programme (auteur, 2026-09-08). |
| D4 | Modifier Ghidra lui-même ; `docs/types/DbzLegendsTypes.h` n'en est que le miroir texte (auteur, 2026-09-08). |
| D5 | Renommer structures, variables et fonctions dans Ghidra ET dans le C# quand la preuve est certaine (auteur). |
| D6 | Analyser les structures avant de s'appuyer sur les fonctions qui les prennent (auteur, 2026-09-08). |
| D7 | Écrans de sauvegarde `RunSaveScreenTask` (0x8002B1B8) et `RunSpSaveScreenTask` (0x8002ECC0) : le portage C# écrit la répartition de leurs dix états comme un switch ; Ghidra sera corrigé plus tard, voir O3 (auteur, 2026-09-15). |

Arbitrages de l'agent, à valider par l'auteur :

| Réf | Point |
|---|---|
| P1 | Ordre : types faux, code hors fonction, contextes de tâche, fonctions `FUN_`, globaux, champs. |
| P2 | Un nom n'est posé que sur un rôle prouvé (appelé typé, écrivain, consommateur, borne, index de table, créateur) ; sinon le nom par défaut reste et le rôle probable va dans un commentaire. |
| P3 | Taille d'un lot : 4 fonctions ou 2 400 octets de code, 10 globaux, 4 champs. |
| P4 | Tant que la connexion MCP échoue, Ghidra est écrit par le client JSON-RPC ; chaque écriture est relue. |

## Règles d'exécution pour l'agent

- **Branche dédiée `analysis/vs-exe-ghidra`**, créée depuis `main`. Ne jamais committer sur `main`.
- **Une seule tâche à la fois.** Avant de commencer une tâche, remplacer son icône `⏳` par `🚧`. À la fin, lancer la validation indiquée, remplacer l'icône par `✅`, `🧪` ou `⚠️`, ajouter une courte note de validation sous la tâche, puis **créer un commit dédié** qui inclut la mise à jour de ce fichier.
- **Un commit par tâche**, atomique et compilable, message en anglais au format `type(area): summary`. Le message suggéré est donné dans chaque tâche.
- **Ne jamais pousser.** Le merge sur `main` reste une décision humaine.
- **Ne rien inventer** : un décalage se confirme sur l'instruction (piège des demi-mots), un nombre d'arguments sur les octets de l'appelant, slot de délai compris ; un nom se prouve par un rôle. Sinon : passer la tâche en ⚠️ Blocked, écrire la question dans « Points ouverts », et **s'arrêter**.
- **Types** : un type de l'archive se met à jour sur place par `parse-c-structure` sous son nom ; un type nouveau naît dans la catégorie `/` et l'auteur le déplace dans l'archive. Le miroir `docs/types/DbzLegendsTypes.h` change dans le même commit que le type.
- **Build obligatoire** dès que du C# est touché : `dotnet build custom-tools/DbzLegendsAnalyser/DbzLegendsRemaster/DbzLegendsRemaster.csproj` sans erreur, puis `python custom-tools/scripts/check_function_addresses.py` (invariant tenu). Si le build est impossible, la tâche reste 🧪 avec la raison écrite.
- Si une vérification manque (Ghidra injoignable, relecture impossible), utiliser `🧪 Needs testing` et noter précisément ce qui manque.
- **Ne jamais laisser une tâche en 🚧** à la fin d'une session.
- **Ne jamais indexer** `ghidra/` (base ouverte, commitée par l'auteur) ni `.serena/` : `git add` fichier par fichier, jamais `git add -A` ni `git add .`.
- **Langue** : ce plan en français ; code, messages de commit, docs de `docs/` en anglais.

## Légende des statuts

- ⏳ Todo : pas encore commencé.
- 🚧 In progress : en cours de modification locale.
- 🧪 Needs testing : code écrit, validation incomplète ou en attente.
- ✅ Done : code validé, build/tests OK, commit effectué.
- ⚠️ Blocked : bloqué par une erreur non résolue ou une décision manquante.

## Validation globale

- `dotnet build custom-tools/DbzLegendsAnalyser/DbzLegendsRemaster/DbzLegendsRemaster.csproj` : 0 erreur.
- `python custom-tools/scripts/check_function_addresses.py` : invariant tenu.
- Inventaire Ghidra refait : aucun bloc de code atteint par table hors fonction ; tailles des types égales à celles de leurs créateurs ; chaque `FUN_`, `DAT_` ou champ restant a sa raison écrite.

---

## Phase 0 — Plan

### ✅ T0.1 — Écrire le plan, le modèle et l'index

- Objectif : ce fichier, `ai-agent/plan-template.md` et `ai-agent/README.md`.
- Fichiers : `ai-agent/tasks/vs-exe-ghidra-analysis-tasks.md`, `ai-agent/plan-template.md`, `ai-agent/README.md`.
- Étapes :
  1. Copier le modèle fourni avec le skill `plan`.
  2. Écrire le plan à partir de l'inventaire vérifié du 2026-09-15.
  3. Ajouter le plan à l'index.
- Validation : les trois fichiers existent ; aucune modification hors `ai-agent/`.
- Commit : `docs(ai-agent): plan the VS.EXE Ghidra analysis in small batches`
- Note de validation : trois fichiers créés sous `ai-agent/` ; 227 tâches générées depuis l'inventaire du 2026-09-15 ; rien d'autre modifié.

---

## Phase 1 — Les deux types faux

### ✅ T1.1 — AttackEventRecord : retirer le vmBindings dupliqué

- Objectif : ramener le type à 0xC0 octets pour que chaque champ tombe sur son décalage réel.
- Sources : Ghidra `/VS.EXE` (`AttackEventRecord`, `CreateAttackEventTask` @ 0x80043598, `UpdateAttackEventTask`). Fichiers : `docs/types/DbzLegendsTypes.h`.
- Étapes :
  1. Supprimer le champ `vmBindings` qui suit `anim` dans l'archive et dans le miroir.
  2. Relire la décompilation du créateur : `attackerTaskNode = g_CurrentTask`, `anim.vmBindings = &binding_80`, liaisons vers +0x10, +0x40, +0x48, +0x60, +0x78, +0x7E, +0x70, +0x50, +0x58, +0x7C.
- Validation : taille 0xC0 ; décompilation du créateur cohérente avec l'étape 2.
- Commit : `fix(types): drop AttackEventRecord's duplicated vmBindings so its fields land on their offsets`
- Note de validation : `parse-c-structure` a mis le type à jour dans l'archive, taille 0xC0 ; `CreateAttackEventTask` se lit sans décalage (`attackerTaskNode = g_CurrentTask`, `eventFlags = 0x4000000`, `anim.vmBindings = &binding_80`, dix liaisons vers `field_10`, `pos`, `rot`, `velocity`, `eventFlags`, `spriteCell`, `targetTaskNode`, `field_50`, `field_58`, `speed`) ; `UpdateAttackEventTask` lit `spriteCell`, `spriteGroup` et `drawDepth` à leur place. Aucun C# touché.

### ✅ T1.2 — BattleContext : taille du créateur et contexte de RunBattleRound

- Objectif : `BattleContext` de 0x3034 octets, ses champs de queue prouvés, et `RunBattleRound` qui lit son contexte typé.
- Sources : Ghidra `/VS.EXE` (`main`, `FUN_80055e3c`, `RunBattleRound`). Fichiers : `docs/types/DbzLegendsTypes.h`.
- Étapes :
  1. Étendre le type à 0x3034 octets ; déclarer seulement les champs de queue dont un accès est lu dans l'image.
  2. Typer la variable `ctx` de `RunBattleRound` en `BattleContext *` et relire les accès à +0x2D60 et +0x302C.
- Validation : taille 0x3034 ; aucun accès de `RunBattleRound` hors du type.
- Commit : `fix(types): size BattleContext from its creator and type RunBattleRound's context`
- Note de validation : taille 0x3034 ; queue déclarée depuis un balayage de l'image (257 accès à un déplacement de 0x2D60..0x3033, dont ceux de `RunBattleRound`, `RunBattleManagerFrame`, `InitCentralGaugeBar`, `UpdateCentralGaugeBar`, `FUN_80036a64`, `FUN_80035030`, `FUN_800594b4`, `FUN_80055ee0`, `FUN_8005cf78`) ; `ctx` de `RunBattleRound` typé ; +0x302C nommé `gaugeBalance` (somme équipe A moins équipe B, bornée à ±30000, 14 accès lus). Le type reste dans la catégorie `/` du programme (O1). Commentaire du portage corrigé dans `BattleState.cs` (+0x3030 existe) ; build et vérificateur relancés.

### ✅ T1.3 — Consommateurs du contexte : RunBattleManagerFrame, InitCentralGaugeBar, UpdateCentralGaugeBar

- Objectif : prototypes `BattleContext *` pour les trois fonctions qui reçoivent le contexte (aujourd'hui `short *` et `int`).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces fonctions.
- Étapes :
  1. Décoder chaque site d'appel pour fixer le nombre d'arguments.
  2. Poser les prototypes et relire les accès au contexte dans les trois corps.
- Validation : décompilations relues sans transtypage du contexte ; build et vérificateur si du C# change.
- Commit : `feat(vs): type the battle context in RunBattleManagerFrame and the central gauge bar functions`
- Note de validation : les six sites d'appel chargent seulement `$a0` = contexte de la tâche, dans le slot de délai du `jal` ; prototypes `void …(BattleContext *ctx)` posés sur les trois fonctions. `InitCentralGaugeBar` et `UpdateCentralGaugeBar` n'ont plus aucun transtypage du contexte ; dans `RunBattleManagerFrame` et `RunBattleRound`, il ne reste que des promotions `(int)ctx->champ`, l'indexation de `fighterSlot` et deux lectures des zones d'en-tête (`pad_0`, `pad_18`), qui relèvent de la phase 6. Portage : `param_1` → `ctx` dans `RunBattleManagerFrame` et `InitCentralGaugeBar` (`BattleManager.cs`) ; build 0 erreur, vérificateur tenu.

---

## Phase 2 — Le code atteint par pointeur qui n'est pas une fonction

Gabarit commun : créer chaque fonction (`create-function`), la décompiler, établir son rôle depuis la table ou l'appel qui la référence, poser prototype et nom si le rôle est prouvé, reporter les noms dans le portage s'il porte ces adresses.

### ✅ T2.1 — Points d'entrée de tâche, lot 1 : 0x80034EAC, 0x80029200, 0x800298E8

- Objectif : créer ces fonctions, établir leur rôle, les nommer si le rôle est prouvé.
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui cite ces adresses, `docs/types/DbzLegendsTypes.h` si un type change.
- Étapes : gabarit commun de la phase 2.
- Validation : chaque adresse est l'entrée d'une fonction ; décompilation relue ; build et vérificateur d'adresses si du C# change.
- Commit : `feat(vs): create and name points d'entrée de tâche, lot 1`
- Note de validation : trois fonctions créées (`create-function`) et nommées. `RunBattleSceneTask` (0x80034EAC, 388 octets) : entrée de la tâche créée par `RunBattleRound` (liste 0xC, contexte 0x7C), aiguille sur le mot +0x76 de son contexte vers cinq phases, et c'est le seul appelant de `RenderBattleScene3D`. `RunSubScreenTransitionTask` (0x80029200, 1 456 octets) : entrée créée par `FUN_800290d0` (contexte 0xC, mode en +0) ; elle monte le fondu jusqu'au plein (`FUN_800299e8`), vide les 20 listes de tâches, puis selon le mode charge `\SUB\ZCEXT.B`, `VSEXT.B`, `SPENT.B` ou `SPEXT.B` dans 0x80110000 et crée la tâche de l'écran suivant. `DrawScreenFadeTask` (0x800298E8, 92 octets) : recopie la couleur de fondu dans le POLY_FT4 plein écran semi-transparent de 0x800B2F30 et l'ajoute à la table d'ordre. Portage : `LAB_80034eac`, `LAB_80029200`, `LAB_800298e8` renommés ; build 0 erreur ; vérificateur tenu.

### ✅ T2.2 — Points d'entrée de tâche, lot 2 : 0x8003FC88, 0x80040F78, 0x80041A1C, 0x80041704

- Objectif : créer ces fonctions, établir leur rôle, les nommer si le rôle est prouvé.
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui cite ces adresses, `docs/types/DbzLegendsTypes.h` si un type change.
- Étapes : gabarit commun de la phase 2.
- Validation : chaque adresse est l'entrée d'une fonction ; décompilation relue ; build et vérificateur d'adresses si du C# change.
- Commit : `feat(vs): create and name points d'entrée de tâche, lot 2`
- Note de validation : quatre fonctions créées et nommées. `UpdateEffectStreamTask` (0x8003FC88, 528 octets) : créée par `FUN_8003fe98` depuis un gestionnaire de la VM de script (0x8003CEC4, après la résolution d'un vecteur de position), contexte 0x5C ; elle avance le flux d'animation, dessine le groupe de sprites à sa position, puis se détruit selon son mot de drapeaux +0x50 (fin de flux, immédiat, boucle sur la frame +0x52). `DrawStageTiledSpritesTask` (0x80040F78, 572 octets) : créée par `FUN_80040f30` ; dessine 80 sprites de la table 0x80082750, répétés tous les 2 000 unités autour de la caméra. `DrawStageGroundTask` (0x80041704, 32 octets) : relais vers `FUN_80041724`, qui dessine la grille 23 × 23 que `FUN_800414ec` pose sur le plan y = 0. `RunStageBackdropStripTask` (0x80041A1C, 140 octets) : état 0 construit huit POLY_FT4 (`FUN_80041aa8`), état 1 les transforme selon le cap de la caméra (`FUN_80041d20`). Portage : `LAB_8003fc88`, `Lab8003fc88Address`, `LAB_80040f78`, `LAB_80041704`, `LAB_80041a1c` renommés ; build 0 erreur ; vérificateur tenu.

### ✅ T2.3 — Points d'entrée de tâche, lot 3 : 0x800436D0, 0x80060CDC, 0x80026888

- Objectif : créer ces fonctions, établir leur rôle, les nommer si le rôle est prouvé.
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui cite ces adresses, `docs/types/DbzLegendsTypes.h` si un type change.
- Étapes : gabarit commun de la phase 2.
- Validation : chaque adresse est l'entrée d'une fonction ; décompilation relue ; build et vérificateur d'adresses si du C# change.
- Commit : `feat(vs): create and name points d'entrée de tâche, lot 3`
- Note de validation : trois fonctions créées et nommées. `UpdateHitEffectTask` (0x800436D0, 284 octets) : créée par `FUN_800437ec`, que seuls appellent les quatre gestionnaires de réaction aux coups (`FUN_8004d32c`, `FUN_8004d574`, `FUN_8004d694`, `FUN_8004d9f4`) ; contexte 0x58 avec position et trois demi-mots passés à `DrawSpriteGroup` (drapeaux, rotY, rotZ) ; elle avance le flux et se détruit quand il revient à la frame 0. `ResetPrimitivePoolCursors` (0x80060CDC, 60 octets) : tâche créée par `FUN_80060d18` sur le contexte des pools de primitives (`FUN_80060fec` y initialise des POLY_FT3/FT4/GT3/GT4/F3 semi-transparents) ; remet à zéro sept curseurs à +0x40 chaque frame (la boucle s'arrête à 7 alors que `FUN_80060d18` crée huit pools). Nom repris du portage et du jumeau de TITLE.EXE. `UpdateEffectSlotTableTask` (0x80026888, 416 octets) : créée par `FUN_80026a68` après le memset de la table de 30 entrées à 0x8008D610 ; décrémente la durée de chaque entrée vivante, la libère à l'échéance en décrémentant `effectSlotCount` de son combattant (+0x20 → +0x227), sinon dessine son groupe de sprites avec une luminosité tirée de la durée restante. Nom neutre gardé : la preuve « image rémanente » attend l'allocateur (T2.9). Portage : identifiants et tags renommés ; build 0 erreur ; vérificateur tenu.

### ✅ T2.4 — VM d'animation, lot 1 : 0x80053AE0, 0x80053AE8, 0x80053B1C, 0x80053F04

- Objectif : créer ces fonctions, établir leur rôle, les nommer si le rôle est prouvé.
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui cite ces adresses, `docs/types/DbzLegendsTypes.h` si un type change.
- Étapes : gabarit commun de la phase 2.
- Validation : chaque adresse est l'entrée d'une fonction ; décompilation relue ; build et vérificateur d'adresses si du C# change.
- Commit : `feat(vs): create and name VM d'animation, lot 1`
- Note de validation : quatre fonctions créées dans la table des opcodes de `StepAnimStream` (0x80083C10), qui appelle chaque gestionnaire avec trois arguments (données de l'enregistrement, flux, adresse du pointeur de reprise) ; prototypes posés avec ces trois paramètres, préfixe `AnimStreamOp_` pour les distinguer des `AnimCmd_` de la VM de script. `AnimStreamOp_Nop` (0x80053AE0, emplacement 19) : un seul `jr $ra`. `AnimStreamOp_JumpStream` (0x80053AE8, emplacement 11) : écrit le demi-mot +2 dans le pointeur de reprise, rebasé sur `streamBase` s'il est positif ; `StepAnimStream` le recopie dans `streamPtr` en fin de frame. `AnimStreamOp_ModifyBinding` (0x80053B1C, emplacement 12) : 18 opérations sur les variables liées (`vmBindings`, +0xC) — écrire, OU, ET sur un int, un demi-mot ou un octet, et copies entre champs de deux enregistrements liés. `AnimStreamOp_StoreRandom` (0x80053F04, emplacement 13) : tire `rand() % |b1 − b0| + b0` et l'écrit comme octet, demi-mot ou int dans un champ d'un enregistrement lié. Aucun C# ne porte ces adresses, en dehors d'une liste en commentaire.

### ✅ T2.5 — VM d'animation, lot 2 : 0x8005404C, 0x800544F4, 0x80054990, 0x80054AEC

- Objectif : créer ces fonctions, établir leur rôle, les nommer si le rôle est prouvé.
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui cite ces adresses, `docs/types/DbzLegendsTypes.h` si un type change.
- Étapes : gabarit commun de la phase 2.
- Validation : chaque adresse est l'entrée d'une fonction ; décompilation relue ; build et vérificateur d'adresses si du C# change.
- Commit : `feat(vs): create and name VM d'animation, lot 2`
- Note de validation : quatre gestionnaires de la VM de flux créés et nommés. `AnimStreamOp_ApplyVectorAlongAngles` (0x80054990, emplacement 4) : fait tourner le vecteur (magnitude, 0, 0) par les angles d'un enregistrement lié (+2, +4, plus des décalages) avec `RotateVectorByAngles`, et écrit ou ajoute le résultat dans un VECTOR lié ; la magnitude est immédiate ou lue par liaison. `AnimStreamOp_ApplyRotatedVector` (0x80054AEC, emplacement 7) : même forme avec un SVECTOR immédiat complet. `AnimStreamOp_HitTestProximityLists` (0x8005404C, emplacement 8) : pour chaque segment de la liste pointée par +0x1C d'un enregistrement lié, interroge `FUN_800438c0` sur la ou les têtes de liste 0x80083C78 et 0x80083CB4 (choix par les bits 0x60), lève le bit 31 d'un mot de drapeaux lié sur contact et écrit selon les bits le nœud touché, le point de contact, le déplacement et la pénétration dans des variables liées. `AnimStreamOp_HitTestBoundNode` (0x800544F4, emplacement 16) : le même test contre un seul nœud lié, isolé le temps de la requête en mettant à zéro puis en restaurant ses deux premiers mots. Aucun C# ne porte ces adresses, en dehors d'une liste en commentaire. Relevé au passage : la table 0x80083C10 n'a que 26 emplacements vivants, les 25 suivants valent 0.

### ✅ T2.6 — VM d'animation, lot 3 : 0x80054C10, 0x80054DA4, 0x80054E24, 0x80055098

- Objectif : créer ces fonctions, établir leur rôle, les nommer si le rôle est prouvé.
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui cite ces adresses, `docs/types/DbzLegendsTypes.h` si un type change.
- Étapes : gabarit commun de la phase 2.
- Validation : chaque adresse est l'entrée d'une fonction ; décompilation relue ; build et vérificateur d'adresses si du C# change.
- Commit : `feat(vs): create and name VM d'animation, lot 3`
- Note de validation : quatre gestionnaires de la VM de flux créés et nommés. `AnimStreamOp_IntegrateBounded` (0x80054E24, emplacement 0) : ajoute un vecteur vitesse lié (3 int) à une position liée (3 demi-mots), sauf si un axe franchirait les bornes min/max liées ; dans ce cas il lève 0x10000, 0x20000 ou 0x40000 dans un mot lié et ne bouge pas (le mode +5 non nul force le déplacement). `AnimStreamOp_AimAtTarget` (0x80054C10, emplacement 1) : `ComputeYawPitchToTarget` d'une position liée vers une autre dans des angles liés, décalages optionnels, puis code de vue (`FUN_80045af0`) ou cellule de sprite (`LookupSpriteCell`) dans l'octet bas d'un mot lié. `AnimStreamOp_CallNative` (0x80055098, emplacement 6) : appelle la fonction d'indice +6 de la table de pointeurs 0x80083C60 avec un enregistrement lié et un pointeur relatif au flux. `AnimStreamOp_StoreDistance` (0x80054DA4, emplacement 15) : `DistanceBetweenPositions` entre deux positions liées, écrite en demi-mot dans un champ lié. Découverte : 0x80083C60 est la fin de la table 0x80083C10, la VM de flux n'a donc que 20 opcodes (0..19) et ses six emplacements suivants sont les fonctions natives de l'opcode 6 — dont les trois cibles de T2.9. Aucun C# ne porte ces adresses.

### ✅ T2.7 — VM d'animation, lot 4 : 0x80055104, 0x8005515C, 0x800553E8, 0x800554E8

- Objectif : créer ces fonctions, établir leur rôle, les nommer si le rôle est prouvé.
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui cite ces adresses, `docs/types/DbzLegendsTypes.h` si un type change.
- Étapes : gabarit commun de la phase 2.
- Validation : chaque adresse est l'entrée d'une fonction ; décompilation relue ; build et vérificateur d'adresses si du C# change.
- Commit : `feat(vs): create and name VM d'animation, lot 4`
- Note de validation : quatre gestionnaires de la VM de flux créés et nommés. `AnimStreamOp_CallNativeOnStream` (0x80055104, emplacement 9) : comme `AnimStreamOp_CallNative`, mais passe le flux lui-même à la fonction native de 0x80083C60. `AnimStreamOp_BranchIf` (0x8005515C, emplacement 5) : lit un octet, un demi-mot ou un int dans un champ lié (bits 0x30), le compare à une valeur immédiate ou liée (bit 0x80) par l'une des onze relations du quartet bas (toujours, un bit, pas tous, tous, aucun, ==, !=, <, <=, >, >=) et, si vrai, déplace `streamPtr` vers la cible et fixe `frame` si la valeur donnée est non nulle. `AnimStreamOp_BranchOnFrame` (0x800553E8, emplacement 14) : même saut, déclenché périodiquement (écart à la frame de début de l'enregistrement multiple d'une période) ou après une durée lue par liaison. `AnimStreamOp_SelectSpriteFrame` (0x800554E8, emplacement 2) : sur un sous-enregistrement lié de cinq tables (+0x00..+0x10), choisit l'entrée courante (+0x24, octets +0x28..+0x2B) et en résout trois pointeurs rebasés (+0x14, +0x18, +0x1C) ; appliqué au combattant par sa liaison vers +0x80, ce sont `frameImageBlob` (+0x94) et `spriteGroup` (+0x98), que consomment `UploadFighterTexture` et `DrawFighterSprite` — une preuve à reprendre en phase 6 pour +0x9C..+0xAB. Aucun C# ne porte ces adresses.

### ✅ T2.8 — VM d'animation, lot 5 : 0x8005574C, 0x800558F8, 0x80055BC4, 0x80055C14

- Objectif : créer ces fonctions, établir leur rôle, les nommer si le rôle est prouvé.
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui cite ces adresses, `docs/types/DbzLegendsTypes.h` si un type change.
- Étapes : gabarit commun de la phase 2.
- Validation : chaque adresse est l'entrée d'une fonction ; décompilation relue ; build et vérificateur d'adresses si du C# change.
- Commit : `feat(vs): create and name VM d'animation, lot 5`
- Note de validation : quatre gestionnaires de la VM de flux créés et nommés. `AnimStreamOp_AdvanceSpriteFrame` (0x8005574C, emplacement 3) : sur le sous-enregistrement de `AnimStreamOp_SelectSpriteFrame`, décompte la durée de la frame (+0x2B), puis avance l'indice (+0x2A) jusqu'au nombre de frames (+0x29), s'arrête sur la dernière ou boucle entre deux indices donnés, recharge la durée (+0x20) et résout de nouveau les trois pointeurs (+0x14, +0x18, +0x1C). `AnimStreamOp_PlaceAtRotatedOffset` (0x800558F8, emplacement 10) : fait tourner un décalage immédiat par les angles d'un enregistrement lié (+4, et +2 moins 0x400), l'ajoute à une position liée, écrit le résultat dans une position liée et efface le bit 30 d'un mot lié. `AnimStreamOp_PlayVoiceTone` (0x80055BC4, emplacement 17) : appelle `FUN_8005f480` avec un emplacement de voix lu par liaison et un ton ; `FUN_8005f480` y fait un key-on par `FUN_8006b4a0` (huit arguments dans l'ordre de `SsUtKeyOnV` : voix, VAB, programme, ton, note, fin, volumes) puis règle le volume par `FUN_8006bdd8`. `AnimStreamOp_PlaySoundCue` (0x80055C14, emplacement 18) : sauf si le mot +0x10 de `DAT_8008d320` porte 0x4000004, appelle `FUN_8005ef20`, qui joue une ligne de la table 0x80084C10 sur la banque de +0x154 de `DAT_8008d284` (onze appelants, dont les gestionnaires de réaction aux coups). Aucun C# ne porte ces adresses.

### ✅ T2.9 — VM d'animation, lot 6 : 0x80026784, 0x80043284, 0x800432B0

- Objectif : créer ces fonctions, établir leur rôle, les nommer si le rôle est prouvé.
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui cite ces adresses, `docs/types/DbzLegendsTypes.h` si un type change.
- Étapes : gabarit commun de la phase 2.
- Validation : chaque adresse est l'entrée d'une fonction ; décompilation relue ; build et vérificateur d'adresses si du C# change.
- Commit : `feat(vs): create and name VM d'animation, lot 6`
- Note de validation : les trois cibles sont des fonctions natives de la table 0x80083C60, appelées par `AnimStreamOp_CallNative` avec (enregistrement lié, pointeur relatif au flux). `SpawnFighterAfterimage` (0x80026784, emplacement natif 3) : si le combattant a moins de cinq images rémanentes (+0x227), prend une entrée libre de la table de 30 à 0x8008D610 et y copie pour 5 frames sa position, `spriteGroup`, ses bits de miroir, `otBias`, `clutId + 1`, `texVramX` et `texVramY`, avec le combattant propriétaire en +0x20. La tâche de T2.3 redessine ces copies en s'assombrissant : la preuve « image rémanente » est donc complète et la tâche devient `UpdateAfterimagesTask` (Ghidra et portage). `SpawnAttackEventFromStream` (0x800432B0, emplacement natif 1) : crée une tâche de contexte 0xC0 dont l'entrée dépend de la sorte (1, 2, 8, 0x1B, 0x1D → `UpdateAttackEventTask`), la remplit comme `CreateAttackEventTask` (position, rotation, `attackerTaskNode = g_CurrentTask`, liaisons) et lie son flux dans `g_AttackEffectStreams` ; sa variable locale est typée `AttackEventRecord *`. `SnapAttackEventToAttacker` (0x80043284, emplacement natif 5) : rappelle `FUN_80042f74`, qui recalcule `pos` de l'événement depuis la frame et l'orientation du combattant attaquant. Trois nouvelles entrées de tâche sans fonction découvertes (0x80042854, 0x80042BF8, 0x80042E44) : ajoutées au plan en T2.18. `effectSlotCount` (+0x227) et la table 0x8008D610 gardent leur nom jusqu'aux phases 6 et 5. Portage : `UpdateEffectSlotTableTask` renommé ; build 0 erreur ; vérificateur tenu.

### ✅ T2.10 — VM de script, lot 1 : 0x80037374, 0x8003737C, 0x800381B4, 0x8003838C

- Objectif : créer ces fonctions, établir leur rôle, les nommer si le rôle est prouvé.
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui cite ces adresses, `docs/types/DbzLegendsTypes.h` si un type change.
- Étapes : gabarit commun de la phase 2.
- Validation : chaque adresse est l'entrée d'une fonction ; décompilation relue ; build et vérificateur d'adresses si du C# change.
- Commit : `feat(vs): create and name VM de script, lot 1`
- Note de validation : quatre gestionnaires de la VM de script créés et nommés d'après la table de noms que l'image porte à 0x800823C0, alignée sur la table 0x800822F4 (`check_vs_dispatch.py` : 51 emplacements conformes). `AnimCmd_Dummy` (0x80037374, emplacements 0, 4 et 36, `dummy`) : un `jr $ra` qui ne pose pas `$v0`, prototype `void (ushort *cmd)`. `AnimCmd_NopSet` (0x8003737C, emplacement 1, `nop_set`) : rend le curseur avancé d'un mot. `AnimCmd_TransSet` (0x800381B4, emplacement 6, `trans_set`) et `AnimCmd_RotateSet` (0x8003838C, emplacement 7, `rotate_set`) : résolvent un vecteur de translation (`FUN_8003f228`) ou de rotation (`FUN_8003f2b0`) et appliquent jusqu'à trois opérateurs de 5 bits par composante, opérande immédiat ou lu dans `g_animSharedVarTable`. Le portage portait déjà ces quatre noms : seuls ses tags `GHIDRA:` et les phrases qui disaient ces adresses absentes de Ghidra ont été mis à jour (`AnimCmdControl.cs`, `AnimCmdTransform.cs`). Build 0 erreur ; vérificateur d'adresses tenu ; `check_vs_dispatch.py` toujours conforme.

### ✅ T2.11 — VM de script, lot 2 : 0x80038554, 0x8003ABE4, 0x8003AD80, 0x8003AFF4

- Objectif : créer ces fonctions, établir leur rôle, les nommer si le rôle est prouvé.
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui cite ces adresses, `docs/types/DbzLegendsTypes.h` si un type change.
- Étapes : gabarit commun de la phase 2.
- Validation : chaque adresse est l'entrée d'une fonction ; décompilation relue ; build et vérificateur d'adresses si du C# change.
- Commit : `feat(vs): create and name VM de script, lot 2`
- Note de validation : quatre gestionnaires de la VM de script créés sous les noms de la table de l'image. `AnimCmd_ScaleSet` (0x80038554, emplacement 8, `scale_set`) : même forme que `trans_set` et `rotate_set`, cible calculée dans la banque 0x801F2100 quand le bit 4 du sélecteur est posé (sinon le curseur n'est jamais initialisé, comme le portage le documente). `AnimCmd_ObjIntGet` (0x8003ABE4, emplacement 21, `objint_get`) : résout deux vecteurs par `FUN_8003f228` et range la longueur de leur différence (`SquareRoot0`) dans `g_animSharedVarTable`. `AnimCmd_ObjLongGet` (0x8003AD80, emplacement 22, `objlong_get`) : somme une plage de `g_meshXOffsetBuffer` dans une variable partagée. `AnimCmd_BitSet` (0x8003AFF4, emplacement 24, `bit_set`) : applique l'opérateur de `FUN_8003f540` à une variable partagée. Pour 0x8003ABE4 et 0x8003AD80, `create-function` a repris les étiquettes `AnimCmd_ObjIntGet` et `AnimCmd_ObjLongGet` déjà posées ; les quatre prototypes sont `ushort *(ushort *cmd)`. Portage : noms identiques ; tags `GHIDRA:` et phrases périmées mis à jour (`AnimCmdTransform.cs`, `AnimCmdControl.cs`). Build 0 erreur ; vérificateur d'adresses tenu ; `check_vs_dispatch.py` conforme.

### ✅ T2.12 — VM de script, lot 3 : 0x8003C4E4, 0x8003C5E4, 0x8003D2FC, 0x8003E60C

- Objectif : créer ces fonctions, établir leur rôle, les nommer si le rôle est prouvé.
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui cite ces adresses, `docs/types/DbzLegendsTypes.h` si un type change.
- Étapes : gabarit commun de la phase 2.
- Validation : chaque adresse est l'entrée d'une fonction ; décompilation relue ; build et vérificateur d'adresses si du C# change.
- Commit : `feat(vs): create and name VM de script, lot 3`
- Note de validation : quatre gestionnaires de la VM de script créés sous les noms de la table de l'image, prototypes `ushort *(ushort *cmd)` (les corps ne lisent pas le second argument que passe le répartiteur ; le portage le garde sans le lire). `AnimCmd_DistSet` (0x8003C4E4, emplacement 30, `dist_set`) : `ComputeYawPitchToTarget` entre deux vecteurs résolus par `FUN_8003f228`, angles écrits dans un vecteur résolu par `FUN_8003f2b0`, lacet décalé et replié sur 12 bits. `AnimCmd_MoveSet` (0x8003C5E4, emplacement 31, `move_set`) : fait avancer un vecteur vers une cible par le pas de `VECTOR_801faa84`, axe par axe, s'arrête en franchissant la cible et écrit un masque dans une variable partagée quand les trois axes sont arrivés. `AnimCmd_IfSet` (0x8003D2FC, emplacement 35, `if_set`) : teste des bits d'une variable partagée et saute dans le flux de commandes jusqu'au marqueur de fin correspondant. `AnimCmd_HitzSet` (0x8003E60C, emplacement 41, `hitz_set`) : interroge les deux listes de proximité (`FUN_80045130`, rayon lu ou partagé) autour d'une position résolue, puis pour chaque nœud tamponné 0x40 dont le propriétaire est un des six créneaux liés du contexte, ajoute le bit du créneau dans une variable partagée et efface le tampon. Portage : noms identiques ; tags et phrases périmées mis à jour dans `AnimCmdMesh.cs`, `AnimCmdControl.cs` et `AnimCmdEffects.cs`. Build 0 erreur ; vérificateur d'adresses tenu ; `check_vs_dispatch.py` conforme.

### ✅ T2.13 — VM de script, lot 4 : 0x8003E7C4, 0x8003E86C, 0x8003EB20, 0x8003EC04

- Objectif : créer ces fonctions, établir leur rôle, les nommer si le rôle est prouvé.
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui cite ces adresses, `docs/types/DbzLegendsTypes.h` si un type change.
- Étapes : gabarit commun de la phase 2.
- Validation : chaque adresse est l'entrée d'une fonction ; décompilation relue ; build et vérificateur d'adresses si du C# change.
- Commit : `feat(vs): create and name VM de script, lot 4`
- Note de validation : quatre gestionnaires de la VM de script créés sous les noms de la table de l'image, prototypes `ushort *(ushort *cmd)`. `AnimCmd_AutoOtz` (0x8003E7C4, emplacement 42, `auto_otz`) : écrit la base de profondeur d'OT (+0x140) de l'entrée de rendu choisie par l'octet d'en-tête & 7, mesurée depuis le fond (0x800 − +0x13C − z) ou prise littéralement selon le bit 12, opérande immédiat ou variable partagée. `AnimCmd_AutoRgb` (0x8003E86C, emplacement 43, `auto_rgb`) : applique trois paires opérateur/opérande (`FUN_8003f540`) aux octets +0x150..+0x152 de la même entrée, bornés à 0..255. `AnimCmd_ChseCall` (0x8003EB20, emplacement 45, `chse_call`) : arrête la rampe de volume `DAT_801fac40..43` si elle tourne sur le canal visé, puis joue le son par `FUN_8005fb9c` (index, canal, volume ; canal et volume immédiats ou partagés). `AnimCmd_ChseVol` (0x8003EC04, emplacement 46, `chse_vol`) : arme la rampe de volume que `StepVolumeRamp` fait avancer (pente signée sur 5 bits, canal, volume de départ, cible) et ne pousse le volume au pilote par `FUN_8005fcec` que si la pente est nulle. Portage : noms identiques ; tags `GHIDRA:`, tableau d'en-tête et phrases périmées mis à jour dans `AnimCmdAppearance.cs` et `AnimCmdSound.cs`. Build 0 erreur ; vérificateur d'adresses tenu ; `check_vs_dispatch.py` conforme.

### ✅ T2.14 — VM de script, lot 5 : 0x8003ED84, 0x8003EF04, 0x8003F044

- Objectif : créer ces fonctions, établir leur rôle, les nommer si le rôle est prouvé.
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui cite ces adresses, `docs/types/DbzLegendsTypes.h` si un type change.
- Étapes : gabarit commun de la phase 2.
- Validation : chaque adresse est l'entrée d'une fonction ; décompilation relue ; build et vérificateur d'adresses si du C# change.
- Commit : `feat(vs): create and name VM de script, lot 5`
- Note de validation : trois gestionnaires de la VM de script créés, prototypes `ushort *(ushort *cmd)`. `AnimCmd_VoiceCall` (0x8003ED84, emplacement 47, `voice_call`) : quatre sous-opcodes sur les bits 6-7 de l'octet haut ; 0x00 lance le clip vocal h1 & 0x7fff par `FUN_8005ff5c`, 0x80 pose le bit 6 de l'état du pilote (`FUN_8006012c`), 0x40 et 0xC0 attendent que cet état vaille 9 ou 0 puis ajoutent h1 dans une variable partagée. `AnimCmd_AtseCall` (0x8003F044, emplacement 48, `atse_call`) : même corps que `chse_call`, mais joue par `FUN_8005fd9c` au lieu de `FUN_8005fb9c`. 0x8003EF04 (emplacement 50, absent de la table de noms de l'image) : nommé `AnimCmd_CharVoiceLine` d'après son rôle ; il lance (0x00 alterne les deux premiers clips de la ligne, 0x40 prend le troisième) ou attend (0x80) la réplique vocale du personnage de tête de la scène, par la machine à états `FUN_80060144`. Preuve de l'indice : `ExecuteAnimStreamBatch` n'a qu'un appelant, `RunBattleSceneTask`, et reste le seul lecteur de la table 0x800822F4 ; l'espace de travail de la scène porte en +0x00 le nœud de tâche du combattant que `FUN_80035030` prend dans le créneau désigné par `BattleContext` +0x2DC2 ; `ActivateFighterInSlot` pose `taskNode->id = characterId`, et `FUN_80035030` lit ce même id comme indice par personnage pour choisir la scène. Portage : `FUN_8003ef04` renommé dans `AnimCmdSound.cs`, `AnimVmInterpreter.cs` et deux commentaires de `SoundEffects.cs` ; tags `GHIDRA:` et paragraphes périmés mis à jour, dont la note BLOCKED sur le bit 15, remplacée par un renvoi à `SoundEffects.FUN_80060144` qui l'a fermée. Build 0 erreur ; vérificateur d'adresses tenu ; `check_vs_dispatch.py` conforme.

### 🧪 T2.15 — Callbacks, lot 1 : 0x80029A98, 0x8002AB78, 0x8002B1B8, 0x8002C504

- Objectif : créer ces fonctions, établir leur rôle, les nommer si le rôle est prouvé.
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui cite ces adresses, `docs/types/DbzLegendsTypes.h` si un type change.
- Étapes : gabarit commun de la phase 2.
- Validation : chaque adresse est l'entrée d'une fonction ; décompilation relue ; build et vérificateur d'adresses si du C# change.
- Commit : `feat(vs): create and name callbacks, lot 1`
- Note de validation : quatre points d'entrée de tâche créés en fonctions. `RunSavePromptTask` (0x8002AB78, tâche du mode 1 de `RunSubScreenTransitionTask`, qui charge `\SUB\ZCEXT.B`) : invite à deux choix, le choix bascule sur l'entrée 0xA000 et se valide sur 0x20 ; un choix crée `RunSaveScreenTask` (contexte +0xE = 2), l'autre monte les trois canaux de fondu (0x8008D3A4..0x8008D3A6) à 0xFF puis crée la tâche 0x80031B5C avec l'index 1 ; son état 5 supprime la tâche, lit l'index en `ctx[0]`, le borne à 10 et saute par la table 0x80020634, dont l'entrée 1 passe `cdrom:\GAME.EXE;1` à `ShutdownAndLoadExecutable`. `RunSaveScreenTask` (0x8002B1B8, créée par `RunSavePromptTask` et `FUN_80029a98`, seules références) : l'écran de sauvegarde ; il dessine les trois fiches de 0x801FF200 (foulée 8 ; bit 0 posé, le sprite propre à la fiche, sinon le sprite 0x3F), relit la carte (`RepollMemoryCard`, `FUN_80022a88`) et son cas 7 sauve par `FUN_80022a34`, l'entrée du pilote qui écrit les fiches 1 à 3 (`MemoryCard.cs`). Son switch de dix états (`lh 0($s5)` borné par `sltiu 10`, table 0x80020514, `jr` @ 0x8002B374) n'est pas retrouvé par le décompilateur ; les cas ont été lus au désassemblage et un commentaire est posé sur le `jr`. Après la création, l'auteur a posé une fonction `FUN_` à chacune des dix cibles de cette table (0x8002B37C à 0x8002BAF0, la dernière emportant la queue de dessin), en la lisant comme un tableau de pointeurs de fonctions : `RunSaveScreenTask` ne garde que ses 452 premiers octets. Décision de l'auteur (D7) : le C# écrira un switch et Ghidra sera corrigé plus tard (O3), d'où 🧪 jusqu'à cette relecture. `FUN_80029a98` (0x80029A98, mode 0, `ZCEXT.B`) et `FUN_8002c504` (0x8002C504, mode 4, `SPEXT.B`) : écrans de progression d'un mode à plusieurs combats ; ils avancent un compteur d'étapes (0x801FF002 jusqu'à 8, 0x801FF00A jusqu'à 30), posent un bit dans 0x801FF018 à la dernière étape (0x4 chez `FUN_8002c504`, sous conditions de temps et de compteur) et y relisent la carte ; `FUN_80029a98` ouvre ensuite `RunSaveScreenTask`, `FUN_8002c504` la tâche 0x8002ECC0, et tous deux peuvent quitter par 0x80031B5C. Leurs switchs sont retrouvés et leurs corps intacts. Noms gardés pour ces deux-là : le mode de jeu qu'ils servent n'est pas identifié. Portage : tags `GHIDRA:` et constantes de `SceneTransition.cs` mis à jour (`Fun80029a98Address`, `RunSavePromptTaskAddress`, `Fun8002c504Address`), phrases périmées de `MemoryCard.cs` corrigées. Build 0 erreur ; vérificateurs d'adresses, de répartition et d'enregistrement des tâches tenus.

### 🧪 T2.16 — Callbacks, lot 2 : 0x8002E650, 0x8002ECC0, 0x80031B5C, 0x80042D34

- Objectif : créer ces fonctions, établir leur rôle, les nommer si le rôle est prouvé.
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui cite ces adresses, `docs/types/DbzLegendsTypes.h` si un type change.
- Étapes : gabarit commun de la phase 2.
- Validation : chaque adresse est l'entrée d'une fonction ; décompilation relue ; build et vérificateur d'adresses si du C# change.
- Commit : `feat(vs): create and name callbacks, lot 2`
- Note de validation : trois points d'entrée nommés, un quatrième analysé. `RunExitToExecutableTask` (0x80031B5C, 620 octets ; la fonction est apparue sans appel de l'agent, voir O4) : la tâche de sortie de l'overlay ; son contexte de 8 octets porte l'index de destination en `ctx[0]` et l'état en `ctx[1]`. L'état 0 appelle `FUN_80060c58` et, sauf pour les index 3 et 7, `ShutdownMemoryCard` ; les index 8 et 9 posent en plus des bits dans 0x801FF018 et ramènent le compteur d'étapes de leur mode à la veille de la fin (0x801FF002 = 7, 0x801FF00A = 29). Les états 1 à 4 attendent une image chacun. L'état 5 supprime la tâche et passe à `ShutdownAndLoadExecutable` (`FUN_800620b0`) `DEMO.EXE` (0), `GAME.EXE` (1), `TITLE.EXE` (2, 3, 6), `SP.EXE` (4, 5) ou `ENDING.EXE` (8, 9) ; l'index 7 pose `DAT_8008d4f0` = 1 au lieu de sortir. Dix références la passent à `CreateTask`, dont `RunSavePromptTask`, `FUN_80029a98`, `FUN_8002c504` et `RunSpSavePromptTask`. `RunSpSavePromptTask` (0x8002E650, tâche du mode 5, `\SUB\SPEXT.B`) : jumelle de `RunSavePromptTask` ; à l'entrée elle ajoute 0x801FF014 à 0x801FF016 (borné à 99) ; un choix crée `RunSpSaveScreenTask` (contexte +0xE = 6), l'autre monte le fondu puis crée `RunExitToExecutableTask` avec l'index 5, `SP.EXE`. `RunSpSaveScreenTask` (0x8002ECC0, créée par `RunSpSavePromptTask` et `FUN_8002c504`) : jumelle de `RunSaveScreenTask`, même switch de dix états (`lh 0($s1)` borné par `sltiu 10`, table 0x80020574, `jr` @ 0x8002EE90) ; son cas 7 (0x8002F228) sauve par `FUN_80022a5c`, l'entrée du pilote qui écrit les fiches 4 à 6. Son corps est découpé comme celui de `RunSaveScreenTask` (O3), d'où 🧪 jusqu'à la relecture. `FUN_80042d34` (0x80042D34, créée par l'auteur ; tâche de la sorte 1 de `SpawnAttackEventFromStream`) : fait avancer le flux d'animation de son `AttackEventRecord`, dessine `spriteGroup` (+0x28) à `pos` (+0x40) moins la caméra, échelle 0x200, profondeur `drawDepth` (+0x74), et se supprime de la liste 11 quand le flux finit ; ni cellule de sprite ni résolution de coup, contrairement à `UpdateAttackEventTask`. Son nom est reporté à T2.18, avec les trois autres sortes. Portage : tag et constante de 0x8002E650 dans `SceneTransition.cs` (`RunSpSavePromptTaskAddress`), phrase de `Heap.cs` sur 0x80031B5C. Nombre de fonctions inchangé par les renommages (1446). Build 0 erreur ; vérificateurs d'adresses, de répartition et d'enregistrement des tâches tenus.

### ✅ T2.17 — Code sans fonction entre 0x8005CFA0 et 0x8005D1F3

- Objectif : le bloc de 0x254 octets entre `FUN_8005cf78` et `FUN_8005d1f4`, qui lit `BattleContext` (+0x302C, +0x2D64) sans appartenir à une fonction.
- Sources : Ghidra `/VS.EXE` (balayage de T1.2 : `lw $a0,0x302C($a1)` à 0x8005D020, `lh $v0,0x2D64($a1)` à 0x8005D19C).
- Étapes : gabarit commun de la phase 2 ; chercher d'abord ce qui atteint ce code (appel, table, saut).
- Validation : le bloc appartient à une fonction ; décompilation relue.
- Commit : `feat(vs): create the function hidden between FUN_8005cf78 and FUN_8005d1f4`
- Note de validation (2026-09-17) :
  - **Accès.** La connexion MCP de ReVa échoue encore au démarrage ; le client JSON-RPC pilote Ghidra (O2, P4).
  - **Ce qui atteint le bloc : rien.** Un balayage brut de l'image ne trouve, vers 0x8005CFA0..0x8005D1F3, ni `jal`, ni `j`, ni branche, ni pointeur `lui`/`addiu` ou `lui`/`ori`, ni mot de données. Ses deux voisines sont appelées par `RunBattleRound` : `FUN_8005cf78` (jal à 0x80056464) et `FUN_8005d1f4` (jal à 0x80056778).
  - **Fonction créée.** `FUN_8005cfa0` (0x8005CFA0, 596 octets) : prologue `addiu $sp,$sp,-0x10`, retour à 0x8005D1EC, aucun appel. Prototype `void FUN_8005cfa0(BattleContext *ctx)` : a0 est le seul registre d'argument lu, et ses accès tombent sur `fighterSlot` (+0x1520), `slotRecord` (+0x15B0, foulée 0x14), `field_2d64` et `gaugeBalance` (+0x302C). Décompilation relue, conforme au désassemblage.
  - **Ce qu'elle fait.** Elle recalcule le mot `DAT_8008d3a0` pour le créneau d'indice ctx+0x18 : seuils de `gaugeBalance` à ±5000 et ±25000, sens de variation par rapport à `DAT_8008d428`, bit 14 de +0x138 du combattant, `comboCount` ≥ 3. Puis tout créneau dont `status` porte 0x1000 devient ctx+0x18. Le détail est dans le commentaire d'en-tête posé dans Ghidra.
  - **Nom gardé (P2).** Rien ne l'appelle et rien ne lit son résultat. Ses six globaux ne sont atteints que par gp ; `DAT_8008d3a0`, `DAT_8008d3e4`, `DAT_8008d3ec`, `DAT_8008d428` et `DAT_8008d57c` ne sont qu'écrits ailleurs, ensemble, à 0x80055F40..0x80055F58 et à 0x80056768..0x8005678C, le second groupe autour de l'appel à la fonction vide `FUN_8005d1f4`. Aucun rôle n'est donc prouvé.
  - **Pour la phase 6.** ctx+0x18 est un indice de créneau (demi-mot lu et écrit ici), encore dans `pad_18` de `BattleContext`.
  - **Portage.** Aucune référence C# à ces adresses ; aucun C# modifié, donc pas de build.

### ⏳ T2.18 — Entrées de tâche d'événement d'attaque : 0x80042854, 0x80042BF8, 0x80042E44

- Objectif : les trois points d'entrée que `SpawnAttackEventFromStream` passe à `CreateTask` pour les sortes 0x1B, 8 et 2, que l'auteur a créés en fonctions (`FUN_80042854`, `FUN_80042bf8`, `FUN_80042e44`) ; les nommer avec celui de la sorte 1, `FUN_80042d34` (0x80042D34), analysé en T2.16.
- Sources : Ghidra `/VS.EXE` (`SpawnAttackEventFromStream` @ 0x800432B0, découvert en T2.9).
- Étapes : gabarit commun de la phase 2 ; les comparer à `UpdateAttackEventTask`, qui sert la sorte 0x1D.
- Validation : chaque adresse est l'entrée d'une fonction ; décompilations relues avec `AttackEventRecord`.
- Commit : `feat(vs): create and name the attack event task entries spawned from streams`

---

## Phase 3 — Les contextes de tâche

Gabarit commun : lire le contexte chez son créateur (taille passée à `CreateTask`, initialisation) puis chez sa fonction d'entrée ; créer le type dans la catégorie `/`, l'appliquer, le refléter dans le miroir.

### ⏳ T3.1 — Contexte de 0x7C octets de la tâche 0x80034EAC créée par `RunBattleRound`

- Objectif : un type de 0x7C octets pour ce contexte, appliqué à la fonction d'entrée et au créateur.
- Sources : Ghidra `/VS.EXE`. Fichiers : `docs/types/DbzLegendsTypes.h`.
- Étapes : gabarit commun de la phase 3.
- Validation : taille égale à celle du créateur ; décompilations relues sans décalage nu sur ce contexte.
- Commit : `feat(types): type the 0x7C-byte context of RunBattleRound`

### ⏳ T3.2 — Contexte de 0xC octets de la tâche 0x80029200 créée par `FUN_800290d0`

- Objectif : un type de 0xC octets pour ce contexte, appliqué à la fonction d'entrée et au créateur.
- Sources : Ghidra `/VS.EXE`. Fichiers : `docs/types/DbzLegendsTypes.h`.
- Étapes : gabarit commun de la phase 3.
- Validation : taille égale à celle du créateur ; décompilations relues sans décalage nu sur ce contexte.
- Commit : `feat(types): type the 0xC-byte context of FUN_800290d0`

### ⏳ T3.3 — Contexte de 0x5C octets de la tâche 0x8003FC88 créée par `FUN_8003fe98`

- Objectif : un type de 0x5C octets pour ce contexte, appliqué à la fonction d'entrée et au créateur.
- Sources : Ghidra `/VS.EXE`. Fichiers : `docs/types/DbzLegendsTypes.h`.
- Étapes : gabarit commun de la phase 3.
- Validation : taille égale à celle du créateur ; décompilations relues sans décalage nu sur ce contexte.
- Commit : `feat(types): type the 0x5C-byte context of FUN_8003fe98`

### ⏳ T3.4 — Contexte de 0xC octets de la tâche 0x80040F78 créée par `FUN_80040f30`

- Objectif : un type de 0xC octets pour ce contexte, appliqué à la fonction d'entrée et au créateur.
- Sources : Ghidra `/VS.EXE`. Fichiers : `docs/types/DbzLegendsTypes.h`.
- Étapes : gabarit commun de la phase 3.
- Validation : taille égale à celle du créateur ; décompilations relues sans décalage nu sur ce contexte.
- Commit : `feat(types): type the 0xC-byte context of FUN_80040f30`

### ⏳ T3.5 — Contexte de 4 octets de la tâche 0x80041A1C créée par `FUN_800414ec`

- Objectif : un type de 4 octets pour ce contexte, appliqué à la fonction d'entrée et au créateur.
- Sources : Ghidra `/VS.EXE`. Fichiers : `docs/types/DbzLegendsTypes.h`.
- Étapes : gabarit commun de la phase 3.
- Validation : taille égale à celle du créateur ; décompilations relues sans décalage nu sur ce contexte.
- Commit : `feat(types): type the 4-byte context of FUN_800414ec`

### ⏳ T3.6 — Contexte de 0x58 octets de la tâche 0x800436D0 créée par `FUN_800437ec`

- Objectif : un type de 0x58 octets pour ce contexte, appliqué à la fonction d'entrée et au créateur.
- Sources : Ghidra `/VS.EXE`. Fichiers : `docs/types/DbzLegendsTypes.h`.
- Étapes : gabarit commun de la phase 3.
- Validation : taille égale à celle du créateur ; décompilations relues sans décalage nu sur ce contexte.
- Commit : `feat(types): type the 0x58-byte context of FUN_800437ec`

### ⏳ T3.7 — Contexte de 0x60 octets de la tâche 0x80060CDC créée par `FUN_80060d18`

- Objectif : un type de 0x60 octets pour ce contexte, appliqué à la fonction d'entrée et au créateur.
- Sources : Ghidra `/VS.EXE`. Fichiers : `docs/types/DbzLegendsTypes.h`.
- Étapes : gabarit commun de la phase 3.
- Validation : taille égale à celle du créateur ; décompilations relues sans décalage nu sur ce contexte.
- Commit : `feat(types): type the 0x60-byte context of FUN_80060d18`

### ⏳ T3.8 — Contexte de 0x194 octets de la tâche `FUN_8005d1fc` créée par `main`

- Objectif : un type de 0x194 octets pour ce contexte, appliqué à la fonction d'entrée et au créateur.
- Sources : Ghidra `/VS.EXE`. Fichiers : `docs/types/DbzLegendsTypes.h`.
- Étapes : gabarit commun de la phase 3.
- Validation : taille égale à celle du créateur ; décompilations relues sans décalage nu sur ce contexte.
- Commit : `feat(types): type the 0x194-byte context of FUN_8005d1fc`

---

## Phase 4 — Les fonctions `FUN_` restantes

Gabarit commun : décompiler, décoder les sites d'appel (slot de délai compris) pour fixer le nombre d'arguments, lire les champs touchés, établir le rôle ; poser prototype et nom si le rôle est prouvé ; renommer dans le portage (tags `// GHIDRA:`, noms de paramètres) ; build et vérificateur d'adresses.

### ⏳ T4.1 — FighterAction.cs, lot 1/4 : `FUN_800261ec`, `FUN_8004a910`, `FUN_8004a9e8`, `FUN_8004aa44`

- Objectif : rôle, prototype et nom de ces fonctions (592 octets de code).
- Sources : Ghidra `/VS.EXE`. Fichiers : `custom-tools/DbzLegendsAnalyser/DbzLegendsRemaster/VS_EXE/FighterAction.cs` et les fichiers qui appellent ces fonctions.
- Étapes : gabarit commun de la phase 4.
- Validation : décompilation typée relue ; build 0 erreur ; vérificateur d'adresses tenu.
- Commit : `feat(vs): name and type FighterAction functions, batch 1`

### ⏳ T4.2 — FighterAction.cs, lot 2/4 : `FUN_8004b024`, `FUN_8004b33c`, `FUN_8004b3d0`, `FUN_8004b4a4`

- Objectif : rôle, prototype et nom de ces fonctions (740 octets de code).
- Sources : Ghidra `/VS.EXE`. Fichiers : `custom-tools/DbzLegendsAnalyser/DbzLegendsRemaster/VS_EXE/FighterAction.cs` et les fichiers qui appellent ces fonctions.
- Étapes : gabarit commun de la phase 4.
- Validation : décompilation typée relue ; build 0 erreur ; vérificateur d'adresses tenu.
- Commit : `feat(vs): name and type FighterAction functions, batch 2`

### ⏳ T4.3 — FighterAction.cs, lot 3/4 : `FUN_8004b5ac`, `FUN_8004b8a0`, `FUN_8004b9cc`, `FUN_8004bb70`

- Objectif : rôle, prototype et nom de ces fonctions (1396 octets de code).
- Sources : Ghidra `/VS.EXE`. Fichiers : `custom-tools/DbzLegendsAnalyser/DbzLegendsRemaster/VS_EXE/FighterAction.cs` et les fichiers qui appellent ces fonctions.
- Étapes : gabarit commun de la phase 4.
- Validation : décompilation typée relue ; build 0 erreur ; vérificateur d'adresses tenu.
- Commit : `feat(vs): name and type FighterAction functions, batch 3`

### ⏳ T4.4 — FighterAction.cs, lot 4/4 : `FUN_8004bd3c`, `FUN_8004bf50`

- Objectif : rôle, prototype et nom de ces fonctions (1116 octets de code).
- Sources : Ghidra `/VS.EXE`. Fichiers : `custom-tools/DbzLegendsAnalyser/DbzLegendsRemaster/VS_EXE/FighterAction.cs` et les fichiers qui appellent ces fonctions.
- Étapes : gabarit commun de la phase 4.
- Validation : décompilation typée relue ; build 0 erreur ; vérificateur d'adresses tenu.
- Commit : `feat(vs): name and type FighterAction functions, batch 4`

### ⏳ T4.5 — FighterCombat.cs, lot 1/7 : `FUN_80025f38`, `FUN_80026a28`, `FUN_80045814`, `FUN_80045998`

- Objectif : rôle, prototype et nom de ces fonctions (1304 octets de code).
- Sources : Ghidra `/VS.EXE`. Fichiers : `custom-tools/DbzLegendsAnalyser/DbzLegendsRemaster/VS_EXE/FighterCombat.cs` et les fichiers qui appellent ces fonctions.
- Étapes : gabarit commun de la phase 4.
- Validation : décompilation typée relue ; build 0 erreur ; vérificateur d'adresses tenu.
- Commit : `feat(vs): name and type FighterCombat functions, batch 1`

### ⏳ T4.6 — FighterCombat.cs, lot 2/7 : `FUN_80045a38`, `FUN_80045af0`, `FUN_8004a97c`, `FUN_8004c2a8`

- Objectif : rôle, prototype et nom de ces fonctions (508 octets de code).
- Sources : Ghidra `/VS.EXE`. Fichiers : `custom-tools/DbzLegendsAnalyser/DbzLegendsRemaster/VS_EXE/FighterCombat.cs` et les fichiers qui appellent ces fonctions.
- Étapes : gabarit commun de la phase 4.
- Validation : décompilation typée relue ; build 0 erreur ; vérificateur d'adresses tenu.
- Commit : `feat(vs): name and type FighterCombat functions, batch 2`

### ⏳ T4.7 — FighterCombat.cs, lot 3/7 : `FUN_8004c300`, `FUN_8004c3e0`, `FUN_8004c7fc`, `FUN_8004c9cc`

- Objectif : rôle, prototype et nom de ces fonctions (1868 octets de code).
- Sources : Ghidra `/VS.EXE`. Fichiers : `custom-tools/DbzLegendsAnalyser/DbzLegendsRemaster/VS_EXE/FighterCombat.cs` et les fichiers qui appellent ces fonctions.
- Étapes : gabarit commun de la phase 4.
- Validation : décompilation typée relue ; build 0 erreur ; vérificateur d'adresses tenu.
- Commit : `feat(vs): name and type FighterCombat functions, batch 3`

### ⏳ T4.8 — FighterCombat.cs, lot 4/7 : `FUN_8004ca54`, `FUN_8004cb24`, `FUN_8004cc64`, `FUN_8004cd84`

- Objectif : rôle, prototype et nom de ces fonctions (1100 octets de code).
- Sources : Ghidra `/VS.EXE`. Fichiers : `custom-tools/DbzLegendsAnalyser/DbzLegendsRemaster/VS_EXE/FighterCombat.cs` et les fichiers qui appellent ces fonctions.
- Étapes : gabarit commun de la phase 4.
- Validation : décompilation typée relue ; build 0 erreur ; vérificateur d'adresses tenu.
- Commit : `feat(vs): name and type FighterCombat functions, batch 4`

### ⏳ T4.9 — FighterCombat.cs, lot 5/7 : `FUN_8004d0fc`, `FUN_8004de90`, `FUN_8004dfc4`, `FUN_8004e580`

- Objectif : rôle, prototype et nom de ces fonctions (1264 octets de code).
- Sources : Ghidra `/VS.EXE`. Fichiers : `custom-tools/DbzLegendsAnalyser/DbzLegendsRemaster/VS_EXE/FighterCombat.cs` et les fichiers qui appellent ces fonctions.
- Étapes : gabarit commun de la phase 4.
- Validation : décompilation typée relue ; build 0 erreur ; vérificateur d'adresses tenu.
- Commit : `feat(vs): name and type FighterCombat functions, batch 5`

### ⏳ T4.10 — FighterCombat.cs, lot 6/7 : `FUN_8004e5d0`, `FUN_8004ee48`, `FUN_8004ffec`

- Objectif : rôle, prototype et nom de ces fonctions (2144 octets de code).
- Sources : Ghidra `/VS.EXE`. Fichiers : `custom-tools/DbzLegendsAnalyser/DbzLegendsRemaster/VS_EXE/FighterCombat.cs` et les fichiers qui appellent ces fonctions.
- Étapes : gabarit commun de la phase 4.
- Validation : décompilation typée relue ; build 0 erreur ; vérificateur d'adresses tenu.
- Commit : `feat(vs): name and type FighterCombat functions, batch 6`

### ⏳ T4.11 — FighterCombat.cs, lot 7/7 : `FUN_80055c6c`, `FUN_80055dc0`

- Objectif : rôle, prototype et nom de ces fonctions (400 octets de code).
- Sources : Ghidra `/VS.EXE`. Fichiers : `custom-tools/DbzLegendsAnalyser/DbzLegendsRemaster/VS_EXE/FighterCombat.cs` et les fichiers qui appellent ces fonctions.
- Étapes : gabarit commun de la phase 4.
- Validation : décompilation typée relue ; build 0 erreur ; vérificateur d'adresses tenu.
- Commit : `feat(vs): name and type FighterCombat functions, batch 7`

### ⏳ T4.12 — FighterCombatArms.cs, lot 1/2 : `FUN_8004d32c`, `FUN_8004d574`, `FUN_8004d694`

- Objectif : rôle, prototype et nom de ces fonctions (1736 octets de code).
- Sources : Ghidra `/VS.EXE`. Fichiers : `custom-tools/DbzLegendsAnalyser/DbzLegendsRemaster/VS_EXE/FighterCombatArms.cs` et les fichiers qui appellent ces fonctions.
- Étapes : gabarit commun de la phase 4.
- Validation : décompilation typée relue ; build 0 erreur ; vérificateur d'adresses tenu.
- Commit : `feat(vs): name and type FighterCombatArms functions, batch 1`

### ⏳ T4.13 — FighterCombatArms.cs, lot 2/2 : `FUN_8004d9f4`

- Objectif : rôle, prototype et nom de ces fonctions (1180 octets de code).
- Sources : Ghidra `/VS.EXE`. Fichiers : `custom-tools/DbzLegendsAnalyser/DbzLegendsRemaster/VS_EXE/FighterCombatArms.cs` et les fichiers qui appellent ces fonctions.
- Étapes : gabarit commun de la phase 4.
- Validation : décompilation typée relue ; build 0 erreur ; vérificateur d'adresses tenu.
- Commit : `feat(vs): name and type FighterCombatArms functions, batch 2`

### ⏳ T4.14 — FighterTask.cs, lot 1/1 : `FUN_800501b8`, `FUN_8005070c`

- Objectif : rôle, prototype et nom de ces fonctions (1056 octets de code).
- Sources : Ghidra `/VS.EXE`. Fichiers : `custom-tools/DbzLegendsAnalyser/DbzLegendsRemaster/VS_EXE/FighterTask.cs` et les fichiers qui appellent ces fonctions.
- Étapes : gabarit commun de la phase 4.
- Validation : décompilation typée relue ; build 0 erreur ; vérificateur d'adresses tenu.
- Commit : `feat(vs): name and type FighterTask functions, batch 1`

### ⏳ T4.15 — FighterMotion.cs, lot 1/1 : `FUN_8004b68c`

- Objectif : rôle, prototype et nom de ces fonctions (484 octets de code).
- Sources : Ghidra `/VS.EXE`. Fichiers : `custom-tools/DbzLegendsAnalyser/DbzLegendsRemaster/VS_EXE/FighterMotion.cs` et les fichiers qui appellent ces fonctions.
- Étapes : gabarit commun de la phase 4.
- Validation : décompilation typée relue ; build 0 erreur ; vérificateur d'adresses tenu.
- Commit : `feat(vs): name and type FighterMotion functions, batch 1`

### ⏳ T4.16 — FighterSetup.cs, lot 1/1 : `FUN_800511a8`

- Objectif : rôle, prototype et nom de ces fonctions (292 octets de code).
- Sources : Ghidra `/VS.EXE`. Fichiers : `custom-tools/DbzLegendsAnalyser/DbzLegendsRemaster/VS_EXE/FighterSetup.cs` et les fichiers qui appellent ces fonctions.
- Étapes : gabarit commun de la phase 4.
- Validation : décompilation typée relue ; build 0 erreur ; vérificateur d'adresses tenu.
- Commit : `feat(vs): name and type FighterSetup functions, batch 1`

### ⏳ T4.17 — FighterSubstitution.cs, lot 1/1 : `FUN_8005f5c4`

- Objectif : rôle, prototype et nom de ces fonctions (156 octets de code).
- Sources : Ghidra `/VS.EXE`. Fichiers : `custom-tools/DbzLegendsAnalyser/DbzLegendsRemaster/VS_EXE/FighterSubstitution.cs` et les fichiers qui appellent ces fonctions.
- Étapes : gabarit commun de la phase 4.
- Validation : décompilation typée relue ; build 0 erreur ; vérificateur d'adresses tenu.
- Commit : `feat(vs): name and type FighterSubstitution functions, batch 1`

### ⏳ T4.18 — FighterAi.cs, lot 1/3 : `FUN_80024c78`, `FUN_80025494`

- Objectif : rôle, prototype et nom de ces fonctions (2296 octets de code).
- Sources : Ghidra `/VS.EXE`. Fichiers : `custom-tools/DbzLegendsAnalyser/DbzLegendsRemaster/VS_EXE/FighterAi.cs` et les fichiers qui appellent ces fonctions.
- Étapes : gabarit commun de la phase 4.
- Validation : décompilation typée relue ; build 0 erreur ; vérificateur d'adresses tenu.
- Commit : `feat(vs): name and type FighterAi functions, batch 1`

### ⏳ T4.19 — FighterAi.cs, lot 2/3 : `FUN_80025570`, `FUN_8002575c`, `FUN_80025a3c`, `FUN_80025b10`

- Objectif : rôle, prototype et nom de ces fonctions (2132 octets de code).
- Sources : Ghidra `/VS.EXE`. Fichiers : `custom-tools/DbzLegendsAnalyser/DbzLegendsRemaster/VS_EXE/FighterAi.cs` et les fichiers qui appellent ces fonctions.
- Étapes : gabarit commun de la phase 4.
- Validation : décompilation typée relue ; build 0 erreur ; vérificateur d'adresses tenu.
- Commit : `feat(vs): name and type FighterAi functions, batch 2`

### ⏳ T4.20 — FighterAi.cs, lot 3/3 : `FUN_80025dc4`, `FUN_8002631c`, `FUN_800264d8`

- Objectif : rôle, prototype et nom de ces fonctions (1244 octets de code).
- Sources : Ghidra `/VS.EXE`. Fichiers : `custom-tools/DbzLegendsAnalyser/DbzLegendsRemaster/VS_EXE/FighterAi.cs` et les fichiers qui appellent ces fonctions.
- Étapes : gabarit commun de la phase 4.
- Validation : décompilation typée relue ; build 0 erreur ; vérificateur d'adresses tenu.
- Commit : `feat(vs): name and type FighterAi functions, batch 3`

### ⏳ T4.21 — AnimCmdTransform.cs, lot 1/1 : `FUN_8003f228`, `FUN_8003f2b0`, `FUN_8003f540`

- Objectif : rôle, prototype et nom de ces fonctions (616 octets de code).
- Sources : Ghidra `/VS.EXE`. Fichiers : `custom-tools/DbzLegendsAnalyser/DbzLegendsRemaster/VS_EXE/AnimCmdTransform.cs` et les fichiers qui appellent ces fonctions.
- Étapes : gabarit commun de la phase 4.
- Validation : décompilation typée relue ; build 0 erreur ; vérificateur d'adresses tenu.
- Commit : `feat(vs): name and type AnimCmdTransform functions, batch 1`

### ⏳ T4.22 — AnimCmdAppearance.cs, lot 1/1 : `FUN_8003f310`

- Objectif : rôle, prototype et nom de ces fonctions (560 octets de code).
- Sources : Ghidra `/VS.EXE`. Fichiers : `custom-tools/DbzLegendsAnalyser/DbzLegendsRemaster/VS_EXE/AnimCmdAppearance.cs` et les fichiers qui appellent ces fonctions.
- Étapes : gabarit commun de la phase 4.
- Validation : décompilation typée relue ; build 0 erreur ; vérificateur d'adresses tenu.
- Commit : `feat(vs): name and type AnimCmdAppearance functions, batch 1`

### ⏳ T4.23 — AnimCmdControl.cs, lot 1/1 : `FUN_80047550`

- Objectif : rôle, prototype et nom de ces fonctions (312 octets de code).
- Sources : Ghidra `/VS.EXE`. Fichiers : `custom-tools/DbzLegendsAnalyser/DbzLegendsRemaster/VS_EXE/AnimCmdControl.cs` et les fichiers qui appellent ces fonctions.
- Étapes : gabarit commun de la phase 4.
- Validation : décompilation typée relue ; build 0 erreur ; vérificateur d'adresses tenu.
- Commit : `feat(vs): name and type AnimCmdControl functions, batch 1`

### ⏳ T4.24 — AnimCmdMesh.cs, lot 1/1 : `FUN_8003c3c0`

- Objectif : rôle, prototype et nom de ces fonctions (292 octets de code).
- Sources : Ghidra `/VS.EXE`. Fichiers : `custom-tools/DbzLegendsAnalyser/DbzLegendsRemaster/VS_EXE/AnimCmdMesh.cs` et les fichiers qui appellent ces fonctions.
- Étapes : gabarit commun de la phase 4.
- Validation : décompilation typée relue ; build 0 erreur ; vérificateur d'adresses tenu.
- Commit : `feat(vs): name and type AnimCmdMesh functions, batch 1`

### ⏳ T4.25 — AnimCmdEffects.cs, lot 1/1 : `FUN_800438c0`

- Objectif : rôle, prototype et nom de ces fonctions (6248 octets de code).
- Sources : Ghidra `/VS.EXE`. Fichiers : `custom-tools/DbzLegendsAnalyser/DbzLegendsRemaster/VS_EXE/AnimCmdEffects.cs` et les fichiers qui appellent ces fonctions.
- Étapes : gabarit commun de la phase 4.
- Validation : décompilation typée relue ; build 0 erreur ; vérificateur d'adresses tenu.
- Commit : `feat(vs): name and type AnimCmdEffects functions, batch 1`

### ⏳ T4.26 — EffectSystem.cs, lot 1/3 : `FUN_8003f994`, `FUN_8003fe98`, `FUN_80042054`

- Objectif : rôle, prototype et nom de ces fonctions (2064 octets de code).
- Sources : Ghidra `/VS.EXE`. Fichiers : `custom-tools/DbzLegendsAnalyser/DbzLegendsRemaster/VS_EXE/EffectSystem.cs` et les fichiers qui appellent ces fonctions.
- Étapes : gabarit commun de la phase 4.
- Validation : décompilation typée relue ; build 0 erreur ; vérificateur d'adresses tenu.
- Commit : `feat(vs): name and type EffectSystem functions, batch 1`

### ⏳ T4.27 — EffectSystem.cs, lot 2/3 : `FUN_800424b0`, `FUN_80042f74`, `FUN_800437ec`

- Objectif : rôle, prototype et nom de ces fonctions (1928 octets de code).
- Sources : Ghidra `/VS.EXE`. Fichiers : `custom-tools/DbzLegendsAnalyser/DbzLegendsRemaster/VS_EXE/EffectSystem.cs` et les fichiers qui appellent ces fonctions.
- Étapes : gabarit commun de la phase 4.
- Validation : décompilation typée relue ; build 0 erreur ; vérificateur d'adresses tenu.
- Commit : `feat(vs): name and type EffectSystem functions, batch 2`

### ⏳ T4.28 — EffectSystem.cs, lot 3/3 : `FUN_80045130`

- Objectif : rôle, prototype et nom de ces fonctions (1764 octets de code).
- Sources : Ghidra `/VS.EXE`. Fichiers : `custom-tools/DbzLegendsAnalyser/DbzLegendsRemaster/VS_EXE/EffectSystem.cs` et les fichiers qui appellent ces fonctions.
- Étapes : gabarit commun de la phase 4.
- Validation : décompilation typée relue ; build 0 erreur ; vérificateur d'adresses tenu.
- Commit : `feat(vs): name and type EffectSystem functions, batch 3`

### ⏳ T4.29 — PrimitivePools.cs, lot 1/2 : `FUN_80060d18`, `FUN_80060ecc`, `FUN_80060f88`, `FUN_80060fec`

- Objectif : rôle, prototype et nom de ces fonctions (1260 octets de code).
- Sources : Ghidra `/VS.EXE`. Fichiers : `custom-tools/DbzLegendsAnalyser/DbzLegendsRemaster/VS_EXE/PrimitivePools.cs` et les fichiers qui appellent ces fonctions.
- Étapes : gabarit commun de la phase 4.
- Validation : décompilation typée relue ; build 0 erreur ; vérificateur d'adresses tenu.
- Commit : `feat(vs): name and type PrimitivePools functions, batch 1`

### ⏳ T4.30 — PrimitivePools.cs, lot 2/2 : `FUN_80061204`

- Objectif : rôle, prototype et nom de ces fonctions (216 octets de code).
- Sources : Ghidra `/VS.EXE`. Fichiers : `custom-tools/DbzLegendsAnalyser/DbzLegendsRemaster/VS_EXE/PrimitivePools.cs` et les fichiers qui appellent ces fonctions.
- Étapes : gabarit commun de la phase 4.
- Validation : décompilation typée relue ; build 0 erreur ; vérificateur d'adresses tenu.
- Commit : `feat(vs): name and type PrimitivePools functions, batch 2`

### ⏳ T4.31 — StageBackdrop.cs, lot 1/1 : `FUN_80041724`, `FUN_80041aa8`, `FUN_80041d20`, `FUN_80051758`

- Objectif : rôle, prototype et nom de ces fonctions (2348 octets de code).
- Sources : Ghidra `/VS.EXE`. Fichiers : `custom-tools/DbzLegendsAnalyser/DbzLegendsRemaster/VS_EXE/StageBackdrop.cs` et les fichiers qui appellent ces fonctions.
- Étapes : gabarit commun de la phase 4.
- Validation : décompilation typée relue ; build 0 erreur ; vérificateur d'adresses tenu.
- Commit : `feat(vs): name and type StageBackdrop functions, batch 1`

### ⏳ T4.32 — BattleManager.cs, lot 1/6 : `FUN_80026ac0`, `FUN_80026d08`, `FUN_800290d0`, `FUN_80055e3c`

- Objectif : rôle, prototype et nom de ces fonctions (968 octets de code).
- Sources : Ghidra `/VS.EXE`. Fichiers : `custom-tools/DbzLegendsAnalyser/DbzLegendsRemaster/VS_EXE/BattleManager.cs` et les fichiers qui appellent ces fonctions.
- Étapes : gabarit commun de la phase 4.
- Validation : décompilation typée relue ; build 0 erreur ; vérificateur d'adresses tenu.
- Commit : `feat(vs): name and type BattleManager functions, batch 1`

### ⏳ T4.33 — BattleManager.cs, lot 2/6 : `FUN_80055ee0`, `FUN_800578e0`, `FUN_80057a40`, `FUN_80057a7c`

- Objectif : rôle, prototype et nom de ces fonctions (2292 octets de code).
- Sources : Ghidra `/VS.EXE`. Fichiers : `custom-tools/DbzLegendsAnalyser/DbzLegendsRemaster/VS_EXE/BattleManager.cs` et les fichiers qui appellent ces fonctions.
- Étapes : gabarit commun de la phase 4.
- Validation : décompilation typée relue ; build 0 erreur ; vérificateur d'adresses tenu.
- Commit : `feat(vs): name and type BattleManager functions, batch 2`

### ⏳ T4.34 — BattleManager.cs, lot 3/6 : `FUN_80058120`

- Objectif : rôle, prototype et nom de ces fonctions (536 octets de code).
- Sources : Ghidra `/VS.EXE`. Fichiers : `custom-tools/DbzLegendsAnalyser/DbzLegendsRemaster/VS_EXE/BattleManager.cs` et les fichiers qui appellent ces fonctions.
- Étapes : gabarit commun de la phase 4.
- Validation : décompilation typée relue ; build 0 erreur ; vérificateur d'adresses tenu.
- Commit : `feat(vs): name and type BattleManager functions, batch 3`

### ⏳ T4.35 — BattleManager.cs, lot 4/6 : `FUN_800594b4`

- Objectif : rôle, prototype et nom de ces fonctions (2528 octets de code).
- Sources : Ghidra `/VS.EXE`. Fichiers : `custom-tools/DbzLegendsAnalyser/DbzLegendsRemaster/VS_EXE/BattleManager.cs` et les fichiers qui appellent ces fonctions.
- Étapes : gabarit commun de la phase 4.
- Validation : décompilation typée relue ; build 0 erreur ; vérificateur d'adresses tenu.
- Commit : `feat(vs): name and type BattleManager functions, batch 4`

### ⏳ T4.36 — BattleManager.cs, lot 5/6 : `FUN_8005a104`, `FUN_8005cf78`, `FUN_8005d1f4`, `FUN_8005ecf4`

- Objectif : rôle, prototype et nom de ces fonctions (1296 octets de code).
- Sources : Ghidra `/VS.EXE`. Fichiers : `custom-tools/DbzLegendsAnalyser/DbzLegendsRemaster/VS_EXE/BattleManager.cs` et les fichiers qui appellent ces fonctions.
- Étapes : gabarit commun de la phase 4.
- Validation : décompilation typée relue ; build 0 erreur ; vérificateur d'adresses tenu.
- Commit : `feat(vs): name and type BattleManager functions, batch 5`

### ⏳ T4.37 — BattleManager.cs, lot 6/6 : `FUN_8005ee5c`

- Objectif : rôle, prototype et nom de ces fonctions (196 octets de code).
- Sources : Ghidra `/VS.EXE`. Fichiers : `custom-tools/DbzLegendsAnalyser/DbzLegendsRemaster/VS_EXE/BattleManager.cs` et les fichiers qui appellent ces fonctions.
- Étapes : gabarit commun de la phase 4.
- Validation : décompilation typée relue ; build 0 erreur ; vérificateur d'adresses tenu.
- Commit : `feat(vs): name and type BattleManager functions, batch 6`

### ⏳ T4.38 — BattleScene.cs, lot 1/5 : `FUN_80035030`, `FUN_800356dc`, `FUN_80036540`

- Objectif : rôle, prototype et nom de ces fonctions (2368 octets de code).
- Sources : Ghidra `/VS.EXE`. Fichiers : `custom-tools/DbzLegendsAnalyser/DbzLegendsRemaster/VS_EXE/BattleScene.cs` et les fichiers qui appellent ces fonctions.
- Étapes : gabarit commun de la phase 4.
- Validation : décompilation typée relue ; build 0 erreur ; vérificateur d'adresses tenu.
- Commit : `feat(vs): name and type BattleScene functions, batch 1`

### ⏳ T4.39 — BattleScene.cs, lot 2/5 : `FUN_800365f8`, `FUN_800366b0`

- Objectif : rôle, prototype et nom de ces fonctions (368 octets de code).
- Sources : Ghidra `/VS.EXE`. Fichiers : `custom-tools/DbzLegendsAnalyser/DbzLegendsRemaster/VS_EXE/BattleScene.cs` et les fichiers qui appellent ces fonctions.
- Étapes : gabarit commun de la phase 4.
- Validation : décompilation typée relue ; build 0 erreur ; vérificateur d'adresses tenu.
- Commit : `feat(vs): name and type BattleScene functions, batch 2`

### ⏳ T4.40 — BattleScene.cs, lot 3/5 : `FUN_80036a64`, `FUN_8005ec4c`

- Objectif : rôle, prototype et nom de ces fonctions (2344 octets de code).
- Sources : Ghidra `/VS.EXE`. Fichiers : `custom-tools/DbzLegendsAnalyser/DbzLegendsRemaster/VS_EXE/BattleScene.cs` et les fichiers qui appellent ces fonctions.
- Étapes : gabarit commun de la phase 4.
- Validation : décompilation typée relue ; build 0 erreur ; vérificateur d'adresses tenu.
- Commit : `feat(vs): name and type BattleScene functions, batch 3`

### ⏳ T4.41 — BattleScene.cs, lot 4/5 : `FUN_8005ec8c`, `FUN_8005ed28`, `FUN_8005ed70`, `FUN_800600b0`

- Objectif : rôle, prototype et nom de ces fonctions (488 octets de code).
- Sources : Ghidra `/VS.EXE`. Fichiers : `custom-tools/DbzLegendsAnalyser/DbzLegendsRemaster/VS_EXE/BattleScene.cs` et les fichiers qui appellent ces fonctions.
- Étapes : gabarit commun de la phase 4.
- Validation : décompilation typée relue ; build 0 erreur ; vérificateur d'adresses tenu.
- Commit : `feat(vs): name and type BattleScene functions, batch 4`

### ⏳ T4.42 — BattleScene.cs, lot 5/5 : `FUN_800602dc`

- Objectif : rôle, prototype et nom de ces fonctions (136 octets de code).
- Sources : Ghidra `/VS.EXE`. Fichiers : `custom-tools/DbzLegendsAnalyser/DbzLegendsRemaster/VS_EXE/BattleScene.cs` et les fichiers qui appellent ces fonctions.
- Étapes : gabarit commun de la phase 4.
- Validation : décompilation typée relue ; build 0 erreur ; vérificateur d'adresses tenu.
- Commit : `feat(vs): name and type BattleScene functions, batch 5`

### ⏳ T4.43 — SceneTransition.cs, lot 1/4 : `FUN_80026424`, `FUN_800297b0`, `FUN_800299e8`, `FUN_8002c424`

- Objectif : rôle, prototype et nom de ces fonctions (752 octets de code).
- Sources : Ghidra `/VS.EXE`. Fichiers : `custom-tools/DbzLegendsAnalyser/DbzLegendsRemaster/VS_EXE/SceneTransition.cs` et les fichiers qui appellent ces fonctions.
- Étapes : gabarit commun de la phase 4.
- Validation : décompilation typée relue ; build 0 erreur ; vérificateur d'adresses tenu.
- Commit : `feat(vs): name and type SceneTransition functions, batch 1`

### ⏳ T4.44 — SceneTransition.cs, lot 2/4 : `FUN_8002c478`, `FUN_800304f0`, `FUN_80030548`, `FUN_80031dc8`

- Objectif : rôle, prototype et nom de ces fonctions (500 octets de code).
- Sources : Ghidra `/VS.EXE`. Fichiers : `custom-tools/DbzLegendsAnalyser/DbzLegendsRemaster/VS_EXE/SceneTransition.cs` et les fichiers qui appellent ces fonctions.
- Étapes : gabarit commun de la phase 4.
- Validation : décompilation typée relue ; build 0 erreur ; vérificateur d'adresses tenu.
- Commit : `feat(vs): name and type SceneTransition functions, batch 2`

### ⏳ T4.45 — SceneTransition.cs, lot 3/4 : `FUN_80031e34`, `FUN_80031eac`, `FUN_80031f14`, `FUN_80031f70`

- Objectif : rôle, prototype et nom de ces fonctions (428 octets de code).
- Sources : Ghidra `/VS.EXE`. Fichiers : `custom-tools/DbzLegendsAnalyser/DbzLegendsRemaster/VS_EXE/SceneTransition.cs` et les fichiers qui appellent ces fonctions.
- Étapes : gabarit commun de la phase 4.
- Validation : décompilation typée relue ; build 0 erreur ; vérificateur d'adresses tenu.
- Commit : `feat(vs): name and type SceneTransition functions, batch 3`

### ⏳ T4.46 — SceneTransition.cs, lot 4/4 : `FUN_80031fe0`, `FUN_80055dfc`

- Objectif : rôle, prototype et nom de ces fonctions (404 octets de code).
- Sources : Ghidra `/VS.EXE`. Fichiers : `custom-tools/DbzLegendsAnalyser/DbzLegendsRemaster/VS_EXE/SceneTransition.cs` et les fichiers qui appellent ces fonctions.
- Étapes : gabarit commun de la phase 4.
- Validation : décompilation typée relue ; build 0 erreur ; vérificateur d'adresses tenu.
- Commit : `feat(vs): name and type SceneTransition functions, batch 4`

### ⏳ T4.47 — SceneGeometry.cs, lot 1/1 : `FUN_800319ac`, `FUN_80031ab8`

- Objectif : rôle, prototype et nom de ces fonctions (432 octets de code).
- Sources : Ghidra `/VS.EXE`. Fichiers : `custom-tools/DbzLegendsAnalyser/DbzLegendsRemaster/VS_EXE/SceneGeometry.cs` et les fichiers qui appellent ces fonctions.
- Étapes : gabarit commun de la phase 4.
- Validation : décompilation typée relue ; build 0 erreur ; vérificateur d'adresses tenu.
- Commit : `feat(vs): name and type SceneGeometry functions, batch 1`

### ⏳ T4.48 — Roster.cs, lot 1/1 : `FUN_8005cbe0`

- Objectif : rôle, prototype et nom de ces fonctions (920 octets de code).
- Sources : Ghidra `/VS.EXE`. Fichiers : `custom-tools/DbzLegendsAnalyser/DbzLegendsRemaster/VS_EXE/Roster.cs` et les fichiers qui appellent ces fonctions.
- Étapes : gabarit commun de la phase 4.
- Validation : décompilation typée relue ; build 0 erreur ; vérificateur d'adresses tenu.
- Commit : `feat(vs): name and type Roster functions, batch 1`

### ⏳ T4.49 — VS_EXE_exe.cs, lot 1/3 : `FUN_80026a68`, `FUN_80034d98`, `FUN_80040f30`, `FUN_800411b4`

- Objectif : rôle, prototype et nom de ces fonctions (1100 octets de code).
- Sources : Ghidra `/VS.EXE`. Fichiers : `custom-tools/DbzLegendsAnalyser/DbzLegendsRemaster/VS_EXE/VS_EXE_exe.cs` et les fichiers qui appellent ces fonctions.
- Étapes : gabarit commun de la phase 4.
- Validation : décompilation typée relue ; build 0 erreur ; vérificateur d'adresses tenu.
- Commit : `feat(vs): name and type VS_EXE_exe functions, batch 1`

### ⏳ T4.50 — VS_EXE_exe.cs, lot 2/3 : `FUN_800414ec`, `FUN_80061bd8`, `FUN_80062684`, `FUN_80062a1c`

- Objectif : rôle, prototype et nom de ces fonctions (2148 octets de code).
- Sources : Ghidra `/VS.EXE`. Fichiers : `custom-tools/DbzLegendsAnalyser/DbzLegendsRemaster/VS_EXE/VS_EXE_exe.cs` et les fichiers qui appellent ces fonctions.
- Étapes : gabarit commun de la phase 4.
- Validation : décompilation typée relue ; build 0 erreur ; vérificateur d'adresses tenu.
- Commit : `feat(vs): name and type VS_EXE_exe functions, batch 2`

### ⏳ T4.51 — VS_EXE_exe.cs, lot 3/3 : `FUN_80062b5c`

- Objectif : rôle, prototype et nom de ces fonctions (348 octets de code).
- Sources : Ghidra `/VS.EXE`. Fichiers : `custom-tools/DbzLegendsAnalyser/DbzLegendsRemaster/VS_EXE/VS_EXE_exe.cs` et les fichiers qui appellent ces fonctions.
- Étapes : gabarit commun de la phase 4.
- Validation : décompilation typée relue ; build 0 erreur ; vérificateur d'adresses tenu.
- Commit : `feat(vs): name and type VS_EXE_exe functions, batch 3`

### ⏳ T4.52 — FileIo.cs, lot 1/2 : `FUN_80061460`, `FUN_800615cc`, `FUN_80061d4c`, `FUN_80061d98`

- Objectif : rôle, prototype et nom de ces fonctions (932 octets de code).
- Sources : Ghidra `/VS.EXE`. Fichiers : `custom-tools/DbzLegendsAnalyser/DbzLegendsRemaster/VS_EXE/FileIo.cs` et les fichiers qui appellent ces fonctions.
- Étapes : gabarit commun de la phase 4.
- Validation : décompilation typée relue ; build 0 erreur ; vérificateur d'adresses tenu.
- Commit : `feat(vs): name and type FileIo functions, batch 1`

### ⏳ T4.53 — FileIo.cs, lot 2/2 : `FUN_80061ed8`

- Objectif : rôle, prototype et nom de ces fonctions (68 octets de code).
- Sources : Ghidra `/VS.EXE`. Fichiers : `custom-tools/DbzLegendsAnalyser/DbzLegendsRemaster/VS_EXE/FileIo.cs` et les fichiers qui appellent ces fonctions.
- Étapes : gabarit commun de la phase 4.
- Validation : décompilation typée relue ; build 0 erreur ; vérificateur d'adresses tenu.
- Commit : `feat(vs): name and type FileIo functions, batch 2`

### ⏳ T4.54 — Heap.cs, lot 1/1 : `FUN_800620b0`, `FUN_80062f54`, `FUN_80062f94`, `FUN_800631c8`

- Objectif : rôle, prototype et nom de ces fonctions (780 octets de code).
- Sources : Ghidra `/VS.EXE`. Fichiers : `custom-tools/DbzLegendsAnalyser/DbzLegendsRemaster/VS_EXE/Heap.cs` et les fichiers qui appellent ces fonctions.
- Étapes : gabarit commun de la phase 4.
- Validation : décompilation typée relue ; build 0 erreur ; vérificateur d'adresses tenu.
- Commit : `feat(vs): name and type Heap functions, batch 1`

### ⏳ T4.55 — MemoryCard.cs, lot 1/5 : `FUN_80022084`, `FUN_800220f4`, `FUN_80022198`, `FUN_80022230`

- Objectif : rôle, prototype et nom de ces fonctions (444 octets de code).
- Sources : Ghidra `/VS.EXE`. Fichiers : `custom-tools/DbzLegendsAnalyser/DbzLegendsRemaster/VS_EXE/MemoryCard.cs` et les fichiers qui appellent ces fonctions.
- Étapes : gabarit commun de la phase 4.
- Validation : décompilation typée relue ; build 0 erreur ; vérificateur d'adresses tenu.
- Commit : `feat(vs): name and type MemoryCard functions, batch 1`

### ⏳ T4.56 — MemoryCard.cs, lot 2/5 : `FUN_800222a4`, `FUN_80022318`, `FUN_80022360`, `FUN_80022510`

- Objectif : rôle, prototype et nom de ces fonctions (844 octets de code).
- Sources : Ghidra `/VS.EXE`. Fichiers : `custom-tools/DbzLegendsAnalyser/DbzLegendsRemaster/VS_EXE/MemoryCard.cs` et les fichiers qui appellent ces fonctions.
- Étapes : gabarit commun de la phase 4.
- Validation : décompilation typée relue ; build 0 erreur ; vérificateur d'adresses tenu.
- Commit : `feat(vs): name and type MemoryCard functions, batch 2`

### ⏳ T4.57 — MemoryCard.cs, lot 3/5 : `FUN_80022758`, `FUN_800229a4`, `FUN_80022a34`, `FUN_80022a5c`

- Objectif : rôle, prototype et nom de ces fonctions (508 octets de code).
- Sources : Ghidra `/VS.EXE`. Fichiers : `custom-tools/DbzLegendsAnalyser/DbzLegendsRemaster/VS_EXE/MemoryCard.cs` et les fichiers qui appellent ces fonctions.
- Étapes : gabarit commun de la phase 4.
- Validation : décompilation typée relue ; build 0 erreur ; vérificateur d'adresses tenu.
- Commit : `feat(vs): name and type MemoryCard functions, batch 3`

### ⏳ T4.58 — MemoryCard.cs, lot 4/5 : `FUN_80022a88`, `FUN_80022ab0`

- Objectif : rôle, prototype et nom de ces fonctions (2188 octets de code).
- Sources : Ghidra `/VS.EXE`. Fichiers : `custom-tools/DbzLegendsAnalyser/DbzLegendsRemaster/VS_EXE/MemoryCard.cs` et les fichiers qui appellent ces fonctions.
- Étapes : gabarit commun de la phase 4.
- Validation : décompilation typée relue ; build 0 erreur ; vérificateur d'adresses tenu.
- Commit : `feat(vs): name and type MemoryCard functions, batch 4`

### ⏳ T4.59 — MemoryCard.cs, lot 5/5 : `FUN_80023314`

- Objectif : rôle, prototype et nom de ces fonctions (1404 octets de code).
- Sources : Ghidra `/VS.EXE`. Fichiers : `custom-tools/DbzLegendsAnalyser/DbzLegendsRemaster/VS_EXE/MemoryCard.cs` et les fichiers qui appellent ces fonctions.
- Étapes : gabarit commun de la phase 4.
- Validation : décompilation typée relue ; build 0 erreur ; vérificateur d'adresses tenu.
- Commit : `feat(vs): name and type MemoryCard functions, batch 5`

### ⏳ T4.60 — SoundDriver.cs, lot 1/4 : `FUN_8005d1fc`, `FUN_8005d25c`

- Objectif : rôle, prototype et nom de ces fonctions (2172 octets de code).
- Sources : Ghidra `/VS.EXE`. Fichiers : `custom-tools/DbzLegendsAnalyser/DbzLegendsRemaster/VS_EXE/SoundDriver.cs` et les fichiers qui appellent ces fonctions.
- Étapes : gabarit commun de la phase 4.
- Validation : décompilation typée relue ; build 0 erreur ; vérificateur d'adresses tenu.
- Commit : `feat(vs): name and type SoundDriver functions, batch 1`

### ⏳ T4.61 — SoundDriver.cs, lot 2/4 : `FUN_8005da78`

- Objectif : rôle, prototype et nom de ces fonctions (1908 octets de code).
- Sources : Ghidra `/VS.EXE`. Fichiers : `custom-tools/DbzLegendsAnalyser/DbzLegendsRemaster/VS_EXE/SoundDriver.cs` et les fichiers qui appellent ces fonctions.
- Étapes : gabarit commun de la phase 4.
- Validation : décompilation typée relue ; build 0 erreur ; vérificateur d'adresses tenu.
- Commit : `feat(vs): name and type SoundDriver functions, batch 2`

### ⏳ T4.62 — SoundDriver.cs, lot 3/4 : `FUN_8005e1ec`

- Objectif : rôle, prototype et nom de ces fonctions (1696 octets de code).
- Sources : Ghidra `/VS.EXE`. Fichiers : `custom-tools/DbzLegendsAnalyser/DbzLegendsRemaster/VS_EXE/SoundDriver.cs` et les fichiers qui appellent ces fonctions.
- Étapes : gabarit commun de la phase 4.
- Validation : décompilation typée relue ; build 0 erreur ; vérificateur d'adresses tenu.
- Commit : `feat(vs): name and type SoundDriver functions, batch 3`

### ⏳ T4.63 — SoundDriver.cs, lot 4/4 : `FUN_8005f068`, `FUN_8005f480`, `FUN_8005f660`

- Objectif : rôle, prototype et nom de ces fonctions (1388 octets de code).
- Sources : Ghidra `/VS.EXE`. Fichiers : `custom-tools/DbzLegendsAnalyser/DbzLegendsRemaster/VS_EXE/SoundDriver.cs` et les fichiers qui appellent ces fonctions.
- Étapes : gabarit commun de la phase 4.
- Validation : décompilation typée relue ; build 0 erreur ; vérificateur d'adresses tenu.
- Commit : `feat(vs): name and type SoundDriver functions, batch 4`

### ⏳ T4.64 — SoundEffects.cs, lot 1/4 : `FUN_8005ef20`, `FUN_8005f530`, `FUN_8005fb9c`, `FUN_8005fcec`

- Objectif : rôle, prototype et nom de ces fonctions (988 octets de code).
- Sources : Ghidra `/VS.EXE`. Fichiers : `custom-tools/DbzLegendsAnalyser/DbzLegendsRemaster/VS_EXE/SoundEffects.cs` et les fichiers qui appellent ces fonctions.
- Étapes : gabarit commun de la phase 4.
- Validation : décompilation typée relue ; build 0 erreur ; vérificateur d'adresses tenu.
- Commit : `feat(vs): name and type SoundEffects functions, batch 1`

### ⏳ T4.65 — SoundEffects.cs, lot 2/4 : `FUN_8005fd9c`, `FUN_8005ff5c`, `FUN_80060144`, `FUN_80060364`

- Objectif : rôle, prototype et nom de ces fonctions (1472 octets de code).
- Sources : Ghidra `/VS.EXE`. Fichiers : `custom-tools/DbzLegendsAnalyser/DbzLegendsRemaster/VS_EXE/SoundEffects.cs` et les fichiers qui appellent ces fonctions.
- Étapes : gabarit commun de la phase 4.
- Validation : décompilation typée relue ; build 0 erreur ; vérificateur d'adresses tenu.
- Commit : `feat(vs): name and type SoundEffects functions, batch 2`

### ⏳ T4.66 — SoundEffects.cs, lot 3/4 : `FUN_80060478`, `FUN_800605d8`, `FUN_8006071c`, `FUN_800609ec`

- Objectif : rôle, prototype et nom de ces fonctions (1400 octets de code).
- Sources : Ghidra `/VS.EXE`. Fichiers : `custom-tools/DbzLegendsAnalyser/DbzLegendsRemaster/VS_EXE/SoundEffects.cs` et les fichiers qui appellent ces fonctions.
- Étapes : gabarit commun de la phase 4.
- Validation : décompilation typée relue ; build 0 erreur ; vérificateur d'adresses tenu.
- Commit : `feat(vs): name and type SoundEffects functions, batch 3`

### ⏳ T4.67 — SoundEffects.cs, lot 4/4 : `FUN_80060a88`, `FUN_80060c58`, `FUN_80062cb8`

- Objectif : rôle, prototype et nom de ces fonctions (840 octets de code).
- Sources : Ghidra `/VS.EXE`. Fichiers : `custom-tools/DbzLegendsAnalyser/DbzLegendsRemaster/VS_EXE/SoundEffects.cs` et les fichiers qui appellent ces fonctions.
- Étapes : gabarit commun de la phase 4.
- Validation : décompilation typée relue ; build 0 erreur ; vérificateur d'adresses tenu.
- Commit : `feat(vs): name and type SoundEffects functions, batch 4`

### ⏳ T4.68 — AnimCmdSound.cs, lot 1/1 : `FUN_80060120`, `FUN_8006012c`

- Objectif : rôle, prototype et nom de ces fonctions (36 octets de code).
- Sources : Ghidra `/VS.EXE`. Fichiers : `custom-tools/DbzLegendsAnalyser/DbzLegendsRemaster/VS_EXE/AnimCmdSound.cs` et les fichiers qui appellent ces fonctions.
- Étapes : gabarit commun de la phase 4.
- Validation : décompilation typée relue ; build 0 erreur ; vérificateur d'adresses tenu.
- Commit : `feat(vs): name and type AnimCmdSound functions, batch 1`

---

## Phase 5 — Les globaux lus par le jeu

Gabarit commun : pour chaque global, lire ses écrivains puis ses lecteurs ; lui donner un type (largeur confirmée sur les instructions, tableau si un index le parcourt) et un nom si le rôle est prouvé ; reporter le nom dans le portage s'il déclare cette adresse. Lots de 10 globaux par références décroissantes dans chaque zone.

### ⏳ T5.1 — Globaux 0x8008D000..0x8008DFFF (données adressées par gp), lot 1/17

- Objectif : type et nom de `DAT_8008d284` (109 réf.), `DAT_8008d320` (53 réf.), `DAT_8008d340` (45 réf.), `DAT_8008d3a4` (39 réf.), `DAT_8008d518` (39 réf.), `DAT_8008d3a5` (38 réf.), `DAT_8008d3a6` (38 réf.), `DAT_8008d260` (32 réf.), `DAT_8008d534` (29 réf.), `DAT_8008d268` (28 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x8008D000..0x8008DFFF, batch 1`

### ⏳ T5.2 — Globaux 0x8008D000..0x8008DFFF (données adressées par gp), lot 2/17

- Objectif : type et nom de `DAT_8008d384` (28 réf.), `DAT_8008d420` (25 réf.), `DAT_8008d10e` (24 réf.), `DAT_8008d398` (23 réf.), `DAT_8008d43c` (21 réf.), `DAT_8008d3c0` (19 réf.), `DAT_8008d124` (18 réf.), `DAT_8008d152` (18 réf.), `DAT_8008d338` (17 réf.), `DAT_8008d10c` (16 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x8008D000..0x8008DFFF, batch 2`

### ⏳ T5.3 — Globaux 0x8008D000..0x8008DFFF (données adressées par gp), lot 3/17

- Objectif : type et nom de `DAT_8008d110` (16 réf.), `DAT_8008d3f4` (14 réf.), `DAT_8008d146` (10 réf.), `DAT_8008d210` (10 réf.), `DAT_8008d168` (9 réf.), `DAT_8008d2a0` (9 réf.), `DAT_8008d2e0` (9 réf.), `DAT_8008d160` (8 réf.), `DAT_8008d164` (8 réf.), `DAT_8008d214` (8 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x8008D000..0x8008DFFF, batch 3`

### ⏳ T5.4 — Globaux 0x8008D000..0x8008DFFF (données adressées par gp), lot 4/17

- Objectif : type et nom de `DAT_8008d254` (8 réf.), `DAT_8008d2bc` (8 réf.), `DAT_8008d638` (8 réf.), `DAT_8008d142` (7 réf.), `DAT_8008d25c` (7 réf.), `DAT_8008d264` (7 réf.), `DAT_8008d2b4` (7 réf.), `DAT_8008d3a8` (7 réf.), `DAT_8008d418` (7 réf.), `DAT_8008d144` (6 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x8008D000..0x8008DFFF, batch 4`

### ⏳ T5.5 — Globaux 0x8008D000..0x8008DFFF (données adressées par gp), lot 5/17

- Objectif : type et nom de `DAT_8008d154` (6 réf.), `DAT_8008d3ac` (6 réf.), `DAT_8008d3b8` (6 réf.), `DAT_8008d408` (6 réf.), `DAT_8008d40c` (6 réf.), `DAT_8008d410` (6 réf.), `DAT_8008d414` (6 réf.), `DAT_8008d42c` (6 réf.), `DAT_8008d430` (6 réf.), `DAT_8008d434` (6 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x8008D000..0x8008DFFF, batch 5`

### ⏳ T5.6 — Globaux 0x8008D000..0x8008DFFF (données adressées par gp), lot 6/17

- Objectif : type et nom de `DAT_8008d438` (6 réf.), `DAT_8008d440` (6 réf.), `DAT_8008d48c` (6 réf.), `DAT_8008d51c` (6 réf.), `DAT_8008d0fc` (5 réf.), `DAT_8008d104` (5 réf.), `DAT_8008d134` (5 réf.), `DAT_8008d138` (5 réf.), `DAT_8008d13c` (5 réf.), `DAT_8008d14c` (5 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x8008D000..0x8008DFFF, batch 6`

### ⏳ T5.7 — Globaux 0x8008D000..0x8008DFFF (données adressées par gp), lot 7/17

- Objectif : type et nom de `DAT_8008d14e` (5 réf.), `DAT_8008d212` (5 réf.), `DAT_8008d29c` (5 réf.), `DAT_8008d2bd` (5 réf.), `DAT_8008d2be` (5 réf.), `DAT_8008d2bf` (5 réf.), `DAT_8008d2c0` (5 réf.), `DAT_8008d3b0` (5 réf.), `DAT_8008d3bc` (5 réf.), `DAT_8008d4f0` (5 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x8008D000..0x8008DFFF, batch 7`

### ⏳ T5.8 — Globaux 0x8008D000..0x8008DFFF (données adressées par gp), lot 8/17

- Objectif : type et nom de `DAT_8008d5f8` (5 réf.), `DAT_8008d634` (5 réf.), `DAT_8008d100` (4 réf.), `DAT_8008d108` (4 réf.), `DAT_8008d128` (4 réf.), `DAT_8008d14a` (4 réf.), `DAT_8008d158` (4 réf.), `DAT_8008d15a` (4 réf.), `DAT_8008d15e` (4 réf.), `DAT_8008d270` (4 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x8008D000..0x8008DFFF, batch 8`

### ⏳ T5.9 — Globaux 0x8008D000..0x8008DFFF (données adressées par gp), lot 9/17

- Objectif : type et nom de `DAT_8008d2dc` (4 réf.), `DAT_8008d2f0` (4 réf.), `DAT_8008d444` (4 réf.), `DAT_8008d458` (4 réf.), `DAT_8008d610` (4 réf.), `DAT_8008d114` (3 réf.), `DAT_8008d116` (3 réf.), `DAT_8008d118` (3 réf.), `DAT_8008d130` (3 réf.), `DAT_8008d156` (3 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x8008D000..0x8008DFFF, batch 9`

### ⏳ T5.10 — Globaux 0x8008D000..0x8008DFFF (données adressées par gp), lot 10/17

- Objectif : type et nom de `DAT_8008d15c` (3 réf.), `DAT_8008d184` (3 réf.), `DAT_8008d216` (3 réf.), `DAT_8008d244` (3 réf.), `DAT_8008d258` (3 réf.), `DAT_8008d298` (3 réf.), `DAT_8008d2b0` (3 réf.), `DAT_8008d2d8` (3 réf.), `DAT_8008d2f8` (3 réf.), `DAT_8008d48e` (3 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x8008D000..0x8008DFFF, batch 10`

### ⏳ T5.11 — Globaux 0x8008D000..0x8008DFFF (données adressées par gp), lot 11/17

- Objectif : type et nom de `DAT_8008d490` (3 réf.), `DAT_8008d492` (3 réf.), `DAT_8008d53c` (3 réf.), `DAT_8008d63c` (3 réf.), `DAT_8008d640` (3 réf.), `DAT_8008d11c` (2 réf.), `DAT_8008d11e` (2 réf.), `DAT_8008d120` (2 réf.), `DAT_8008d12c` (2 réf.), `DAT_8008d148` (2 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x8008D000..0x8008DFFF, batch 11`

### ⏳ T5.12 — Globaux 0x8008D000..0x8008DFFF (données adressées par gp), lot 12/17

- Objectif : type et nom de `DAT_8008d150` (2 réf.), `DAT_8008d185` (2 réf.), `DAT_8008d248` (2 réf.), `DAT_8008d274` (2 réf.), `DAT_8008d280` (2 réf.), `DAT_8008d288` (2 réf.), `DAT_8008d290` (2 réf.), `DAT_8008d2d4` (2 réf.), `DAT_8008d2e8` (2 réf.), `DAT_8008d39c` (2 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x8008D000..0x8008DFFF, batch 12`

### ⏳ T5.13 — Globaux 0x8008D000..0x8008DFFF (données adressées par gp), lot 13/17

- Objectif : type et nom de `DAT_8008d3a0` (2 réf.), `DAT_8008d3e4` (2 réf.), `DAT_8008d3ec` (2 réf.), `DAT_8008d41c` (2 réf.), `DAT_8008d428` (2 réf.), `DAT_8008d57c` (2 réf.), `DAT_8008d580` (2 réf.), `DAT_8008d644` (2 réf.), `DAT_8008d650` (2 réf.), `DAT_8008d652` (2 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x8008D000..0x8008DFFF, batch 13`

### ⏳ T5.14 — Globaux 0x8008D000..0x8008DFFF (données adressées par gp), lot 14/17

- Objectif : type et nom de `DAT_8008d654` (2 réf.), `DAT_8008d28c` (1 réf.), `DAT_8008d294` (1 réf.), `DAT_8008d2b5` (1 réf.), `DAT_8008d2d0` (1 réf.), `DAT_8008d334` (1 réf.), `DAT_8008d35c` (1 réf.), `DAT_8008d3b4` (1 réf.), `DAT_8008d3d0` (1 réf.), `DAT_8008d3d4` (1 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x8008D000..0x8008DFFF, batch 14`

### ⏳ T5.15 — Globaux 0x8008D000..0x8008DFFF (données adressées par gp), lot 15/17

- Objectif : type et nom de `DAT_8008d3d8` (1 réf.), `DAT_8008d3e0` (1 réf.), `DAT_8008d3e8` (1 réf.), `DAT_8008d3f8` (1 réf.), `DAT_8008d424` (1 réf.), `DAT_8008d448` (1 réf.), `DAT_8008d494` (1 réf.), `DAT_8008d4dc` (1 réf.), `DAT_8008d52c` (1 réf.), `DAT_8008d530` (1 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x8008D000..0x8008DFFF, batch 15`

### ⏳ T5.16 — Globaux 0x8008D000..0x8008DFFF (données adressées par gp), lot 16/17

- Objectif : type et nom de `DAT_8008d5fc` (1 réf.), `DAT_8008d5fd` (1 réf.), `DAT_8008d5fe` (1 réf.), `DAT_8008d600` (1 réf.), `DAT_8008d602` (1 réf.), `DAT_8008d604` (1 réf.), `DAT_8008d606` (1 réf.), `DAT_8008d608` (1 réf.), `DAT_8008d60a` (1 réf.), `DAT_8008d60c` (1 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x8008D000..0x8008DFFF, batch 16`

### ⏳ T5.17 — Globaux 0x8008D000..0x8008DFFF (données adressées par gp), lot 17/17

- Objectif : type et nom de `DAT_8008d60e` (1 réf.), `DAT_8008d614` (1 réf.), `DAT_8008d630` (1 réf.), `DAT_8008d648` (1 réf.), `DAT_8008d64c` (1 réf.), `DAT_8008d64e` (1 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x8008D000..0x8008DFFF, batch 17`

### ⏳ T5.18 — Globaux 0x801FF000..0x801FFFFF (bloc de passage), lot 1/6

- Objectif : type et nom de `DAT_801ff068` (28 réf.), `DAT_801ff200` (20 réf.), `DAT_801ff00a` (19 réf.), `DAT_801ff218` (15 réf.), `DAT_801ff010` (14 réf.), `DAT_801ff018` (14 réf.), `DAT_801ff208` (14 réf.), `DAT_801ff016` (13 réf.), `DAT_801ff100` (13 réf.), `DAT_801ff002` (12 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x801FF000..0x801FFFFF, batch 1`

### ⏳ T5.19 — Globaux 0x801FF000..0x801FFFFF (bloc de passage), lot 2/6

- Objectif : type et nom de `DAT_801ff228` (11 réf.), `DAT_801ff00c` (10 réf.), `DAT_801ff01c` (8 réf.), `DAT_801ff004` (7 réf.), `DAT_801ff014` (7 réf.), `DAT_801ff006` (6 réf.), `DAT_801ff01e` (5 réf.), `DAT_801ff204` (5 réf.), `DAT_801ff058` (4 réf.), `DAT_801ff1f8` (3 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x801FF000..0x801FFFFF, batch 2`

### ⏳ T5.20 — Globaux 0x801FF000..0x801FFFFF (bloc de passage), lot 3/6

- Objectif : type et nom de `DAT_801ff202` (3 réf.), `DAT_801ff210` (3 réf.), `DAT_801ff21a` (3 réf.), `DAT_801ff05e` (2 réf.), `DAT_801ff05f` (2 réf.), `DAT_801ff060` (2 réf.), `DAT_801ff102` (2 réf.), `DAT_801ff104` (2 réf.), `DAT_801ff106` (2 réf.), `DAT_801ff108` (2 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x801FF000..0x801FFFFF, batch 3`

### ⏳ T5.21 — Globaux 0x801FF000..0x801FFFFF (bloc de passage), lot 4/6

- Objectif : type et nom de `DAT_801ff20a` (2 réf.), `DAT_801ff21c` (2 réf.), `DAT_801ff220` (2 réf.), `DAT_801ff224` (2 réf.), `DAT_801ff226` (2 réf.), `DAT_801ff238` (2 réf.), `DAT_801ff020` (1 réf.), `DAT_801ff022` (1 réf.), `DAT_801ff03c` (1 réf.), `DAT_801ff03e` (1 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x801FF000..0x801FFFFF, batch 4`

### ⏳ T5.22 — Globaux 0x801FF000..0x801FFFFF (bloc de passage), lot 5/6

- Objectif : type et nom de `DAT_801ff1d8` (1 réf.), `DAT_801ff1e8` (1 réf.), `DAT_801ff1ec` (1 réf.), `DAT_801ff1f0` (1 réf.), `DAT_801ff1f4` (1 réf.), `DAT_801ff1fa` (1 réf.), `DAT_801ff1fc` (1 réf.), `DAT_801ff1fe` (1 réf.), `DAT_801ff20c` (1 réf.), `DAT_801ff212` (1 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x801FF000..0x801FFFFF, batch 5`

### ⏳ T5.23 — Globaux 0x801FF000..0x801FFFFF (bloc de passage), lot 6/6

- Objectif : type et nom de `DAT_801ff214` (1 réf.), `DAT_801ff216` (1 réf.), `DAT_801ff22a` (1 réf.), `DAT_801ff23a` (1 réf.), `DAT_801ff240` (1 réf.), `DAT_801ff244` (1 réf.), `DAT_801fff00` (1 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x801FF000..0x801FFFFF, batch 6`

### ⏳ T5.24 — Globaux 0x1F800000..0x1F8003FF (scratchpad), lot 1/8

- Objectif : type et nom de `DAT_1f800000` (22 réf.), `DAT_1f8000c8` (22 réf.), `DAT_1f8000d0` (21 réf.), `DAT_1f8000c4` (20 réf.), `DAT_1f8000cc` (20 réf.), `DAT_1f8000b4` (18 réf.), `DAT_1f8000bc` (18 réf.), `DAT_1f800086` (13 réf.), `DAT_1f800128` (13 réf.), `DAT_1f800084` (12 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x1F800000..0x1F8003FF, batch 1`

### ⏳ T5.25 — Globaux 0x1F800000..0x1F8003FF (scratchpad), lot 2/8

- Objectif : type et nom de `DAT_1f80007c` (10 réf.), `DAT_1f80007e` (9 réf.), `DAT_1f800120` (7 réf.), `DAT_1f80012c` (7 réf.), `DAT_1f800020` (6 réf.), `DAT_1f8000c0` (6 réf.), `DAT_1f800058` (5 réf.), `DAT_1f800088` (5 réf.), `DAT_1f8000b8` (5 réf.), `DAT_1f800080` (4 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x1F800000..0x1F8003FF, batch 2`

### ⏳ T5.26 — Globaux 0x1F800000..0x1F8003FF (scratchpad), lot 3/8

- Objectif : type et nom de `DAT_1f80009c` (4 réf.), `DAT_1f800110` (4 réf.), `DAT_1f800114` (4 réf.), `DAT_1f800124` (4 réf.), `DAT_1f800022` (3 réf.), `DAT_1f800024` (3 réf.), `DAT_1f800048` (3 réf.), `DAT_1f80005a` (3 réf.), `DAT_1f800094` (3 réf.), `DAT_1f800014` (2 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x1F800000..0x1F8003FF, batch 3`

### ⏳ T5.27 — Globaux 0x1F800000..0x1F8003FF (scratchpad), lot 4/8

- Objectif : type et nom de `DAT_1f800018` (2 réf.), `DAT_1f80001c` (2 réf.), `DAT_1f800028` (2 réf.), `DAT_1f800030` (2 réf.), `DAT_1f800038` (2 réf.), `DAT_1f800050` (2 réf.), `DAT_1f80005c` (2 réf.), `DAT_1f800060` (2 réf.), `DAT_1f800078` (2 réf.), `DAT_1f80008e` (2 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x1F800000..0x1F8003FF, batch 4`

### ⏳ T5.28 — Globaux 0x1F800000..0x1F8003FF (scratchpad), lot 5/8

- Objectif : type et nom de `DAT_1f800098` (2 réf.), `DAT_1f8000d4` (2 réf.), `DAT_1f8000d8` (2 réf.), `DAT_1f8000dc` (2 réf.), `DAT_1f8000e0` (2 réf.), `DAT_1f8000e4` (2 réf.), `DAT_1f800104` (2 réf.), `DAT_1f800118` (2 réf.), `DAT_1f80011c` (2 réf.), `DAT_1f80002a` (1 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x1F800000..0x1F8003FF, batch 5`

### ⏳ T5.29 — Globaux 0x1F800000..0x1F8003FF (scratchpad), lot 6/8

- Objectif : type et nom de `DAT_1f80002c` (1 réf.), `DAT_1f800032` (1 réf.), `DAT_1f800034` (1 réf.), `DAT_1f80003a` (1 réf.), `DAT_1f80003c` (1 réf.), `DAT_1f80004c` (1 réf.), `DAT_1f800064` (1 réf.), `DAT_1f800068` (1 réf.), `DAT_1f800074` (1 réf.), `DAT_1f80008c` (1 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x1F800000..0x1F8003FF, batch 6`

### ⏳ T5.30 — Globaux 0x1F800000..0x1F8003FF (scratchpad), lot 7/8

- Objectif : type et nom de `DAT_1f800090` (1 réf.), `DAT_1f8000e6` (1 réf.), `DAT_1f8000e8` (1 réf.), `DAT_1f8000ea` (1 réf.), `DAT_1f8000ec` (1 réf.), `DAT_1f8000ee` (1 réf.), `DAT_1f8000f0` (1 réf.), `DAT_1f8000f2` (1 réf.), `DAT_1f8000f4` (1 réf.), `DAT_1f800106` (1 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x1F800000..0x1F8003FF, batch 7`

### ⏳ T5.31 — Globaux 0x1F800000..0x1F8003FF (scratchpad), lot 8/8

- Objectif : type et nom de `DAT_1f800108` (1 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x1F800000..0x1F8003FF, batch 8`

### ⏳ T5.32 — Globaux 0x80080000..0x8008CFFF (tables du jeu), lot 1/20

- Objectif : type et nom de `DAT_80080974` (17 réf.), `DAT_8008096c` (15 réf.), `DAT_80080970` (15 réf.), `DAT_8008097c` (15 réf.), `DAT_80080990` (15 réf.), `DAT_8008099c` (15 réf.), `DAT_80084184` (10 réf.), `DAT_80084186` (10 réf.), `DAT_80084ca4` (10 réf.), `DAT_8008418c` (7 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x80080000..0x8008CFFF, batch 1`

### ⏳ T5.33 — Globaux 0x80080000..0x8008CFFF (tables du jeu), lot 2/20

- Objectif : type et nom de `DAT_8008418e` (7 réf.), `DAT_80082165` (5 réf.), `DAT_80083cb4` (5 réf.), `DAT_80083d42` (5 réf.), `DAT_80083d44` (5 réf.), `DAT_80083cfa` (4 réf.), `DAT_80083cfc` (4 réf.), `DAT_80084188` (4 réf.), `DAT_80084260` (4 réf.), `DAT_800809c0` (3 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x80080000..0x8008CFFF, batch 2`

### ⏳ T5.34 — Globaux 0x80080000..0x8008CFFF (tables du jeu), lot 3/20

- Objectif : type et nom de `DAT_800809c6` (3 réf.), `DAT_800809cc` (3 réf.), `DAT_800809d2` (3 réf.), `DAT_800809d8` (3 réf.), `DAT_800809de` (3 réf.), `DAT_800817d8` (3 réf.), `DAT_800817d9` (3 réf.), `DAT_800821dc` (3 réf.), `DAT_80083d06` (3 réf.), `DAT_80083d08` (3 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x80080000..0x8008CFFF, batch 3`

### ⏳ T5.35 — Globaux 0x80080000..0x8008CFFF (tables du jeu), lot 4/20

- Objectif : type et nom de `DAT_80083d12` (3 réf.), `DAT_80083d14` (3 réf.), `DAT_80083d50` (3 réf.), `DAT_80084ad4` (3 réf.), `DAT_80084ad6` (3 réf.), `DAT_80080aaf` (2 réf.), `DAT_80080ac4` (2 réf.), `DAT_80080ac6` (2 réf.), `DAT_80080aca` (2 réf.), `DAT_80082164` (2 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x80080000..0x8008CFFF, batch 4`

### ⏳ T5.36 — Globaux 0x80080000..0x8008CFFF (tables du jeu), lot 5/20

- Objectif : type et nom de `DAT_80082166` (2 réf.), `DAT_80082de8` (2 réf.), `DAT_80083c78` (2 réf.), `DAT_80083d1e` (2 réf.), `DAT_80083d20` (2 réf.), `DAT_80083d4e` (2 réf.), `DAT_80083d78` (2 réf.), `DAT_80083d7a` (2 réf.), `DAT_80083e02` (2 réf.), `DAT_80083e10` (2 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x80080000..0x8008CFFF, batch 5`

### ⏳ T5.37 — Globaux 0x80080000..0x8008CFFF (tables du jeu), lot 6/20

- Objectif : type et nom de `DAT_80083e30` (2 réf.), `DAT_80083e32` (2 réf.), `DAT_80083e40` (2 réf.), `DAT_80083e42` (2 réf.), `DAT_80083e4c` (2 réf.), `DAT_80083e58` (2 réf.), `DAT_80083f00` (2 réf.), `DAT_80083f0c` (2 réf.), `DAT_8008418a` (2 réf.), `DAT_80084220` (2 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x80080000..0x8008CFFF, batch 6`

### ⏳ T5.38 — Globaux 0x80080000..0x8008CFFF (tables du jeu), lot 7/20

- Objectif : type et nom de `DAT_80084234` (2 réf.), `DAT_80084236` (2 réf.), `DAT_80084238` (2 réf.), `DAT_8008423a` (2 réf.), `DAT_80084262` (2 réf.), `DAT_80084264` (2 réf.), `DAT_80084266` (2 réf.), `DAT_8008428c` (2 réf.), `DAT_800842b8` (2 réf.), `DAT_800843b8` (2 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x80080000..0x8008CFFF, batch 7`

### ⏳ T5.39 — Globaux 0x80080000..0x8008CFFF (tables du jeu), lot 8/20

- Objectif : type et nom de `DAT_80084bc0` (2 réf.), `DAT_80084c10` (2 réf.), `DAT_80084c11` (2 réf.), `DAT_80084c12` (2 réf.), `DAT_80084c68` (2 réf.), `DAT_80084c6a` (2 réf.), `DAT_80084c84` (2 réf.), `DAT_8008096e` (1 réf.), `DAT_80080975` (1 réf.), `DAT_80080976` (1 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x80080000..0x8008CFFF, batch 8`

### ⏳ T5.40 — Globaux 0x80080000..0x8008CFFF (tables du jeu), lot 9/20

- Objectif : type et nom de `DAT_80080977` (1 réf.), `DAT_80080978` (1 réf.), `DAT_80080979` (1 réf.), `DAT_80080980` (1 réf.), `DAT_80080981` (1 réf.), `DAT_80080982` (1 réf.), `DAT_80080983` (1 réf.), `DAT_8008098b` (1 réf.), `DAT_8008098c` (1 réf.), `DAT_8008099a` (1 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x80080000..0x8008CFFF, batch 9`

### ⏳ T5.41 — Globaux 0x80080000..0x8008CFFF (tables du jeu), lot 10/20

- Objectif : type et nom de `DAT_8008099b` (1 réf.), `DAT_800809a1` (1 réf.), `DAT_800809a2` (1 réf.), `DAT_800809a8` (1 réf.), `DAT_800809ad` (1 réf.), `DAT_800809ae` (1 réf.), `DAT_800809e4` (1 réf.), `DAT_800809e6` (1 réf.), `DAT_800809e8` (1 réf.), `DAT_800809ec` (1 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x80080000..0x8008CFFF, batch 10`

### ⏳ T5.42 — Globaux 0x80080000..0x8008CFFF (tables du jeu), lot 11/20

- Objectif : type et nom de `DAT_800809f4` (1 réf.), `DAT_80080a08` (1 réf.), `DAT_80080a14` (1 réf.), `DAT_80080a20` (1 réf.), `DAT_80080a2c` (1 réf.), `DAT_80080a80` (1 réf.), `DAT_80080a82` (1 réf.), `DAT_80080a84` (1 réf.), `DAT_80080a86` (1 réf.), `DAT_80080ac8` (1 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x80080000..0x8008CFFF, batch 11`

### ⏳ T5.43 — Globaux 0x80080000..0x8008CFFF (tables du jeu), lot 12/20

- Objectif : type et nom de `DAT_80081828` (1 réf.), `DAT_800821dd` (1 réf.), `DAT_8008222c` (1 réf.), `DAT_80082264` (1 réf.), `DAT_800822d6` (1 réf.), `DAT_800822d8` (1 réf.), `DAT_800822da` (1 réf.), `DAT_800826e0` (1 réf.), `DAT_80082700` (1 réf.), `DAT_80082738` (1 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x80080000..0x8008CFFF, batch 12`

### ⏳ T5.44 — Globaux 0x80080000..0x8008CFFF (tables du jeu), lot 13/20

- Objectif : type et nom de `DAT_80082750` (1 réf.), `DAT_80082754` (1 réf.), `DAT_80082758` (1 réf.), `DAT_8008275c` (1 réf.), `DAT_80082760` (1 réf.), `DAT_80082764` (1 réf.), `DAT_80082c34` (1 réf.), `DAT_80082c38` (1 réf.), `DAT_80082c8a` (1 réf.), `DAT_80082c8b` (1 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x80080000..0x8008CFFF, batch 13`

### ⏳ T5.45 — Globaux 0x80080000..0x8008CFFF (tables du jeu), lot 14/20

- Objectif : type et nom de `DAT_80082c8c` (1 réf.), `DAT_80082c8d` (1 réf.), `DAT_80082c8e` (1 réf.), `DAT_80082c8f` (1 réf.), `DAT_80082d74` (1 réf.), `DAT_80082dfc` (1 réf.), `DAT_80082dfe` (1 réf.), `DAT_80082e00` (1 réf.), `DAT_80082e04` (1 réf.), `DAT_80082e06` (1 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x80080000..0x8008CFFF, batch 14`

### ⏳ T5.46 — Globaux 0x80080000..0x8008CFFF (tables du jeu), lot 15/20

- Objectif : type et nom de `DAT_80082e08` (1 réf.), `DAT_80082e24` (1 réf.), `DAT_80082e44` (1 réf.), `DAT_800835cb` (1 réf.), `DAT_800835e5` (1 réf.), `DAT_80083b88` (1 réf.), `DAT_80083cb8` (1 réf.), `DAT_80083cf0` (1 réf.), `DAT_80083cf2` (1 réf.), `DAT_80083d72` (1 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x80080000..0x8008CFFF, batch 15`

### ⏳ T5.47 — Globaux 0x80080000..0x8008CFFF (tables du jeu), lot 16/20

- Objectif : type et nom de `DAT_80083d74` (1 réf.), `DAT_80083d76` (1 réf.), `DAT_80083d7c` (1 réf.), `DAT_80083d7e` (1 réf.), `DAT_80083d80` (1 réf.), `DAT_80083d82` (1 réf.), `DAT_80083e04` (1 réf.), `DAT_80083e0e` (1 réf.), `DAT_80083e1c` (1 réf.), `DAT_80083e1e` (1 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x80080000..0x8008CFFF, batch 16`

### ⏳ T5.48 — Globaux 0x80080000..0x8008CFFF (tables du jeu), lot 17/20

- Objectif : type et nom de `DAT_80083e5a` (1 réf.), `DAT_80083f0e` (1 réf.), `DAT_80084214` (1 réf.), `DAT_80084216` (1 réf.), `DAT_800842b0` (1 réf.), `DAT_800842b2` (1 réf.), `DAT_800842b4` (1 réf.), `DAT_800842b6` (1 réf.), `DAT_800842ba` (1 réf.), `DAT_800843ba` (1 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x80080000..0x8008CFFF, batch 17`

### ⏳ T5.49 — Globaux 0x80080000..0x8008CFFF (tables du jeu), lot 18/20

- Objectif : type et nom de `DAT_80084578` (1 réf.), `DAT_8008457a` (1 réf.), `DAT_800845d0` (1 réf.), `DAT_80084868` (1 réf.), `DAT_80084894` (1 réf.), `DAT_80084896` (1 réf.), `DAT_80084ad8` (1 réf.), `DAT_80084c50` (1 réf.), `DAT_80084c51` (1 réf.), `DAT_80084c52` (1 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x80080000..0x8008CFFF, batch 18`

### ⏳ T5.50 — Globaux 0x80080000..0x8008CFFF (tables du jeu), lot 19/20

- Objectif : type et nom de `DAT_80084c54` (1 réf.), `DAT_80084c55` (1 réf.), `DAT_80084c56` (1 réf.), `DAT_80084c5c` (1 réf.), `DAT_80084c5d` (1 réf.), `DAT_80084c5e` (1 réf.), `DAT_80084ca8` (1 réf.), `DAT_80084cac` (1 réf.), `DAT_80084cb0` (1 réf.), `DAT_80084cb4` (1 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x80080000..0x8008CFFF, batch 19`

### ⏳ T5.51 — Globaux 0x80080000..0x8008CFFF (tables du jeu), lot 20/20

- Objectif : type et nom de `DAT_80084d54` (1 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x80080000..0x8008CFFF, batch 20`

### ⏳ T5.52 — Globaux 0x8008E000..0x8009FFFF, lot 1/5

- Objectif : type et nom de `DAT_8009909b` (5 réf.), `DAT_800990c8` (4 réf.), `DAT_80099058` (3 réf.), `DAT_80099066` (3 réf.), `DAT_80099068` (3 réf.), `DAT_8009906c` (3 réf.), `DAT_80099070` (3 réf.), `DAT_8009907a` (3 réf.), `DAT_8009907c` (3 réf.), `DAT_80099080` (3 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x8008E000..0x8009FFFF, batch 1`

### ⏳ T5.53 — Globaux 0x8008E000..0x8009FFFF, lot 2/5

- Objectif : type et nom de `DAT_80099084` (3 réf.), `DAT_80099088` (3 réf.), `DAT_80099098` (3 réf.), `DAT_800990d4` (3 réf.), `DAT_800990d8` (3 réf.), `DAT_8009905c` (2 réf.), `DAT_80099060` (2 réf.), `DAT_80099062` (2 réf.), `DAT_80099064` (2 réf.), `DAT_80099074` (2 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x8008E000..0x8009FFFF, batch 2`

### ⏳ T5.54 — Globaux 0x8008E000..0x8009FFFF, lot 3/5

- Objectif : type et nom de `DAT_80099076` (2 réf.), `DAT_80099078` (2 réf.), `DAT_8009908c` (2 réf.), `DAT_8009908e` (2 réf.), `DAT_800990c0` (2 réf.), `DAT_800990cc` (2 réf.), `DAT_800990dc` (2 réf.), `DAT_80099090` (1 réf.), `DAT_80099094` (1 réf.), `DAT_80099096` (1 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x8008E000..0x8009FFFF, batch 3`

### ⏳ T5.55 — Globaux 0x8008E000..0x8009FFFF, lot 4/5

- Objectif : type et nom de `DAT_80099099` (1 réf.), `DAT_8009909a` (1 réf.), `DAT_800990c4` (1 réf.), `DAT_800990c6` (1 réf.), `DAT_800990c9` (1 réf.), `DAT_800990ca` (1 réf.), `DAT_800990cb` (1 réf.), `DAT_800990d0` (1 réf.), `DAT_800990d2` (1 réf.), `DAT_800990d5` (1 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x8008E000..0x8009FFFF, batch 4`

### ⏳ T5.56 — Globaux 0x8008E000..0x8009FFFF, lot 5/5

- Objectif : type et nom de `DAT_800990d6` (1 réf.), `DAT_800990d7` (1 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x8008E000..0x8009FFFF, batch 5`

### ⏳ T5.57 — Globaux 0x800A0000..0x800CFFFF, lot 1/24

- Objectif : type et nom de `DAT_800b305a` (98 réf.), `DAT_800b0d6c` (10 réf.), `DAT_800c3c00` (9 réf.), `DAT_800c3c16` (9 réf.), `DAT_800a0d58` (6 réf.), `DAT_800b0ddc` (6 réf.), `DAT_800c3c01` (5 réf.), `DAT_800c3c02` (5 réf.), `DAT_800c3c0c` (5 réf.), `DAT_800c3c0d` (5 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x800A0000..0x800CFFFF, batch 1`

### ⏳ T5.58 — Globaux 0x800A0000..0x800CFFFF, lot 2/24

- Objectif : type et nom de `DAT_800c3c0e` (5 réf.), `DAT_800c3c18` (5 réf.), `DAT_800c3c19` (5 réf.), `DAT_800c3c1a` (5 réf.), `DAT_800c3c24` (5 réf.), `DAT_800c3c25` (5 réf.), `DAT_800c3c26` (5 réf.), `DAT_800b0de0` (4 réf.), `DAT_800b0f28` (4 réf.), `DAT_800b2f74` (4 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x800A0000..0x800CFFFF, batch 2`

### ⏳ T5.59 — Globaux 0x800A0000..0x800CFFFF, lot 3/24

- Objectif : type et nom de `DAT_800b733c` (4 réf.), `DAT_800c3bfc` (4 réf.), `DAT_800c3cb8` (4 réf.), `DAT_800b0eb0` (3 réf.), `DAT_800b2f30` (3 réf.), `DAT_800b2f34` (3 réf.), `DAT_800b2f35` (3 réf.), `DAT_800b2f36` (3 réf.), `DAT_800b2f9c` (3 réf.), `DAT_800b7216` (3 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x800A0000..0x800CFFFF, batch 3`

### ⏳ T5.60 — Globaux 0x800A0000..0x800CFFFF, lot 4/24

- Objectif : type et nom de `DAT_800b7218` (3 réf.), `DAT_800b7219` (3 réf.), `DAT_800b721a` (3 réf.), `DAT_800b7226` (3 réf.), `DAT_800b7234` (3 réf.), `DAT_800b723c` (3 réf.), `DAT_800b7244` (3 réf.), `DAT_800b724c` (3 réf.), `DAT_800b7364` (3 réf.), `DAT_800c3ce0` (3 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x800A0000..0x800CFFFF, batch 4`

### ⏳ T5.61 — Globaux 0x800A0000..0x800CFFFF, lot 5/24

- Objectif : type et nom de `DAT_800b0de4` (2 réf.), `DAT_800b0de6` (2 réf.), `DAT_800b0df8` (2 réf.), `DAT_800b1f28` (2 réf.), `DAT_800b721c` (2 réf.), `DAT_800b7220` (2 réf.), `DAT_800b7224` (2 réf.), `DAT_800b7228` (2 réf.), `DAT_800b722c` (2 réf.), `DAT_800b722e` (2 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x800A0000..0x800CFFFF, batch 5`

### ⏳ T5.62 — Globaux 0x800A0000..0x800CFFFF, lot 6/24

- Objectif : type et nom de `DAT_800b7230` (2 réf.), `DAT_800b7334` (2 réf.), `DAT_800b7484` (2 réf.), `DAT_800b748c` (2 réf.), `DAT_800b7494` (2 réf.), `DAT_800b749c` (2 réf.), `DAT_800b74a4` (2 réf.), `DAT_800b74ac` (2 réf.), `DAT_800b74b4` (2 réf.), `DAT_800b74bc` (2 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x800A0000..0x800CFFFF, batch 6`

### ⏳ T5.63 — Globaux 0x800A0000..0x800CFFFF, lot 7/24

- Objectif : type et nom de `DAT_800b74c4` (2 réf.), `DAT_800a0e58` (1 réf.), `DAT_800a1058` (1 réf.), `DAT_800a3058` (1 réf.), `DAT_800a5358` (1 réf.), `DAT_800a7158` (1 réf.), `DAT_800b0df0` (1 réf.), `DAT_800b0e00` (1 réf.), `DAT_800b0e04` (1 réf.), `DAT_800b0e08` (1 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x800A0000..0x800CFFFF, batch 7`

### ⏳ T5.64 — Globaux 0x800A0000..0x800CFFFF, lot 8/24

- Objectif : type et nom de `DAT_800b0e0c` (1 réf.), `DAT_800b0e0e` (1 réf.), `DAT_800b0e10` (1 réf.), `DAT_800b0e12` (1 réf.), `DAT_800b0e14` (1 réf.), `DAT_800b2f24` (1 réf.), `DAT_800b2f38` (1 réf.), `DAT_800b2f3a` (1 réf.), `DAT_800b2f3c` (1 réf.), `DAT_800b2f3d` (1 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x800A0000..0x800CFFFF, batch 8`

### ⏳ T5.65 — Globaux 0x800A0000..0x800CFFFF, lot 9/24

- Objectif : type et nom de `DAT_800b2f3e` (1 réf.), `DAT_800b2f40` (1 réf.), `DAT_800b2f42` (1 réf.), `DAT_800b2f44` (1 réf.), `DAT_800b2f45` (1 réf.), `DAT_800b2f46` (1 réf.), `DAT_800b2f48` (1 réf.), `DAT_800b2f4a` (1 réf.), `DAT_800b2f4c` (1 réf.), `DAT_800b2f4d` (1 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x800A0000..0x800CFFFF, batch 9`

### ⏳ T5.66 — Globaux 0x800A0000..0x800CFFFF, lot 10/24

- Objectif : type et nom de `DAT_800b2f50` (1 réf.), `DAT_800b2f52` (1 réf.), `DAT_800b2f54` (1 réf.), `DAT_800b2f55` (1 réf.), `DAT_800b2f78` (1 réf.), `DAT_800b2f79` (1 réf.), `DAT_800b2f7a` (1 réf.), `DAT_800b2f7c` (1 réf.), `DAT_800b2f7e` (1 réf.), `DAT_800b2f80` (1 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x800A0000..0x800CFFFF, batch 10`

### ⏳ T5.67 — Globaux 0x800A0000..0x800CFFFF, lot 11/24

- Objectif : type et nom de `DAT_800b2f81` (1 réf.), `DAT_800b2f82` (1 réf.), `DAT_800b2f84` (1 réf.), `DAT_800b2f86` (1 réf.), `DAT_800b2f88` (1 réf.), `DAT_800b2f89` (1 réf.), `DAT_800b2f8a` (1 réf.), `DAT_800b2f8c` (1 réf.), `DAT_800b2f8e` (1 réf.), `DAT_800b2f90` (1 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x800A0000..0x800CFFFF, batch 11`

### ⏳ T5.68 — Globaux 0x800A0000..0x800CFFFF, lot 12/24

- Objectif : type et nom de `DAT_800b2f91` (1 réf.), `DAT_800b2f94` (1 réf.), `DAT_800b2f96` (1 réf.), `DAT_800b2f98` (1 réf.), `DAT_800b2f99` (1 réf.), `DAT_800b30e8` (1 réf.), `DAT_800b30f0` (1 réf.), `DAT_800b30f4` (1 réf.), `DAT_800b7214` (1 réf.), `DAT_800b721e` (1 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x800A0000..0x800CFFFF, batch 12`

### ⏳ T5.69 — Globaux 0x800A0000..0x800CFFFF, lot 13/24

- Objectif : type et nom de `DAT_800b7222` (1 réf.), `DAT_800b722a` (1 réf.), `DAT_800b7232` (1 réf.), `DAT_800b7236` (1 réf.), `DAT_800b7238` (1 réf.), `DAT_800b723e` (1 réf.), `DAT_800b7240` (1 réf.), `DAT_800b7246` (1 réf.), `DAT_800b7248` (1 réf.), `DAT_800b724e` (1 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x800A0000..0x800CFFFF, batch 13`

### ⏳ T5.70 — Globaux 0x800A0000..0x800CFFFF, lot 14/24

- Objectif : type et nom de `DAT_800b7250` (1 réf.), `DAT_800b7264` (1 réf.), `DAT_800b7340` (1 réf.), `DAT_800b7341` (1 réf.), `DAT_800b7342` (1 réf.), `DAT_800b7344` (1 réf.), `DAT_800b7348` (1 réf.), `DAT_800b7349` (1 réf.), `DAT_800b734a` (1 réf.), `DAT_800b734c` (1 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x800A0000..0x800CFFFF, batch 14`

### ⏳ T5.71 — Globaux 0x800A0000..0x800CFFFF, lot 15/24

- Objectif : type et nom de `DAT_800b7350` (1 réf.), `DAT_800b7351` (1 réf.), `DAT_800b7352` (1 réf.), `DAT_800b7354` (1 réf.), `DAT_800b7358` (1 réf.), `DAT_800b7359` (1 réf.), `DAT_800b735c` (1 réf.), `DAT_800b7360` (1 réf.), `DAT_800b7361` (1 réf.), `DAT_800b736c` (1 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x800A0000..0x800CFFFF, batch 15`

### ⏳ T5.72 — Globaux 0x800A0000..0x800CFFFF, lot 16/24

- Objectif : type et nom de `DAT_800b7374` (1 réf.), `DAT_800b737c` (1 réf.), `DAT_800b7384` (1 réf.), `DAT_800b7488` (1 réf.), `DAT_800b7489` (1 réf.), `DAT_800b748a` (1 réf.), `DAT_800b748e` (1 réf.), `DAT_800b7496` (1 réf.), `DAT_800b749e` (1 réf.), `DAT_800b74a6` (1 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x800A0000..0x800CFFFF, batch 16`

### ⏳ T5.73 — Globaux 0x800A0000..0x800CFFFF, lot 17/24

- Objectif : type et nom de `DAT_800b74ae` (1 réf.), `DAT_800b74b0` (1 réf.), `DAT_800b74b6` (1 réf.), `DAT_800b74b8` (1 réf.), `DAT_800b74be` (1 réf.), `DAT_800b74c0` (1 réf.), `DAT_800b74c6` (1 réf.), `DAT_800b74c8` (1 réf.), `DAT_800b74cc` (1 réf.), `DAT_800b74d4` (1 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x800A0000..0x800CFFFF, batch 17`

### ⏳ T5.74 — Globaux 0x800A0000..0x800CFFFF, lot 18/24

- Objectif : type et nom de `DAT_800b74dc` (1 réf.), `DAT_800b74e4` (1 réf.), `DAT_800b74ec` (1 réf.), `DAT_800b74f4` (1 réf.), `DAT_800b74fc` (1 réf.), `DAT_800b7504` (1 réf.), `DAT_800b750c` (1 réf.), `DAT_800c2e88` (1 réf.), `DAT_800c3c04` (1 réf.), `DAT_800c3c06` (1 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x800A0000..0x800CFFFF, batch 18`

### ⏳ T5.75 — Globaux 0x800A0000..0x800CFFFF, lot 19/24

- Objectif : type et nom de `DAT_800c3c08` (1 réf.), `DAT_800c3c09` (1 réf.), `DAT_800c3c0a` (1 réf.), `DAT_800c3c10` (1 réf.), `DAT_800c3c12` (1 réf.), `DAT_800c3c14` (1 réf.), `DAT_800c3c15` (1 réf.), `DAT_800c3c1c` (1 réf.), `DAT_800c3c1e` (1 réf.), `DAT_800c3c20` (1 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x800A0000..0x800CFFFF, batch 19`

### ⏳ T5.76 — Globaux 0x800A0000..0x800CFFFF, lot 20/24

- Objectif : type et nom de `DAT_800c3c21` (1 réf.), `DAT_800c3c28` (1 réf.), `DAT_800c3c2a` (1 réf.), `DAT_800c3c2c` (1 réf.), `DAT_800c3c2d` (1 réf.), `DAT_800c3cbc` (1 réf.), `DAT_800c3cbd` (1 réf.), `DAT_800c3cbe` (1 réf.), `DAT_800c3cc0` (1 réf.), `DAT_800c3cc2` (1 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x800A0000..0x800CFFFF, batch 20`

### ⏳ T5.77 — Globaux 0x800A0000..0x800CFFFF, lot 21/24

- Objectif : type et nom de `DAT_800c3cc4` (1 réf.), `DAT_800c3cc5` (1 réf.), `DAT_800c3cc6` (1 réf.), `DAT_800c3cc8` (1 réf.), `DAT_800c3cca` (1 réf.), `DAT_800c3ccc` (1 réf.), `DAT_800c3ccd` (1 réf.), `DAT_800c3cce` (1 réf.), `DAT_800c3cd0` (1 réf.), `DAT_800c3cd2` (1 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x800A0000..0x800CFFFF, batch 21`

### ⏳ T5.78 — Globaux 0x800A0000..0x800CFFFF, lot 22/24

- Objectif : type et nom de `DAT_800c3cd4` (1 réf.), `DAT_800c3cd5` (1 réf.), `DAT_800c3cd8` (1 réf.), `DAT_800c3cda` (1 réf.), `DAT_800c3cdc` (1 réf.), `DAT_800c3cdd` (1 réf.), `DAT_800c3ce8` (1 réf.), `DAT_800c3cea` (1 réf.), `DAT_800c3cec` (1 réf.), `DAT_800c3ced` (1 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x800A0000..0x800CFFFF, batch 22`

### ⏳ T5.79 — Globaux 0x800A0000..0x800CFFFF, lot 23/24

- Objectif : type et nom de `DAT_800c3cf0` (1 réf.), `DAT_800c3cf2` (1 réf.), `DAT_800c3cf4` (1 réf.), `DAT_800c3cf5` (1 réf.), `DAT_800c3cf8` (1 réf.), `DAT_800c3cfa` (1 réf.), `DAT_800c3cfc` (1 réf.), `DAT_800c3cfd` (1 réf.), `DAT_800c3d00` (1 réf.), `DAT_800c3d02` (1 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x800A0000..0x800CFFFF, batch 23`

### ⏳ T5.80 — Globaux 0x800A0000..0x800CFFFF, lot 24/24

- Objectif : type et nom de `DAT_800c3d04` (1 réf.), `DAT_800c3d05` (1 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x800A0000..0x800CFFFF, batch 24`

### ⏳ T5.81 — Globaux 0x80100000..0x801EFFFF, lot 1/6

- Objectif : type et nom de `DAT_80110000` (26 réf.), `DAT_80110004` (7 réf.), `DAT_801c1000` (7 réf.), `DAT_80110008` (5 réf.), `DAT_8011000c` (5 réf.), `DAT_801b6000` (4 réf.), `DAT_80110014` (3 réf.), `DAT_80110020` (3 réf.), `DAT_80110048` (3 réf.), `DAT_8011004c` (3 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x80100000..0x801EFFFF, batch 1`

### ⏳ T5.82 — Globaux 0x80100000..0x801EFFFF, lot 2/6

- Objectif : type et nom de `DAT_801100b4` (3 réf.), `DAT_801100fc` (3 réf.), `DAT_801be000` (3 réf.), `DAT_80101ba4` (2 réf.), `DAT_80110010` (2 réf.), `DAT_80110018` (2 réf.), `DAT_8011001c` (2 réf.), `DAT_80110038` (2 réf.), `DAT_80110044` (2 réf.), `DAT_80110078` (2 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x80100000..0x801EFFFF, batch 2`

### ⏳ T5.83 — Globaux 0x80100000..0x801EFFFF, lot 3/6

- Objectif : type et nom de `DAT_8011007c` (2 réf.), `DAT_801100e8` (2 réf.), `DAT_801100ec` (2 réf.), `DAT_801100f0` (2 réf.), `DAT_801100f4` (2 réf.), `DAT_801100f8` (2 réf.), `DAT_801c3000` (2 réf.), `DAT_801c4000` (2 réf.), `DAT_801d2004` (2 réf.), `DAT_801d200c` (2 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x80100000..0x801EFFFF, batch 3`

### ⏳ T5.84 — Globaux 0x80100000..0x801EFFFF, lot 4/6

- Objectif : type et nom de `DAT_80110024` (1 réf.), `DAT_80110028` (1 réf.), `DAT_8011002c` (1 réf.), `DAT_80110030` (1 réf.), `DAT_80110034` (1 réf.), `DAT_8011003c` (1 réf.), `DAT_80110040` (1 réf.), `DAT_80110070` (1 réf.), `DAT_80110074` (1 réf.), `DAT_801100a8` (1 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x80100000..0x801EFFFF, batch 4`

### ⏳ T5.85 — Globaux 0x80100000..0x801EFFFF, lot 5/6

- Objectif : type et nom de `DAT_801100ac` (1 réf.), `DAT_801100b0` (1 réf.), `DAT_801100b8` (1 réf.), `DAT_801100bc` (1 réf.), `DAT_801100c0` (1 réf.), `DAT_801100c4` (1 réf.), `DAT_801100e0` (1 réf.), `DAT_801100e4` (1 réf.), `DAT_80110200` (1 réf.), `DAT_801b9000` (1 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x80100000..0x801EFFFF, batch 5`

### ⏳ T5.86 — Globaux 0x80100000..0x801EFFFF, lot 6/6

- Objectif : type et nom de `DAT_801c0000` (1 réf.), `DAT_801c1a22` (1 réf.), `DAT_801c2000` (1 réf.), `DAT_801d2020` (1 réf.), `DAT_801d20a0` (1 réf.), `DAT_801d24a0` (1 réf.), `DAT_801d2920` (1 réf.), `DAT_801d555c` (1 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x80100000..0x801EFFFF, batch 6`

### ⏳ T5.87 — Globaux 0x801F0000..0x801FEFFF, lot 1/10

- Objectif : type et nom de `DAT_801fa884` (17 réf.), `DAT_801f2180` (16 réf.), `DAT_801faaac` (15 réf.), `DAT_801f2182` (12 réf.), `DAT_801f2184` (12 réf.), `DAT_801f2188` (11 réf.), `DAT_801f7180` (10 réf.), `DAT_801f718e` (10 réf.), `DAT_801f218a` (9 réf.), `DAT_801f218c` (9 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x801F0000..0x801FEFFF, batch 1`

### ⏳ T5.88 — Globaux 0x801F0000..0x801FEFFF, lot 2/10

- Objectif : type et nom de `DAT_801f2198` (9 réf.), `DAT_801f718c` (9 réf.), `DAT_801f7198` (9 réf.), `DAT_801fa580` (9 réf.), `DAT_801f2186` (8 réf.), `DAT_801f7184` (8 réf.), `DAT_801f2190` (7 réf.), `DAT_801f71b4` (7 réf.), `DAT_801faa04` (7 réf.), `DAT_801f2192` (6 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x801F0000..0x801FEFFF, batch 2`

### ⏳ T5.89 — Globaux 0x801F0000..0x801FEFFF, lot 3/10

- Objectif : type et nom de `DAT_801f2194` (6 réf.), `DAT_801f7188` (6 réf.), `DAT_801f718a` (6 réf.), `DAT_801fac41` (6 réf.), `DAT_801f219a` (5 réf.), `DAT_801f719c` (5 réf.), `DAT_801fa582` (5 réf.), `DAT_801fab10` (5 réf.), `DAT_801fab30` (5 réf.), `DAT_801fac40` (5 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x801F0000..0x801FEFFF, batch 3`

### ⏳ T5.90 — Globaux 0x801F0000..0x801FEFFF, lot 4/10

- Objectif : type et nom de `DAT_801fac42` (5 réf.), `DAT_801f2100` (4 réf.), `DAT_801f21a0` (4 réf.), `DAT_801f4180` (4 réf.), `DAT_801f71c2` (4 réf.), `DAT_801faa08` (4 réf.), `DAT_801fac43` (4 réf.), `DAT_801f218e` (3 réf.), `DAT_801f219c` (3 réf.), `DAT_801f4184` (3 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x801F0000..0x801FEFFF, batch 4`

### ⏳ T5.91 — Globaux 0x801F0000..0x801FEFFF, lot 5/10

- Objectif : type et nom de `DAT_801f718d` (3 réf.), `DAT_801f7194` (3 réf.), `DAT_801f7199` (3 réf.), `DAT_801f719a` (3 réf.), `DAT_801f71a4` (3 réf.), `DAT_801f71a5` (3 réf.), `DAT_801f71b0` (3 réf.), `DAT_801f71b1` (3 réf.), `DAT_801faa0c` (3 réf.), `DAT_801fabb0` (3 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x801F0000..0x801FEFFF, batch 5`

### ⏳ T5.92 — Globaux 0x801F0000..0x801FEFFF, lot 6/10

- Objectif : type et nom de `DAT_801f2000` (2 réf.), `DAT_801f21a6` (2 réf.), `DAT_801f4178` (2 réf.), `DAT_801f417c` (2 réf.), `DAT_801f5180` (2 réf.), `DAT_801f5182` (2 réf.), `DAT_801f5184` (2 réf.), `DAT_801f5188` (2 réf.), `DAT_801f518a` (2 réf.), `DAT_801f518c` (2 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x801F0000..0x801FEFFF, batch 6`

### ⏳ T5.93 — Globaux 0x801F0000..0x801FEFFF, lot 7/10

- Objectif : type et nom de `DAT_801f5190` (2 réf.), `DAT_801f5192` (2 réf.), `DAT_801f5194` (2 réf.), `DAT_801f5198` (2 réf.), `DAT_801f519a` (2 réf.), `DAT_801f519c` (2 réf.), `DAT_801f7190` (2 réf.), `DAT_801f71a8` (2 réf.), `DAT_801fa982` (2 réf.), `DAT_801faa42` (2 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x801F0000..0x801FEFFF, batch 7`

### ⏳ T5.94 — Globaux 0x801F0000..0x801FEFFF, lot 8/10

- Objectif : type et nom de `DAT_801fab26` (2 réf.), `DAT_801fab34` (2 réf.), `DAT_801fab70` (2 réf.), `DAT_801fabf0` (2 réf.), `DAT_801fac00` (2 réf.), `DAT_801f0000` (1 réf.), `DAT_801f2102` (1 réf.), `DAT_801f4174` (1 réf.), `DAT_801f4188` (1 réf.), `DAT_801fa782` (1 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x801F0000..0x801FEFFF, batch 8`

### ⏳ T5.95 — Globaux 0x801F0000..0x801FEFFF, lot 9/10

- Objectif : type et nom de `DAT_801fa802` (1 réf.), `DAT_801fa87f` (1 réf.), `DAT_801faab0` (1 réf.), `DAT_801fab40` (1 réf.), `DAT_801fab44` (1 réf.), `DAT_801fab80` (1 réf.), `DAT_801fab88` (1 réf.), `DAT_801fabb4` (1 réf.), `DAT_801fabc0` (1 réf.), `DAT_801fabc8` (1 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x801F0000..0x801FEFFF, batch 9`

### ⏳ T5.96 — Globaux 0x801F0000..0x801FEFFF, lot 10/10

- Objectif : type et nom de `DAT_801fac04` (1 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x801F0000..0x801FEFFF, batch 10`

### ⏳ T5.97 — Globaux 0x80070000..0x8007FFFF, lot 1/1

- Objectif : type et nom de `DAT_8007fd50` (6 réf.), `DAT_8007fcc8` (4 réf.), `DAT_8007fde4` (2 réf.), `DAT_8007fe64` (2 réf.), `DAT_8007f7b8` (1 réf.), `DAT_8007fd10` (1 réf.).
- Sources : Ghidra `/VS.EXE`. Fichiers : portage C# qui déclare ces adresses.
- Étapes : gabarit commun de la phase 5.
- Validation : chaque global a un type appliqué ; noms relus dans une décompilation qui les lit ; build et vérificateur si du C# change.
- Commit : `feat(vs): type and name globals at 0x80070000..0x8007FFFF, batch 1`

---

## Phase 6 — Les champs anonymes

Gabarit commun : lire chaque champ chez le créateur de l'enregistrement puis chez les fonctions qui lui donnent un rôle (`struct_fields.py` pour la carte, instructions pour la largeur et le signe) ; nommer si le rôle est prouvé ; mettre à jour l'archive et le miroir.

### ⏳ T6.1 — FighterRecord, liaisons VM, lot 1 : +0x10, +0x14, +0x1C, +0x20

- Objectif : type et nom des champs +0x10, +0x14, +0x1C, +0x20.
- Sources : Ghidra `/VS.EXE` (`FighterRecord`). Fichiers : `docs/types/DbzLegendsTypes.h`, portage C# si une constante nomme ces décalages.
- Étapes : gabarit commun de la phase 6.
- Validation : taille du type inchangée ; décompilations relues ; build et vérificateur si du C# change.
- Commit : `feat(types): name FighterRecord fields, batch 1`

### ⏳ T6.2 — FighterRecord, liaisons VM, lot 2 : +0x24, +0x28, +0x2C, +0x30

- Objectif : type et nom des champs +0x24, +0x28, +0x2C, +0x30.
- Sources : Ghidra `/VS.EXE` (`FighterRecord`). Fichiers : `docs/types/DbzLegendsTypes.h`, portage C# si une constante nomme ces décalages.
- Étapes : gabarit commun de la phase 6.
- Validation : taille du type inchangée ; décompilations relues ; build et vérificateur si du C# change.
- Commit : `feat(types): name FighterRecord fields, batch 2`

### ⏳ T6.3 — FighterRecord, liaisons VM, lot 3 : +0x34, +0x38, +0x3C, +0x40

- Objectif : type et nom des champs +0x34, +0x38, +0x3C, +0x40.
- Sources : Ghidra `/VS.EXE` (`FighterRecord`). Fichiers : `docs/types/DbzLegendsTypes.h`, portage C# si une constante nomme ces décalages.
- Étapes : gabarit commun de la phase 6.
- Validation : taille du type inchangée ; décompilations relues ; build et vérificateur si du C# change.
- Commit : `feat(types): name FighterRecord fields, batch 3`

### ⏳ T6.4 — FighterRecord, liaisons VM, lot 4 : +0x44, +0x48, +0x4C, +0x54

- Objectif : type et nom des champs +0x44, +0x48, +0x4C, +0x54.
- Sources : Ghidra `/VS.EXE` (`FighterRecord`). Fichiers : `docs/types/DbzLegendsTypes.h`, portage C# si une constante nomme ces décalages.
- Étapes : gabarit commun de la phase 6.
- Validation : taille du type inchangée ; décompilations relues ; build et vérificateur si du C# change.
- Commit : `feat(types): name FighterRecord fields, batch 4`

### ⏳ T6.5 — FighterRecord, liaisons VM, lot 5 : +0x58, +0x5C, +0x64, +0x68

- Objectif : type et nom des champs +0x58, +0x5C, +0x64, +0x68.
- Sources : Ghidra `/VS.EXE` (`FighterRecord`). Fichiers : `docs/types/DbzLegendsTypes.h`, portage C# si une constante nomme ces décalages.
- Étapes : gabarit commun de la phase 6.
- Validation : taille du type inchangée ; décompilations relues ; build et vérificateur si du C# change.
- Commit : `feat(types): name FighterRecord fields, batch 5`

### ⏳ T6.6 — FighterRecord, liaisons VM, lot 6 : +0x70, +0x74, +0x78, +0x7C

- Objectif : type et nom des champs +0x70, +0x74, +0x78, +0x7C.
- Sources : Ghidra `/VS.EXE` (`FighterRecord`). Fichiers : `docs/types/DbzLegendsTypes.h`, portage C# si une constante nomme ces décalages.
- Étapes : gabarit commun de la phase 6.
- Validation : taille du type inchangée ; décompilations relues ; build et vérificateur si du C# change.
- Commit : `feat(types): name FighterRecord fields, batch 6`

### ⏳ T6.7 — FighterRecord, champs, lot 1 : +0xA4, +0xA8, +0xAA, +0x124

- Objectif : type et nom des champs +0xA4, +0xA8, +0xAA, +0x124.
- Sources : Ghidra `/VS.EXE` (`FighterRecord`). Fichiers : `docs/types/DbzLegendsTypes.h`, portage C# si une constante nomme ces décalages.
- Étapes : gabarit commun de la phase 6.
- Validation : taille du type inchangée ; décompilations relues ; build et vérificateur si du C# change.
- Commit : `feat(types): name FighterRecord fields, batch 7`

### ⏳ T6.8 — FighterRecord, champs, lot 2 : +0x128, +0x12C, +0x130, +0x154

- Objectif : type et nom des champs +0x128, +0x12C, +0x130, +0x154.
- Sources : Ghidra `/VS.EXE` (`FighterRecord`). Fichiers : `docs/types/DbzLegendsTypes.h`, portage C# si une constante nomme ces décalages.
- Étapes : gabarit commun de la phase 6.
- Validation : taille du type inchangée ; décompilations relues ; build et vérificateur si du C# change.
- Commit : `feat(types): name FighterRecord fields, batch 8`

### ⏳ T6.9 — FighterRecord, champs, lot 3 : +0x15C, +0x15E, +0x162, +0x164

- Objectif : type et nom des champs +0x15C, +0x15E, +0x162, +0x164.
- Sources : Ghidra `/VS.EXE` (`FighterRecord`). Fichiers : `docs/types/DbzLegendsTypes.h`, portage C# si une constante nomme ces décalages.
- Étapes : gabarit commun de la phase 6.
- Validation : taille du type inchangée ; décompilations relues ; build et vérificateur si du C# change.
- Commit : `feat(types): name FighterRecord fields, batch 9`

### ⏳ T6.10 — FighterRecord, champs, lot 4 : +0x166, +0x168, +0x16D, +0x170

- Objectif : type et nom des champs +0x166, +0x168, +0x16D, +0x170.
- Sources : Ghidra `/VS.EXE` (`FighterRecord`). Fichiers : `docs/types/DbzLegendsTypes.h`, portage C# si une constante nomme ces décalages.
- Étapes : gabarit commun de la phase 6.
- Validation : taille du type inchangée ; décompilations relues ; build et vérificateur si du C# change.
- Commit : `feat(types): name FighterRecord fields, batch 10`

### ⏳ T6.11 — FighterRecord, champs, lot 5 : +0x171, +0x174, +0x176, +0x225

- Objectif : type et nom des champs +0x171, +0x174, +0x176, +0x225.
- Sources : Ghidra `/VS.EXE` (`FighterRecord`). Fichiers : `docs/types/DbzLegendsTypes.h`, portage C# si une constante nomme ces décalages.
- Étapes : gabarit commun de la phase 6.
- Validation : taille du type inchangée ; décompilations relues ; build et vérificateur si du C# change.
- Commit : `feat(types): name FighterRecord fields, batch 11`

### ⏳ T6.12 — FighterRecord, champs, lot 6 : +0x226, +0x231, +0x232, +0x233

- Objectif : type et nom des champs +0x226, +0x231, +0x232, +0x233.
- Sources : Ghidra `/VS.EXE` (`FighterRecord`). Fichiers : `docs/types/DbzLegendsTypes.h`, portage C# si une constante nomme ces décalages.
- Étapes : gabarit commun de la phase 6.
- Validation : taille du type inchangée ; décompilations relues ; build et vérificateur si du C# change.
- Commit : `feat(types): name FighterRecord fields, batch 12`

### ⏳ T6.13 — FighterRecord, champs, lot 7 : +0x234, +0x236, +0x238

- Objectif : type et nom des champs +0x234, +0x236, +0x238.
- Sources : Ghidra `/VS.EXE` (`FighterRecord`). Fichiers : `docs/types/DbzLegendsTypes.h`, portage C# si une constante nomme ces décalages.
- Étapes : gabarit commun de la phase 6.
- Validation : taille du type inchangée ; décompilations relues ; build et vérificateur si du C# change.
- Commit : `feat(types): name FighterRecord fields, batch 13`

### ⏳ T6.14 — FighterRecord, zones de padding, lot 1 : +0x9C (8), +0xA9, +0xAB, +0xC0 (8)

- Objectif : type et nom des champs +0x9C (8), +0xA9, +0xAB, +0xC0 (8).
- Sources : Ghidra `/VS.EXE` (`FighterRecord`). Fichiers : `docs/types/DbzLegendsTypes.h`, portage C# si une constante nomme ces décalages.
- Étapes : gabarit commun de la phase 6.
- Validation : taille du type inchangée ; décompilations relues ; build et vérificateur si du C# change.
- Commit : `feat(types): name FighterRecord fields, batch 14`

### ⏳ T6.15 — FighterRecord, zones de padding, lot 2 : +0xD0 (12), +0xE0 (12), +0x112 (2), +0x153

- Objectif : type et nom des champs +0xD0 (12), +0xE0 (12), +0x112 (2), +0x153.
- Sources : Ghidra `/VS.EXE` (`FighterRecord`). Fichiers : `docs/types/DbzLegendsTypes.h`, portage C# si une constante nomme ces décalages.
- Étapes : gabarit commun de la phase 6.
- Validation : taille du type inchangée ; décompilations relues ; build et vérificateur si du C# change.
- Commit : `feat(types): name FighterRecord fields, batch 15`

### ⏳ T6.16 — FighterRecord, zones de padding, lot 3 : +0x16C, +0x16E (2), +0x172, +0x175

- Objectif : type et nom des champs +0x16C, +0x16E (2), +0x172, +0x175.
- Sources : Ghidra `/VS.EXE` (`FighterRecord`). Fichiers : `docs/types/DbzLegendsTypes.h`, portage C# si une constante nomme ces décalages.
- Étapes : gabarit commun de la phase 6.
- Validation : taille du type inchangée ; décompilations relues ; build et vérificateur si du C# change.
- Commit : `feat(types): name FighterRecord fields, batch 16`

### ⏳ T6.17 — FighterRecord, zones de padding, lot 4 : +0x178 (8), +0x22E (3), +0x23A (6)

- Objectif : type et nom des champs +0x178 (8), +0x22E (3), +0x23A (6).
- Sources : Ghidra `/VS.EXE` (`FighterRecord`). Fichiers : `docs/types/DbzLegendsTypes.h`, portage C# si une constante nomme ces décalages.
- Étapes : gabarit commun de la phase 6.
- Validation : taille du type inchangée ; décompilations relues ; build et vérificateur si du C# change.
- Commit : `feat(types): name FighterRecord fields, batch 17`

### ⏳ T6.18 — AttackEventRecord, liaisons VM, lot 1 : +0x80, +0x84, +0x88, +0x8C

- Objectif : type et nom des champs +0x80, +0x84, +0x88, +0x8C.
- Sources : Ghidra `/VS.EXE` (`AttackEventRecord`). Fichiers : `docs/types/DbzLegendsTypes.h`, portage C# si une constante nomme ces décalages.
- Étapes : gabarit commun de la phase 6.
- Validation : taille du type inchangée ; décompilations relues ; build et vérificateur si du C# change.
- Commit : `feat(types): name AttackEventRecord fields, batch 18`

### ⏳ T6.19 — AttackEventRecord, liaisons VM, lot 2 : +0x90, +0x94, +0x9C, +0xA0

- Objectif : type et nom des champs +0x90, +0x94, +0x9C, +0xA0.
- Sources : Ghidra `/VS.EXE` (`AttackEventRecord`). Fichiers : `docs/types/DbzLegendsTypes.h`, portage C# si une constante nomme ces décalages.
- Étapes : gabarit commun de la phase 6.
- Validation : taille du type inchangée ; décompilations relues ; build et vérificateur si du C# change.
- Commit : `feat(types): name AttackEventRecord fields, batch 19`

### ⏳ T6.20 — AttackEventRecord, liaisons VM, lot 3 : +0xA4, +0xA8

- Objectif : type et nom des champs +0xA4, +0xA8.
- Sources : Ghidra `/VS.EXE` (`AttackEventRecord`). Fichiers : `docs/types/DbzLegendsTypes.h`, portage C# si une constante nomme ces décalages.
- Étapes : gabarit commun de la phase 6.
- Validation : taille du type inchangée ; décompilations relues ; build et vérificateur si du C# change.
- Commit : `feat(types): name AttackEventRecord fields, batch 20`

### ⏳ T6.21 — AttackEventRecord, champs : +0x10, +0x50, +0x54, +0x58

- Objectif : type et nom des champs +0x10, +0x50, +0x54, +0x58.
- Sources : Ghidra `/VS.EXE` (`AttackEventRecord`). Fichiers : `docs/types/DbzLegendsTypes.h`, portage C# si une constante nomme ces décalages.
- Étapes : gabarit commun de la phase 6.
- Validation : taille du type inchangée ; décompilations relues ; build et vérificateur si du C# change.
- Commit : `feat(types): name AttackEventRecord fields, batch 21`

### ⏳ T6.22 — AttackEventRecord, champs et padding : +0x5C, +0xBC, +0x14 (20), +0x2C (16)

- Objectif : type et nom des champs +0x5C, +0xBC, +0x14 (20), +0x2C (16).
- Sources : Ghidra `/VS.EXE` (`AttackEventRecord`). Fichiers : `docs/types/DbzLegendsTypes.h`, portage C# si une constante nomme ces décalages.
- Étapes : gabarit commun de la phase 6.
- Validation : taille du type inchangée ; décompilations relues ; build et vérificateur si du C# change.
- Commit : `feat(types): name AttackEventRecord fields, batch 22`

### ⏳ T6.23 — AttackEventRecord, padding : +0x7F, +0x98 (4), +0xAC (16), +0xBD (3)

- Objectif : type et nom des champs +0x7F, +0x98 (4), +0xAC (16), +0xBD (3).
- Sources : Ghidra `/VS.EXE` (`AttackEventRecord`). Fichiers : `docs/types/DbzLegendsTypes.h`, portage C# si une constante nomme ces décalages.
- Étapes : gabarit commun de la phase 6.
- Validation : taille du type inchangée ; décompilations relues ; build et vérificateur si du C# change.
- Commit : `feat(types): name AttackEventRecord fields, batch 23`

### ⏳ T6.24 — SlotRecord, champs : +0x6, +0xC, +0xE, +0x12

- Objectif : type et nom des champs +0x6, +0xC, +0xE, +0x12.
- Sources : Ghidra `/VS.EXE` (`SlotRecord`). Fichiers : `docs/types/DbzLegendsTypes.h`, portage C# si une constante nomme ces décalages.
- Étapes : gabarit commun de la phase 6.
- Validation : taille du type inchangée ; décompilations relues ; build et vérificateur si du C# change.
- Commit : `feat(types): name SlotRecord fields, batch 24`

### ⏳ T6.25 — AnimStreamHeader et TaskNode, champs : AnimStreamHeader +0x6, TaskNode +0x2

- Objectif : type et nom des champs AnimStreamHeader +0x6, TaskNode +0x2.
- Sources : Ghidra `/VS.EXE` (`AnimStreamHeader`). Fichiers : `docs/types/DbzLegendsTypes.h`, portage C# si une constante nomme ces décalages.
- Étapes : gabarit commun de la phase 6.
- Validation : taille du type inchangée ; décompilations relues ; build et vérificateur si du C# change.
- Commit : `feat(types): name AnimStreamHeader fields, batch 25`

### ⏳ T6.26 — BattleContext, en-tête : +0x0 (16), +0x18 (8)

- Objectif : type et nom des champs +0x0 (16), +0x18 (8).
- Sources : Ghidra `/VS.EXE` (`BattleContext`). Fichiers : `docs/types/DbzLegendsTypes.h`, portage C# si une constante nomme ces décalages.
- Étapes : gabarit commun de la phase 6.
- Validation : taille du type inchangée ; décompilations relues ; build et vérificateur si du C# change.
- Commit : `feat(types): name BattleContext fields, batch 26`

### ⏳ T6.27 — BattleContext, affichage des créneaux : +0x20, 12 éléments de 0x1C0 octets

- Objectif : type et nom des champs +0x20, 12 éléments de 0x1C0 octets.
- Sources : Ghidra `/VS.EXE` (`BattleContext`). Fichiers : `docs/types/DbzLegendsTypes.h`, portage C# si une constante nomme ces décalages.
- Étapes : gabarit commun de la phase 6.
- Validation : taille du type inchangée ; décompilations relues ; build et vérificateur si du C# change.
- Commit : `feat(types): name BattleContext fields, batch 27`

### ⏳ T6.28 — BattleContext, zone 1 : +0x16D0..+0x1ACF

- Objectif : type et nom des champs +0x16D0..+0x1ACF.
- Sources : Ghidra `/VS.EXE` (`BattleContext`). Fichiers : `docs/types/DbzLegendsTypes.h`, portage C# si une constante nomme ces décalages.
- Étapes : gabarit commun de la phase 6.
- Validation : taille du type inchangée ; décompilations relues ; build et vérificateur si du C# change.
- Commit : `feat(types): name BattleContext fields, batch 28`

### ⏳ T6.29 — BattleContext, zone 2 : +0x1AD0..+0x1ECF

- Objectif : type et nom des champs +0x1AD0..+0x1ECF.
- Sources : Ghidra `/VS.EXE` (`BattleContext`). Fichiers : `docs/types/DbzLegendsTypes.h`, portage C# si une constante nomme ces décalages.
- Étapes : gabarit commun de la phase 6.
- Validation : taille du type inchangée ; décompilations relues ; build et vérificateur si du C# change.
- Commit : `feat(types): name BattleContext fields, batch 29`

### ⏳ T6.30 — BattleContext, zone 3 : +0x1ED0..+0x22CF

- Objectif : type et nom des champs +0x1ED0..+0x22CF.
- Sources : Ghidra `/VS.EXE` (`BattleContext`). Fichiers : `docs/types/DbzLegendsTypes.h`, portage C# si une constante nomme ces décalages.
- Étapes : gabarit commun de la phase 6.
- Validation : taille du type inchangée ; décompilations relues ; build et vérificateur si du C# change.
- Commit : `feat(types): name BattleContext fields, batch 30`

### ⏳ T6.31 — BattleContext, zone 4 : +0x22D0..+0x26CF

- Objectif : type et nom des champs +0x22D0..+0x26CF.
- Sources : Ghidra `/VS.EXE` (`BattleContext`). Fichiers : `docs/types/DbzLegendsTypes.h`, portage C# si une constante nomme ces décalages.
- Étapes : gabarit commun de la phase 6.
- Validation : taille du type inchangée ; décompilations relues ; build et vérificateur si du C# change.
- Commit : `feat(types): name BattleContext fields, batch 31`

### ⏳ T6.32 — BattleContext, zone 5 : +0x26D0..+0x2ACF

- Objectif : type et nom des champs +0x26D0..+0x2ACF.
- Sources : Ghidra `/VS.EXE` (`BattleContext`). Fichiers : `docs/types/DbzLegendsTypes.h`, portage C# si une constante nomme ces décalages.
- Étapes : gabarit commun de la phase 6.
- Validation : taille du type inchangée ; décompilations relues ; build et vérificateur si du C# change.
- Commit : `feat(types): name BattleContext fields, batch 32`

### ⏳ T6.33 — BattleContext, zone 6 : +0x2AD0..+0x2D5F

- Objectif : type et nom des champs +0x2AD0..+0x2D5F.
- Sources : Ghidra `/VS.EXE` (`BattleContext`). Fichiers : `docs/types/DbzLegendsTypes.h`, portage C# si une constante nomme ces décalages.
- Étapes : gabarit commun de la phase 6.
- Validation : taille du type inchangée ; décompilations relues ; build et vérificateur si du C# change.
- Commit : `feat(types): name BattleContext fields, batch 33`

### ⏳ T6.34 — BattleContext, queue : +0x2D64..+0x3033

- Objectif : type et nom des champs +0x2D64..+0x3033.
- Sources : Ghidra `/VS.EXE` (`BattleContext`). Fichiers : `docs/types/DbzLegendsTypes.h`, portage C# si une constante nomme ces décalages.
- Étapes : gabarit commun de la phase 6.
- Validation : taille du type inchangée ; décompilations relues ; build et vérificateur si du C# change.
- Commit : `feat(types): name BattleContext fields, batch 34`

---

## Phase 7 — Clôture

### ⏳ T7.1 — Inventaire final et bilan

- Objectif : mesurer ce qui reste et le justifier.
- Sources : Ghidra `/VS.EXE`. Fichiers : `docs/tasks/VS_EXE_STRUCTURES.md`, `ai-agent/README.md`, ce plan.
- Étapes :
  1. Refaire l'inventaire (fonctions, prototypes, blocs hors fonction, globaux, champs).
  2. Écrire le bilan et la raison de chaque résidu dans `VS_EXE_STRUCTURES.md`.
  3. Mettre l'index à jour et archiver ce plan dans `ai-agent/tasks/archive/`.
- Validation : validation globale ci-dessus.
- Commit : `docs(vs): close the VS.EXE Ghidra analysis with the final inventory`

---

## Points ouverts

À trancher pendant l'exécution, ou à remonter en ⚠️ Blocked si la réponse manque.

| Réf | Sujet | Tâche concernée |
|---|---|---|
| O1 | Déplacer dans l'archive `DbzLegendsTypes` les types créés dans la catégorie `/` du programme (`AnimStreamHeader`, `BattleContext`, `FighterAuraRecord`, `SlotRecord`, `TaskNode`, puis ceux des phases 3 et 6) : l'outil ne sait pas créer un type dans l'archive, c'est un geste de l'auteur. | T1.2, phase 3, phase 6 |
| O2 | La connexion MCP de ReVa échoue au démarrage de la session ; le client JSON-RPC la remplace (P4). | Toutes |
| O3 | Reportée par l'auteur (D7) : le C# écrira un switch, Ghidra sera corrigé plus tard. Correction à faire alors, pour les deux écrans de sauvegarde dont chaque cas est devenu une fonction séparée. `RunSaveScreenTask` (0x8002B1B8) : table de sauts à 0x80020514, index `lh 0($s5)` borné par `sltiu 10`, `jr $v0` @ 0x8002B374 ; cibles `FUN_8002b37c`, `FUN_8002b41c`, `FUN_8002b464`, `FUN_8002b5e0`, `FUN_8002b614`, `FUN_8002b624`, `FUN_8002b6e8`, `FUN_8002b6f8`, `FUN_8002ba20` et `FUN_8002baf0`, qui emporte la queue de dessin jusqu'à 0x8002C423. `RunSpSaveScreenTask` (0x8002ECC0) : table à 0x80020574, index `lh 0($s1)` borné par `sltiu 10`, `jr $v0` @ 0x8002EE90 ; cibles `FUN_8002ee98`, `FUN_8002ef38`, `FUN_8002ef98`, `FUN_8002f110`, `FUN_8002f144`, `FUN_8002f154`, `FUN_8002f218`, `FUN_8002f228`, `FUN_8002f61c` et `FUN_8002f6ec`, qui emporte la queue de dessin jusqu'à 0x800304EF. Gestes : supprimer ces vingt fonctions, poser les deux tables de sauts sur leur `jr`, puis rendre leur corps aux deux tâches. Par ReVa, cela demande `run-script`, donc Ghidra lancé via PyGhidra, qui exige Python 3.13 sur cette machine. Un commentaire est posé sur le `jr` de `RunSaveScreenTask`. | T2.15, T2.16 |
| O4 | Levée : l'auteur a créé les vingt fonctions d'O3, en lisant les tables comme des tableaux de pointeurs de fonctions. L'hypothèse de l'analyse automatique était fausse, et la création de fonctions reprend. L'origine de `FUN_80031b5c` n'est pas confirmée. | T2.17 |

## Hors périmètre

- Les autres programmes du projet Ghidra (TITLE, SELECT, GAME, SP, ENDING, DEMO, MOVIE, SLPS_003.55) : D1.
- Toute modification du comportement du portage : seuls noms, paramètres, types reflétés et commentaires changent.
- Les commits de la base Ghidra (`ghidra/`), faits par l'auteur.
