# Plan agent IA — Adoption d'OpenSpec 2 dans dbz-legends-decomp

Plan d'amorçage d'OpenSpec dans ce dépôt, issu de l'analyse des écrans de menu (session du 2026-12-22 : inventaire des animations de TITLE.EXE et SELECT.EXE, et liste des manques de CasaEngine.Editor).
Les décisions D1 → D8 ci-dessous ont été arbitrées avec l'auteur le 2026-12-22 : **ce plan les applique, il ne les rediscute pas**.

Ce fichier doit être mis à jour pendant le travail : l'icône au début de chaque tâche indique son statut courant.

> **Quand écrire un plan** : dès que le travail demande plus d'un commit. En dessous, exécution directe avec le rapport de fin de tâche.
> **Avant d'écrire le plan** : poser toutes les questions en une seule fois ; ne rien inventer, ne rien supposer.
> **Après approbation** : exécution autonome, tâche par tâche ; arrêt uniquement sur ⚠️ Blocked.

## Objectif

Rendre ce dépôt prêt à planifier avec OpenSpec 2 :

- le convertisseur qui crée un projet CasaEngine à partir des ressources de DBZ Legends ;
- les menus de DBZ Legends refaits dans CasaEngine.Editor.

Le chantier livre :

- `openspec/` initialisé, avec les skills liés pour Claude Code, Codex et Copilot ;
- `openspec/config.yaml` qui reprend les règles du dépôt ;
- les règles des agents mises à jour ;
- un premier changement proposé, celui du convertisseur.

Il ne livre aucun code : le convertisseur s'arrête à sa proposition.

## État vérifié du dépôt (2026-12-22)

- **OpenSpec.**
  - Version 2.4.2, la dernière, sans version 3. Elle demande Node ≥ 22.20.0 ; la machine a Node v26.8.2.
  - Les prérequis de la machine (liens symboliques, CLI) sont faits une seule fois, dans le plan jumeau de CasaEngineMonogame (`docs/tasks/openspec-adoption-tasks.md`, T0.1 et T0.2).
- **Dépôt.**
  - Il est public : `https://api.github.com/repos/xcasadio/dbz-legends-decomp` répond 200 sans authentification.
  - Il n'a ni `openspec/`, ni `AGENTS.md`, ni `docs/plan-template.md`, ni `docs/tasks/README.md`. Le modèle `docs/plan-template.md` est copié depuis le skill `plan` dans le commit de ce plan.
- **Règles existantes.**
  - `CLAUDE.md` importe `.github/copilot-instructions.md`, qui porte le frein de délégation pilotfish et la liste des outils shell.
  - Les agents de dépôt sont `ghidra-safe` et `runtime-port-agent`, dans `.claude/agents/` et `.github/agents/`.
  - `.codex/config.toml` ne déclare que les serveurs MCP ReVa et pcsx-redux.
- **Ressources.**
  - Les fichiers extraits du disque sont dans `D:\development\repo\dbz-legends-decomp\data` : AT1, AT2, CHR_DATA, CH_BIN1-3, MOVIE, SOUND, STG, SUB, tracks et les `*.EXE`.
  - `data/` est ignoré par git (`.gitignore:53`). Il est absent de ce worktree (`tern`), qui n'est pas le checkout principal.
- **Code existant.** `custom-tools/DbzLegendsAnalyser/` contient `DbzLegendsAnalyser`, `DbzLegendsRemaster`, `PsxTools` et `TestStgLoader`. Les sous-modules `custom-tools/MGUI` et `custom-tools/PsxSdkMonogame` ne sont pas initialisés dans ce worktree (`git submodule status` affiche un `-`).
- **Arbre de travail.**
  - Le plan s'exécute sur la branche `xcasadio/openspec-adoption`, créée depuis `main`.
  - `.serena/` n'est pas suivi : ne jamais l'indexer.

## Décisions verrouillées

