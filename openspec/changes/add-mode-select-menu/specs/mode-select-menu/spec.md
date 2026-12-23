# Spec Delta

## Purpose

Donner au projet CasaEngine généré le menu de choix du mode de DRAGON BALL Z LEGENDS, avec ses images, ses animations et sa musique, et relier par lui l'écran titre et l'écran Options.

## ADDED Requirements

### Requirement: Contenu du menu de mode

Le menu SHALL présenter le titre モードセレクト et, dans cet ordre, les lignes Zキャンペーン, VSバトル et オプション, avec les images de `SUB/USAGI.B` et les positions de `SELECT.EXE`. La ligne SPバトル ne SHALL pas être affichée tant que le projet n'a pas de progression.

Preuve : `BuildModeMenuScreen @ 0x8002EA8C`, `RunModeMenu @ 0x800283A0` ; textes lus sur l'image. Niveau : CERTAIN. L'absence de SPバトル est celle d'une partie neuve (bit `0x2` de `0x801FF018`).

#### Scenario: Menu au repos

- **WHEN** l'entrée du menu est finie
- **THEN** chaque image fixe est à la place donnée par l'étude, dans un écran de 320×240

#### Scenario: Partie neuve

- **WHEN** le menu s'ouvre
- **THEN** trois lignes sont affichées, et オプション est la dernière

### Requirement: Navigation dans le menu

Haut et Bas SHALL changer de ligne en boucle, et SHALL se répéter quand la direction reste tenue, avec les délais de l'écran Options. Croix et Start ne SHALL avoir aucun effet. Aucun son de navigation ne SHALL être joué.

Preuve : `RunModeMenu @ 0x800283A0`, `FUN_80026208 @ 0x80026208`. Niveau : CERTAIN.

#### Scenario: Boucle vers le bas

- **WHEN** la ligne オプション est choisie et le joueur appuie sur Bas
- **THEN** la ligne Zキャンペーン est choisie

#### Scenario: Croix

- **WHEN** le menu est au repos et le joueur appuie sur Croix
- **THEN** le menu reste ouvert, sur la même ligne

### Requirement: Ligne choisie et portrait

La ligne choisie SHALL être affichée à sa couleur normale et les autres à la moitié. Le portrait de la ligne choisie, et lui seul, SHALL être affiché dans le panneau. Le changement SHALL être immédiat.

Preuve : `RunModeMenu @ 0x800283A0`. Niveau : CERTAIN.

#### Scenario: Passage à VSバトル

- **WHEN** Zキャンペーン est choisie et le joueur appuie sur Bas
- **THEN** VSバトル est à sa couleur normale, Zキャンペーン est assombrie, et seul le portrait de VSバトル est visible

### Requirement: Lignes sans écran

Tant que leurs écrans n'existent pas, valider Zキャンペーン ou VSバトル ne SHALL rien changer.

Source : choix provisoire du plan (question Q1), pas un comportement du jeu.

#### Scenario: Validation de VSバトル

- **WHEN** VSバトル est choisie et le joueur valide
- **THEN** le menu reste ouvert, sur la même ligne, et accepte l'entrée suivante

### Requirement: Entrée du menu

En arrivant du titre, le menu SHALL jouer son entrée complète : bandes verticales, glissement du titre, des lignes et du panneau, logo, puis éclair. Elle SHALL durer 1,805 s, sauf correction par la mesure. Le menu ne SHALL accepter aucune entrée avant sa fin, et SHALL alors avoir Zキャンペーン choisie.

Preuve : `BuildModeMenuScreen @ 0x8002EA8C`, 108 images. Niveau : CERTAIN en images, PROBABLE en secondes (étude, §4.1).

#### Scenario: Même durée à deux cadences

- **WHEN** l'entrée est jouée à 30 puis à 60 images par seconde
- **THEN** elle dure le même temps dans les deux cas

#### Scenario: Appui pendant l'entrée

