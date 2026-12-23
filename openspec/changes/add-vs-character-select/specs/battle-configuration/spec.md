## Purpose

Décrit comment les menus remplissent la configuration du combat. Les types et leurs contrôles appartiennent à `add-battle-teams-and-hud`.

## ADDED Requirements

### Requirement: Contenu de la configuration

Le choix des équipes SHALL remplir la configuration commune : deux équipes de un à trois numéros de combattant, ce qui dirige chacune (joueur 1, joueur 2 ou IA), l'arène de 1 à 8 et la difficulté. Le mode choisi SHALL se traduire seulement par les deux contrôleurs.

Preuve : valeurs 0x801FF100 à 0x801FF10C et 0x801FF01C ; `SelectFighterCommand @ 0x80049F54`. Niveau : CERTAIN pour les valeurs du jeu.

#### Scenario: Un joueur contre l'IA

- **WHEN** le mode est 1P VS COM
- **THEN** l'équipe 1 est dirigée par le joueur 1 et l'équipe 2 par l'IA

#### Scenario: Places vides

- **WHEN** une ligne contient une place vide entre deux personnages
- **THEN** l'équipe a deux combattants, dans l'ordre de la ligne

### Requirement: Configuration toujours acceptée

Toute sélection validée à l'écran SHALL donner une configuration acceptée par les contrôles communs.

#### Scenario: Toutes les tailles d'équipe

- **WHEN** les équipes validées ont un, deux ou trois personnages, dans chacun des trois modes
- **THEN** la configuration est créée sans erreur

### Requirement: Arène au hasard

L'arène SHALL être tirée parmi les huit, avec la même chance, à chaque validation des équipes. Une revanche SHALL garder l'arène. Aucun écran de choix ne SHALL être montré.

Preuve : `rand() & 7` à 0x800623EC. Le jeu donne toujours la quatrième. Le vrai tirage est un choix du projet (F3).

#### Scenario: Nombreux départs

- **WHEN** 8000 configurations sont créées avec une graine fixe
- **THEN** chaque arène sort entre 850 et 1150 fois

### Requirement: Difficulté du joueur

La configuration SHALL prendre la difficulté du réglage `game.difficulty` au moment du départ.

Preuve : 0x801FF01C, lu par `VS.EXE`. Niveau : CERTAIN.

#### Scenario: Réglage changé

- **WHEN** le joueur choisit スーパー dans Options, puis lance un combat
- **THEN** la configuration porte la difficulté Super

### Requirement: Configuration par défaut

Un monde de combat ouvert sans passer par les menus SHALL recevoir une configuration par défaut, lue dans les données du projet.

#### Scenario: Ouverture depuis l'éditeur

- **WHEN** l'auteur lance directement un monde de combat
- **THEN** le combat se prépare avec la configuration par défaut