| Réf | Décision |
|---|---|
| D1 | OpenSpec version 2 (2.4.2), puisqu'aucune version 3 n'existe. |
| D2 | Deux `openspec/` indépendants, sans store. Celui-ci couvre le convertisseur et les menus de DBZ Legends ; celui de CasaEngineMonogame couvre le moteur et l'éditeur. |
| D3 | Un changement de ce dépôt cite dans son `proposal.md` l'identifiant du changement CasaEngine dont il dépend. La tâche concernée reste ⚠️ tant que ce changement n'est pas archivé. |
| D4 | Le convertisseur est un nouvel outil C# dans `custom-tools/`. Il réutilise le code de `DbzLegendsAnalyser` qui lit déjà les formats, et dépend des bibliothèques de CasaEngine pour écrire les assets. Au début, il lit les ressources déjà extraites (`D:\development\repo\dbz-legends-decomp\data`) ; la lecture directe de l'ISO viendra plus tard. |
| D5 | Pour les nouveaux chantiers, un changement OpenSpec remplace le plan `docs/tasks/`. Les plans existants de `docs/tasks/` restent où ils sont. |
| D6 | Les artefacts OpenSpec sont écrits en français. |
| D7 | Skills liés, pas copiés (prérequis : T0.1 du plan CasaEngine). |
| D8 | Outils : Claude Code, Codex et GitHub Copilot. |
| D9 | D7 est amendé : OpenSpec 2.4.2 écrit toujours des copies pour `.claude/skills/` sous Windows (`shared-skill-install.js`, condition `process.platform === 'win32'`). L'auteur accepte ces copies (2026-12-22) ; elles sont régénérées par `openspec update` et ne se modifient pas à la main. Codex et Copilot lisent `.agents/skills/` directement. |
| D10 | Télémétrie d'OpenSpec coupée sur la machine (2026-12-22). |
| D11 | P1 et P2 appliqués par défaut : l'auteur ne s'y est pas opposé (2026-12-22). |

## Règles d'exécution pour l'agent