- **WHEN** le joueur appuie sur Bas ou valide pendant l'entrée
- **THEN** l'appui n'a pas d'effet, et l'entrée va jusqu'à sa fin

### Requirement: Boules de cristal

Au repos, sept boules de une à sept étoiles SHALL tourner en ellipse derrière le menu, sans fin, à un tour en 3,009 s, sauf correction par la mesure. La reprise de la boucle ne SHALL pas se voir.

Preuve : `RunModeMenu @ 0x800283A0`, `FUN_80033630`. Niveau : CERTAIN pour les trajectoires, PROBABLE en secondes (étude, §4.2).

#### Scenario: Reprise de la boucle

- **WHEN** l'animation des boules recommence
- **THEN** aucune boule n'est dans l'écran à cet instant

### Requirement: Passage du titre au menu

Start sur l'écran titre SHALL ouvrir le menu de mode après le fondu au noir. Sans appui, le titre SHALL s'éteindre à la fin de son délai, puis recommencer, sans ouvrir ni le menu ni Options.

Preuve : `UpdateTitleScreen @ 0x80021E28` (TITLE.EXE). Niveau : CERTAIN pour Start et pour l'absence de passage au menu. Recommencer remplace la démonstration du jeu (question Q2).

#### Scenario: Start

- **WHEN** le joueur appuie sur Start quand PRESS START clignote
- **THEN** l'écran passe au noir, puis l'entrée du menu de mode commence

#### Scenario: Aucun appui

- **WHEN** le délai d'inactivité du titre se termine
- **THEN** le titre s'éteint puis rejoue son entrée

### Requirement: Aller dans Options et en revenir

Valider オプション SHALL jouer la sortie du menu en 0,535 s, puis ouvrir Options. Annuler dans Options SHALL ramener au menu de mode, avec une entrée courte de 0,535 s et la ligne オプション choisie.

Preuve : `BuildOptionsScreen @ 0x8002B2DC`, `UnwindOptionsScreen @ 0x8002BCBC`, `g_ModeMenuCursor @ 0x80055A0C`. Niveau : CERTAIN. Jouer les deux écrans l'un après l'autre est un choix du plan (question Q5).

#### Scenario: Aller

- **WHEN** オプション est choisie et le joueur valide
- **THEN** les éléments du menu sortent, puis l'écran Options entre

#### Scenario: Retour

- **WHEN** le joueur annule dans Options
- **THEN** le menu de mode revient sans rejouer l'entrée complète, et オプション est choisie

#### Scenario: Aller et retour répétés

- **WHEN** le joueur ouvre et quitte Options deux fois de suite
- **THEN** un seul écran est ouvert à la fin, et il accepte les entrées

### Requirement: Musique du menu

La musique du menu SHALL commencer à l'arrivée dans le menu et tourner en boucle. Elle SHALL continuer sans coupure en allant dans Options et en revenant. L'écran titre ne SHALL pas la jouer.

Preuve : `LoadUSAGI_B @ 0x80030908`, piste 3 du disque. Niveau : CERTAIN.

#### Scenario: Aller dans Options

- **WHEN** la musique joue et le joueur ouvre Options
- **THEN** la musique continue, sans reprendre au début

#### Scenario: Écran titre

- **WHEN** le projet démarre et affiche l'écran titre
- **THEN** la musique du menu ne joue pas

### Requirement: Constantes vérifiées et durées en temps

Chaque position, taille, pas et durée du menu SHALL venir de `SELECT.EXE`, avec contrôle de l'instruction qui la porte. Toute durée générée SHALL être en secondes, sans action comptée en images.

Source : règles du dépôt (`openspec/config.yaml`) et méthode de `add-options-menu-and-saves`.

#### Scenario: Exécutable différent

- **WHEN** une instruction attendue n'est pas à son adresse
- **THEN** la conversion s'arrête, nomme la constante, et n'écrit aucun fichier
