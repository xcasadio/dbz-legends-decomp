# Proposal

## Règle moteur moderne

Toute décision suit cette règle : le jeu et les features s'implémentent comme dans un moteur de jeu moderne (Unity, Unreal, Godot). On ne recrée pas le fonctionnement de la PSX ; on n'ajoute au moteur aucune exception de feature qui ne soit pas « moderne » ; on ne contourne pas les features du moteur dans la DLL gameplay (décision de l'auteur du 2026-12-22).

Consigne de l'auteur pour ce plan : « il faut implémenter le jeu et les features comme si on le faisait dans un moteur de jeu moderne (Unity, Unreal, Godot). On ne recrée pas le fonctionnement de la PSX, on ne rajoute pas au moteur d'exception de feature qui ne soit pas "moderne", et on ne contourne pas les features du moteur dans la DLL gameplay. » Les durées sont en secondes, jamais en nombre d'images.

## Décisions de l'auteur déjà prises

- La musique du menu se joue dans ce menu, sans ajout au moteur (Q13 de `add-options-menu-and-saves`, option A).
- L'entrée provisoire du titre vers Options disparaît avec ce changement (Q9 du même changement).
- Les écrans suivants (choix des combattants, mode histoire) sont inventoriés dans l'étude, mais pas couverts ici.

## Questions pour l'auteur

Le plan est écrit avec l'option A partout. Une autre réponse change la partie indiquée.

| N° | Question | A (recommandée) | Autre choix | Ce qui change |
|---|---|---|---|---|
| Q1 | Que fait Rond sur Zキャンペーン et VSバトル, dont les écrans n'existent pas encore ? | Rien. Les deux lignes sont visibles et se choisissent. | B : VSバトル ouvre provisoirement une arène, quand `add-battle-arena-conversion` sera livré. | Tâche 3.1 |
| Q2 | Que fait le titre après son délai sans appui ? Le jeu lance une démonstration, qui n'existe pas encore ; aujourd'hui, le projet généré ouvre Options. | Il s'éteint, puis recommence. La démonstration aura son changement. | B : il ouvre le menu de mode, ce que le jeu ne fait pas. | Tâche 3.3 |
| Q3 | Que fait Croix dans le menu de mode ? | Rien, comme dans le jeu. | B : retour au titre. | Tâche 3.1 |
| Q4 | Faut-il afficher SPバトル, que le jeu cache jusqu'à son déblocage ? | Non : trois lignes, comme sur une partie neuve. La ligne viendra avec la progression. | B : la montrer tout de suite, sans action. | Tâches 2.2 et 3.1 |
| Q5 | Dans le jeu, le menu et Options se croisent pendant 0,535 s. Faut-il le reproduire ? | Non : le menu sort (0,535 s), puis Options entre (0,535 s). Les boules s'effacent en fondu pendant la sortie. | B : croiser les deux écrans, ce qui oblige à ouvrir Options avant la fin de la sortie. | Tâche 3.2 |
| Q6 | Le logo et la bande verticale restent probablement visibles dans Options, et l'écran généré ne les a pas. Qui le corrige ? | La session de `add-options-menu-and-saves`, après une capture du jeu (tâche 1.2). | B : l'ajouter à ce changement. | Une tâche de plus ici |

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
- Reste à mesurer : la durée réelle de l'entrée et des boules. Le plan prend un tour de boucle par balayage, mesuré dans Options sur la même fonction d'affichage. La tâche 1.2 le vérifie.

## Capabilities

### New Capabilities

- `mode-select-menu` : le menu de mode généré, sa musique, et les passages entre le titre, ce menu et Options.

### Modified Capabilities

Aucune. `casaengine-project-converter` et `options-menu` ne sont pas encore archivées, et leurs exigences ne nomment pas l'écran d'arrivée.

## Impact

- **Convertisseur** : `custom-tools/DbzLegendsConverter` et ses tests, `docs/DBZ_LEGENDS_CONVERTER.md`. Aucune nouvelle entrée : `SELECT.EXE`, `SUB/USAGI.B` et la piste sont déjà lus.
- **Ressources** : rien de `data/` n'est commité ; le projet généré reste ignoré par git.
- **Dépendances dans ce dépôt** : tâche 4.3 de `add-casaengine-project-converter` (titre) et tâches 3.1 et 3.2 de `add-options-menu-and-saves` (Options, musique). Leur code est dans la branche ; il manque la recette de l'auteur pour 4.3 et 3.2.
- **Dépendance CasaEngine** : aucune pour réaliser ce changement. La manette 2 viendra de `add-ui-input-for-every-gamepad`, par la tâche 6.3 de `add-options-menu-and-saves`.
- **Conflit possible** : `add-battle-arena-conversion` modifie aussi `ProjectWriter.cs`. Le second des deux à fusionner devra reprendre ce fichier.
