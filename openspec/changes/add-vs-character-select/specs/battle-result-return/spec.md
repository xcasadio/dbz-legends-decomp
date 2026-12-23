## Purpose

Décrit ce que le combat rend, l'écran de résultat et les suites proposées.

## ADDED Requirements

### Requirement: Résultat du combat

Le combat SHALL rendre l'équipe gagnante et la configuration jouée. Un combat quitté depuis la pause SHALL ne rendre aucun gagnant et ne SHALL pas montrer l'écran de résultat.

Preuve : `RunBattleHandback @ 0x800578E0` pour le gagnant ; sortie depuis la pause : choix de la partie E.

#### Scenario: Quitter depuis la pause

- **WHEN** un joueur choisit « FIGHTER SELECT » dans la pause
- **THEN** le choix des équipes s'ouvre directement

### Requirement: Écran de résultat

Après un combat gagné, l'écran SHALL montrer l'image des combattants et « 1P WIN », « 2P WIN » ou « COM WIN », avec les images du jeu. « 1P » SHALL désigner l'équipe 1 dirigée par un joueur, « 2P » l'équipe 2 dirigée par un joueur, et « COM » toute équipe dirigée par l'IA. La piste 5 du disque SHALL être jouée une fois.

Preuve : 0x800578E0, 0x80029200, `FUN_800313f4 @ 0x800313F4`, `SUB/VSEXT.B`. Niveau : CERTAIN.

#### Scenario: Victoire du joueur 2

- **WHEN** l'équipe 2 gagne en mode 1P VS 2P
- **THEN** l'écran montre « 2P WIN »

#### Scenario: Victoire de l'IA

- **WHEN** l'équipe 2 gagne en mode 1P VS COM
- **THEN** l'écran montre « COM WIN »

#### Scenario: IA contre IA

- **WHEN** l'équipe 1 gagne en mode COM VS COM
- **THEN** l'écran montre « COM WIN »

### Requirement: Suites proposées

Une fois les mots en place, l'écran SHALL proposer « REMATCH », « FIGHTER SELECT » et « MODE SELECT », avec « REMATCH » choisi. Les deux manettes et le clavier SHALL agir. Une touche déjà tenue à l'ouverture ne SHALL rien valider.

Preuve : choix du projet (F6). Le jeu ramène au titre avec START.

#### Scenario: Touche tenue

- **WHEN** un joueur tient Rond depuis la fin du combat
- **THEN** rien n'est validé tant qu'il n'a pas relâché puis appuyé de nouveau

### Requirement: Revanche

« REMATCH » SHALL lancer un combat neuf avec la même configuration, arène comprise.

Preuve : choix du projet (F7).

#### Scenario: Même combat

- **WHEN** un joueur choisit « REMATCH »
- **THEN** le monde de combat reçoit une configuration égale à la précédente

### Requirement: Nouveau choix

« FIGHTER SELECT » SHALL ouvrir le choix des équipes dans le même mode, avec les mêmes personnages et aucune ligne validée. Croix SHALL y mener au choix du mode, puis au menu de mode.

Preuve : choix du projet (F8).

#### Scenario: Changer un personnage

- **WHEN** un joueur choisit « FIGHTER SELECT » après un combat
- **THEN** les six places montrent les équipes de ce combat, et peuvent être changées

### Requirement: Retour au menu de mode

« MODE SELECT » SHALL ouvrir le menu de mode au repos, sur la ligne VSバトル, avec la musique du menu et sans repasser par le titre.

Preuve : choix du projet (F6).

#### Scenario: Retour

- **WHEN** un joueur choisit « MODE SELECT »
- **THEN** le menu de mode s'affiche avec VSバトル choisie