- **Règle « moteur moderne ».** Toute décision suit cette règle : le jeu et les features s'implémentent comme dans un moteur de jeu moderne (Unity, Unreal, Godot). On ne recrée pas le fonctionnement de la PSX ; on n'ajoute au moteur aucune exception de feature qui ne soit pas « moderne » ; on ne contourne pas les features du moteur dans la DLL gameplay (décision de l'auteur du 2026-12-22).

- **Branche dédiée `xcasadio/openspec-adoption`**, créée depuis `main`. Ne jamais committer sur `main`.
- **Une seule tâche à la fois.** Avant de commencer une tâche, remplacer son icône `⏳` par `🚧`. À la fin, lancer la validation indiquée, remplacer l'icône par `✅`, `🧪` ou `⚠️`, ajouter une courte note de validation sous la tâche, puis **créer un commit dédié** qui inclut la mise à jour de ce fichier.
- **Un commit par tâche**, atomique, message en anglais au format `type(area): summary`.
- **Ne jamais pousser.** Le merge sur `main` reste une décision humaine.
- **Ne rien inventer** : toute option du CLI, toute clé de `config.yaml`, tout comportement cité vient de la doc officielle d'OpenSpec (URL) ou du dépôt (fichier:ligne). Sinon : ⚠️ Blocked, question dans « Points ouverts », **arrêt**.
- **Validation OpenSpec** : `openspec validate` après toute modification de `openspec/`. Aucune tâche ne touche de code C#.
- **Ne jamais laisser une tâche en 🚧** à la fin d'une session.
- **Ne jamais indexer** `.serena/` ni une modification hors tâche : `git add` fichier par fichier, jamais `git add -A` ni `git add .`.
- **Langue** : ce plan et les artefacts OpenSpec en français (D6) ; code et messages de commit en anglais.

## Légende des statuts

- ⏳ Todo : pas encore commencé.
- 🚧 In progress : en cours de modification locale.
- 🧪 Needs testing : code écrit, validation incomplète ou en attente.
- ✅ Done : code validé, build/tests OK, commit effectué.
- ⚠️ Blocked : bloqué par une erreur non résolue ou une décision manquante.

## Validation globale

- `openspec validate` passe sans erreur.
- `git ls-files -s .agents .claude/skills` montre les skills OpenSpec liés (mode `120000`).
- Dans une nouvelle session Claude Code ouverte dans ce dépôt, `/openspec-explore` est proposé. Les skills apparaissent aussi dans Codex et dans Copilot.
- `openspec status --change add-casaengine-project-converter` montre une proposition complète.

---

## Phase 0 — Prérequis

### ✅ T0.1 — Vérifier les prérequis machine

- Objectif : s'assurer que T0.1 et T0.2 du plan CasaEngine sont ✅.
- Fichiers : ce plan uniquement.
- Étapes :
  1. `git config --get core.symlinks` renvoie `true`.
  2. `openspec --version` affiche `2.4.2`.
- Validation : les deux commandes donnent le résultat attendu ; sinon ⚠️ et arrêt.
- Commit : `docs(openspec): record the machine prerequisites as checked`
- Note (2026-12-22) : `git config --get core.symlinks` = `true` (local passé à `true`) ; `openspec --version` = `2.4.2` ; création d'un lien sans élévation réussie.

---

## Phase 1 — Initialisation et règles

### ✅ T1.1 — Lancer `openspec init`

- Objectif : créer `openspec/`, `.agents/skills/` et les liens par outil.
- Fichiers : `openspec/` et `.agents/skills/` (créés), plus les liens par outil. La liste exacte est relevée après exécution.
- Étapes :
  1. Lancer la même commande que T1.1 du plan CasaEngine, avec la même valeur de `--language` (O1 de ce plan-là) : `openspec init --tools claude,codex,github-copilot --scope project --language <valeur> --no-copilot-cloud --no-animation`.
  2. `git status --short` : relever chaque fichier créé. Vérifier que `.claude/agents/`, `.github/agents/`, `.github/copilot-instructions.md` et `.codex/config.toml` ne sont pas modifiés.
  3. Si `init` crée un `AGENTS.md`, le relever et appliquer P1.
- Validation : `openspec validate` passe ; les liens sont en mode `120000`.
- Commit : `chore(openspec): initialize OpenSpec 2.4.2 for Claude Code, Codex and Copilot`
- Note (2026-12-22) :
  - Commande : `openspec init --tools claude,codex,github-copilot --scope project --language "French (fr-FR)" --no-copilot-cloud --no-animation .`
  - Fichiers créés : `openspec/config.yaml`, `openspec/specs/`, `openspec/changes/archive/`, 7 skills dans `.agents/skills/`, et 7 copies dans `.claude/skills/openspec*` (D9).
  - Aucun `AGENTS.md` n'a été créé (P1). `.claude/agents/`, `.github/` et `.codex/config.toml` ne sont pas modifiés.
  - Validation : `openspec validate --all` ne trouve rien à valider pour l'instant. `.serena/` n'est pas indexé.

### ✅ T1.2 — Écrire `openspec/config.yaml`

- Objectif : faire porter aux artefacts les règles de ce dépôt.
- Fichiers : `openspec/config.yaml`.
- Étapes :
  1. Reprendre le format validé en T1.2 du plan CasaEngine.
  2. **Contexte** :
     - décompilation de DRAGON BALL Z LEGENDS (SLPS_003.55) ;
     - port C# dans `custom-tools/DbzLegendsAnalyser/DbzLegendsRemaster` ;
     - ressources extraites dans `data/`, ignoré par git ;
     - convertisseur vers un projet CasaEngine ;
     - frein de délégation de `.github/copilot-instructions.md` : les conclusions de rétro-ingénierie restent dans la session principale.
  3. **Règles pour `proposal`** :
     - questions groupées ;
     - ne rien inventer ;
     - dépendances CasaEngine citées par identifiant de changement (D3).
  4. **Règles pour `tasks`** : icônes de statut ; un commit par tâche qui inclut `tasks.md` ; la commande de build du projet touché (relevée dans le dépôt, P2) ; arrêt sur ⚠️.
  5. **Actions de cycle de vie** : build et revue à la fin de l'apply, vérification de la doc avant l'archive.
- Validation : `openspec validate` ; `openspec lifecycle` ; `openspec instructions apply`.
- Commit : `chore(openspec): configure project context, artifact rules and lifecycle actions`
- Note (2026-12-22) :
  - Même format que CasaEngine. Tous les éléments de `rules` et d'`operations` sont entre guillemets : un « : » non protégé fait ignorer les règles de l'artefact.
  - Le contexte décrit le dépôt, `data/` et la règle de dépendance vers CasaEngine (D3).
  - La règle de build ne fige aucune commande non vérifiée (P2) : chaque tâche écrit celle de son projet, après l'avoir vérifiée.
  - Actions de cycle de vie : `build-and-test` (auto) ; `no-game-assets-check` (auto), qui liste les ressources du jeu commitées et les signale si aucune décision de l'auteur n'existe (O3 reste ouvert) ; `independent-review` (suggest).
  - Validation : `openspec validate --all` passe ; `openspec lifecycle actions` liste les actions ; `openspec update --dry-run --json` ne montre aucun avertissement.

### ✅ T1.3 — Mettre à jour les règles des agents

- Objectif : que les agents de ce dépôt planifient les nouveaux chantiers en changement OpenSpec (D5).
- Fichiers : `.github/copilot-instructions.md` (nouvelle section « OpenSpec ») ; `docs/tasks/README.md` (index créé dans le commit du plan, une phrase de renvoi vers `openspec/changes/`).
- Étapes :
  1. Ajouter la section : où vivent les changements, la langue, la règle de dépendance vers CasaEngine (D3), le renvoi vers `/openspec-propose`.
  2. Ne pas toucher au frein pilotfish ni aux règles de rôle existantes.
- Validation : `rg -n "OpenSpec" .github/copilot-instructions.md` ; `CLAUDE.md` l'importe toujours.
- Commit : `docs(agents): make OpenSpec changes the plan format for new work`
- Note (2026-12-22) : section « OpenSpec » ajoutée avant « Shell tools available » dans `.github/copilot-instructions.md`. Le frein pilotfish et les rôles ne sont pas modifiés. Renvoi ajouté dans `docs/tasks/README.md`. `CLAUDE.md` importe toujours `@.github/copilot-instructions.md`.

---

## Phase 2 — Premier changement

### 🧪 T2.1 — Proposer `add-casaengine-project-converter` (sans l'implémenter)

- Objectif : valider le circuit complet sur le premier vrai besoin du dépôt, le convertisseur (D4).
- Fichiers : `openspec/changes/add-casaengine-project-converter/` (`proposal.md`, `design.md`, `tasks.md`, specs).
- Étapes :
  1. `/openspec-propose add-casaengine-project-converter`, avec les questions groupées posées à l'auteur avant d'écrire. Parmi elles :
     - comment le convertisseur référence les bibliothèques de CasaEngine (O2) ;
     - où il écrit le projet généré, et si ce projet est suivi par git (O3) ;
     - quel premier écran il produit (l'écran titre, comme pilote).
  2. `openspec validate add-casaengine-project-converter`.
  3. Soumettre la proposition à l'auteur. **Aucune implémentation dans ce plan.**
- Validation : `openspec validate` passe ; `openspec status --change add-casaengine-project-converter` montre les artefacts complets.
- Commit : `docs(openspec): propose the CasaEngine project converter`
- Note (2026-12-22) :
  - Réponses de l'auteur : CasaEngine en sous-module ; projet généré ignoré par git ; écran titre seul ; valeurs d'animation lues dans `TITLE.EXE` à leurs adresses Ghidra, avec vérification de l'instruction ; tout par le temps, jamais par frames (cadence PSX mesurée).
  - Constat : le pilote n'utilise que des actions CasaEngine existantes, donc aucune dépendance envers `add-sprite-scale-rotation-tween`.
  - Artefacts : `proposal.md`, `design.md` (9 décisions), `tasks.md` (9 tâches en 5 groupes) et la spec `casaengine-project-converter` (8 exigences).
  - Validation : `openspec validate add-casaengine-project-converter` passe.
  - Révision (2026-12-22) : l'auteur décide de n'utiliser qu'un seul sous-module MGUI, celui de CasaEngine. Le changement ajoute la tâche 1.2 (retrait de `custom-tools/MGUI`, DbzLegendsAnalyser repointé vers `custom-tools/CasaEngineMonogame/MGUI`) et la décision 2 du design. Vérifié : le MGUI de CasaEngine (`fc6d712`) descend de `004a7a7`, et les six projets référencés y existent.
  - 🧪 : en attente de la revue de l'auteur.

---

## Points à valider (arbitrages proposés par l'agent)

| Réf | Proposition | Alternative |
|---|---|---|
| P1 | Pas d'`AGENTS.md` créé à la main pour Codex : les skills d'OpenSpec passent par `.agents/skills/`. Si `init` en crée un, il est gardé tel quel et signalé. | (b) Créer un `AGENTS.md` qui importe les règles de `.github/copilot-instructions.md`. |
| P2 | La commande de build citée dans les règles de `tasks` est relevée par projet (par exemple `dotnet build custom-tools/DbzLegendsAnalyser/DbzLegendsAnalyser.slnx`), après vérification qu'elle passe. | (b) Laisser chaque changement écrire la sienne. |

## Points ouverts

| Réf | Sujet | Tâche concernée |
|---|---|---|
| O1 | Valeur de `--language` et format de `config.yaml` : repris des points O1 et O2 du plan CasaEngine. | T1.1, T1.2 |
| O2 | Comment le convertisseur dépend de CasaEngine : sous-module, référence de projet vers `D:\development\repo\CasaEngineMonogame`, ou paquet. Question pour la proposition du convertisseur. | T2.1 |
| O3 | Où va le projet CasaEngine généré, et s'il est suivi par git (le dépôt est public, et le projet contiendrait les images du jeu). Question pour la proposition du convertisseur. | T2.1 |

## Hors périmètre

- Le code du convertisseur et les écrans de menu : ils passeront par des changements OpenSpec approuvés.
- Les évolutions de CasaEngine : elles vivent dans l'`openspec/` de CasaEngineMonogame.
- Les stores et les presets OpenSpec.
- La migration des plans existants de `docs/tasks/`.
- Le push et le merge sur `main`.
