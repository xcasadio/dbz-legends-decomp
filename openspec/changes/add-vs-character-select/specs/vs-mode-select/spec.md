## Purpose

Décrit le choix du mode VS, entre le menu de mode et le choix des équipes.

## ADDED Requirements

### Requirement: Accès depuis le menu de mode

La ligne VSバトル du menu de mode SHALL ouvrir le choix du mode VS. La musique du menu SHALL continuer sans reprendre au début.

Preuve : `RunVsModeScreen @ 0x80030EF8`. Niveau : CERTAIN.

#### Scenario: Ouvrir

- **WHEN** le joueur valide VSバトル
- **THEN** le choix du mode VS s'affiche, et la musique ne s'interrompt pas

### Requirement: Contenu et navigation

L'écran SHALL présenter, dans cet ordre, « 1P VS 2P », « 1P VS COM » et « COM VS COM », avec les images et les positions du jeu. Haut et Bas SHALL changer de ligne en boucle. Les deux manettes SHALL agir.

Preuve : `FUN_8002a178 @ 0x8002A178`, `RunListSelect @ 0x80033D34`. Niveau : CERTAIN.

#### Scenario: Boucle

- **WHEN** « COM VS COM » est choisie et un joueur appuie sur Bas
- **THEN** « 1P VS 2P » est choisie

### Requirement: Mode choisi d'avance

À la première ouverture, l'écran SHALL choisir « 1P VS 2P » si une deuxième manette est branchée, et « 1P VS COM » sinon. « 1P VS 2P » SHALL rester possible sans deuxième manette. Aux ouvertures suivantes, l'écran SHALL reprendre la dernière ligne, avec la même règle si c'est « 1P VS 2P ».

Preuve : `RunVsModeScreen @ 0x80030EF8`. Niveau : CERTAIN.

#### Scenario: Une seule manette

- **WHEN** l'écran s'ouvre pour la première fois avec une seule manette
- **THEN** « 1P VS COM » est choisie

#### Scenario: Deux manettes

- **WHEN** l'écran s'ouvre pour la première fois avec deux manettes
- **THEN** « 1P VS 2P » est choisie

### Requirement: Valider et revenir

Rond SHALL ouvrir le choix des équipes pour le mode choisi. Croix SHALL revenir au menu de mode, sur la ligne VSバトル.

Preuve : `FUN_8002a6f8 @ 0x8002A6F8`. Niveau : CERTAIN.

#### Scenario: Revenir

- **WHEN** le joueur appuie sur Croix
- **THEN** le menu de mode revient, avec VSバトル choisie

### Requirement: Animations en secondes

L'entrée et le retour SHALL durer 0,535 seconde chacun, à une image près, à 30, 60 et 144 images par seconde.

Preuve : 32 images du jeu à 59,826 images par seconde. Niveau : CERTAIN.

#### Scenario: Trois cadences

- **WHEN** l'entrée est jouée à 30, 60 et 144 images par seconde
- **THEN** elle finit après 0,535 seconde, à une image près
