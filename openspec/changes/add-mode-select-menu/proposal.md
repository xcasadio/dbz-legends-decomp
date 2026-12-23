# Proposal

## Règle moteur moderne

Toute décision suit cette règle : le jeu et les features s'implémentent comme dans un moteur de jeu moderne (Unity, Unreal, Godot). On ne recrée pas le fonctionnement de la PSX ; on n'ajoute au moteur aucune exception de feature qui ne soit pas « moderne » ; on ne contourne pas les features du moteur dans la DLL gameplay (décision de l'auteur du 2026-12-22).

Consigne de l'auteur pour ce plan : « il faut implémenter le jeu et les features comme si on le faisait dans un moteur de jeu moderne (Unity, Unreal, Godot). On ne recrée pas le fonctionnement de la PSX, on ne rajoute pas au moteur d'exception de feature qui ne soit pas "moderne", et on ne contourne pas les features du moteur dans la DLL gameplay. » Les durées sont en secondes, jamais en nombre d'images.

## Décisions de l'auteur déjà prises

- La musique du menu se joue dans ce menu, sans ajout au moteur (Q13 de `add-options-menu-and-saves`, option A).
- L'entrée provisoire du titre vers Options disparaît avec ce changement (Q9 du même changement).
- Les écrans suivants (choix des combattants, mode histoire) sont inventoriés dans l'étude, mais pas couverts ici.

## Décisions de l'auteur sur ce plan (2026-12-23)

Plan approuvé, option A pour les six questions.

| N° | Sujet | Décision |
|---|---|---|
| Q1 | Zキャンペーン et VSバトル, sans écran pour l'instant | Visibles, elles se choisissent, et Rond n'y fait rien. |
| Q2 | Titre sans appui sur Start | Il s'éteint, puis recommence. La démonstration du jeu aura son changement. |
| Q3 | Croix dans le menu | Rien, comme dans le jeu. |
| Q4 | SPバトル | Cachée jusqu'à la progression : trois lignes, comme sur une partie neuve. |
| Q5 | Passage entre le menu et Options | L'un après l'autre : 0,535 s de sortie, puis 0,535 s d'entrée. Les boules s'effacent en fondu. |
| Q6 | Logo et bande verticale dans Options (étude, §4.4) | Ajoutés par la session de `add-options-menu-and-saves`, pas ici. |

## Why

Le projet généré passe aujourd'hui du titre à Options par un lien provisoire. Le menu de mode est l'écran qui les relie dans le jeu, et celui d'où partiront les écrans de combat.

## What Changes

**Périmètre**
- Le convertisseur génère le menu de mode : titre モードセレクト, lignes Zキャンペーン, VSバトル et オプション, portraits, logo, bande verticale et boules de cristal, avec les images du jeu.
- Il génère son entrée animée, sa sortie vers Options et son retour depuis Options.
- La musique du menu se joue en boucle dans le menu et dans Options.
- Start sur le titre ouvre le menu de mode. Croix dans Options ramène au menu. Le lien provisoire est retiré.

**Hors périmètre**
- Les écrans derrière Zキャンペーン, VSバトル et SPバトル, et le lancement d'un combat.
- La progression : déblocage de SPバトル, portraits de campagne des paliers 1 à 8.
- La démonstration du titre et le film d'ouverture.
- Toute modification de CasaEngine.

**Faits et hypothèses**
- Les faits sont dans [`docs/MODE_SELECT_STUDY.md`](../../../docs/MODE_SELECT_STUDY.md), avec preuve et niveau.
- L'entrée, la cadence et le passage vers Options sont mesurés dans l'émulateur (étude, §8). Aucune hypothèse ne reste pour ce changement.

## Capabilities

### New Capabilities

- `mode-select-menu` : le menu de mode généré, sa musique, et les passages entre le titre, ce menu et Options.

### Modified Capabilities

Aucune. `casaengine-project-converter` et `options-menu` ne sont pas encore archivées, et leurs exigences ne nomment pas l'écran d'arrivée.

## Impact

- **Convertisseur** : `custom-tools/DbzLegendsConverter` et ses tests, `docs/DBZ_LEGENDS_CONVERTER.md`. Aucune nouvelle entrée : `SELECT.EXE`, `SUB/USAGI.B` et la piste sont déjà lus.
- **Ressources** : rien de `data/` n'est commité ; le projet généré reste ignoré par git.
- **Dépendances dans ce dépôt** : tâche 4.3 de `add-casaengine-project-converter` (titre) et tâches 3.1 et 3.2 de `add-options-menu-and-saves` (Options, musique). Leur code est dans la branche ; il manque la recette de l'auteur pour 4.3 et 3.2.
- **Dépendance CasaEngine** : la correction de la première image d'interface d'un nouveau monde (tâche 4.3), trouvée pendant l'intégration. La manette 2 viendra de `add-ui-input-for-every-gamepad`, par la tâche 6.3 de `add-options-menu-and-saves`.
- **Conflit possible** : `add-battle-arena-conversion` modifie aussi `ProjectWriter.cs`. Le second des deux à fusionner devra reprendre ce fichier.
