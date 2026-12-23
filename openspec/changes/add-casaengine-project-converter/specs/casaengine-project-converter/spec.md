## Purpose

Générer, à partir des fichiers extraits du disque de DRAGON BALL Z LEGENDS, un projet CasaEngine ouvrable dans CasaEngine.Editor, sans recopier à la main aucune valeur du jeu d'origine.

## ADDED Requirements

### Requirement: Entrée et sortie du convertisseur

Le convertisseur SHALL prendre en paramètres le dossier des fichiers extraits du disque et le dossier de sortie du projet. Il SHALL écrire le projet complet dans le dossier de sortie, et ne SHALL écrire nulle part ailleurs.

#### Scenario: Conversion réussie

- **WHEN** le convertisseur est lancé avec un dossier d'entrée qui contient `TITLE.EXE` et `SUB/TITLE.B`, et un dossier de sortie vide
- **THEN** le dossier de sortie contient un projet CasaEngine, et le code de sortie vaut 0

#### Scenario: Fichier d'entrée manquant

- **WHEN** le dossier d'entrée ne contient pas `SUB/TITLE.B`
- **THEN** le convertisseur s'arrête avec un code de sortie non nul et un message qui nomme le fichier manquant, sans écrire de projet partiel

### Requirement: Projet ouvrable dans l'éditeur

Le projet généré SHALL s'ouvrir dans CasaEngine.Editor et se lancer dans le jeu CasaEngine sans erreur de chargement, avec une résolution virtuelle de 320×240.

#### Scenario: Ouverture dans l'éditeur

- **WHEN** l'auteur ouvre le projet généré dans CasaEngine.Editor
- **THEN** l'écran titre (`.uiscreen` et son XAML) se charge sans erreur et passe les contrôles de chargement du moteur

#### Scenario: Lancement du jeu

- **WHEN** le projet généré est lancé dans le jeu CasaEngine
- **THEN** l'écran titre s'ouvre au démarrage, au-dessus d'un monde vide

### Requirement: Images et sprites de l'écran titre

Le convertisseur SHALL décoder les images de `SUB/TITLE.B` avec leurs palettes et SHALL créer un sprite par sprite des 5 groupes de `TITLE.B`, avec le rectangle dans l'image, la taille et le point d'origine lus dans le fichier.

#### Scenario: Comparaison avec le jeu

- **WHEN** l'écran titre généré est affiché à l'état final de son entrée
- **THEN** chaque sprite est à la même place et a la même image que sur une capture de PCSX-Redux au même instant de l'écran d'origine

### Requirement: Valeurs d'animation lues dans l'exécutable

Le convertisseur SHALL lire chaque valeur d'animation de l'écran titre (durées, pas, positions de départ, délai d'inactivité, période du clignotement) dans `TITLE.EXE`, à une adresse prouvée dans Ghidra ; avant de l'utiliser, il SHALL vérifier que les octets à cette adresse sont l'instruction attendue.

#### Scenario: Instruction attendue présente

- **WHEN** l'octet de l'instruction à l'adresse d'une constante correspond au motif attendu
- **THEN** le convertisseur utilise la valeur immédiate qu'elle contient

#### Scenario: Exécutable différent

- **WHEN** l'instruction à l'adresse d'une constante ne correspond pas au motif attendu, par exemple parce que l'exécutable vient d'une autre version du disque
- **THEN** le convertisseur s'arrête avec un message qui nomme la constante, l'adresse, les octets attendus et les octets trouvés

### Requirement: Conversion en temps

Toute durée ou tout pas exprimé par frame dans le jeu d'origine SHALL être converti en secondes ou en unités par seconde avec la cadence d'images mesurée de l'écran d'origine ; le projet généré ne SHALL contenir aucune action comptée en frames.

#### Scenario: Glissement

- **WHEN** un sprite glisse de `d` unités par frame pendant `n` frames dans l'écran d'origine, à une cadence mesurée de `f` images par seconde
- **THEN** l'animation générée le déplace de `d × n` unités en `n / f` secondes

#### Scenario: Aucune action en frames

- **WHEN** on relit les animations et les commandes de l'écran généré
- **THEN** toutes leurs durées sont des temps, et aucune action ne compte des frames

### Requirement: Écran titre animé

L'écran d'interface généré SHALL rejouer la suite de l'écran titre d'origine : fondu d'entrée, glissements d'entrée, clignotement de PRESS START, sortie sur appui de Start ou à la fin du délai d'inactivité, fondu de sortie. Il SHALL n'utiliser que des features du moteur : `animate` et `wait_animations` (ADR-0334 de CasaEngine) pour l'entrée, `ui_animations`, `play_animation` et `input_commands` (changement CasaEngine `add-ui-screen-animations`) pour le clignotement et la sortie, `fade_screen`, `wait_fade` et `close_screen`. Comme dans le jeu, Start SHALL n'agir qu'une fois l'entrée finie (décision de l'auteur du 2026-12-23, option B). Le délai d'inactivité SHALL être la fin d'une animation, jamais un minuteur.

#### Scenario: Délai d'inactivité

- **WHEN** l'écran titre généré tourne sans aucune entrée
- **THEN** le fondu de sortie commence après la durée d'inactivité convertie depuis l'exécutable

#### Scenario: Start pendant l'entrée

- **WHEN** le joueur appuie sur Start pendant le fondu d'entrée ou les glissements
- **THEN** l'écran ne sort pas, et l'entrée continue jusqu'au clignotement

#### Scenario: Appui sur Start

- **WHEN** le joueur appuie sur Start de la manette, ou sur Entrée au clavier, pendant le clignotement
- **THEN** le fondu de sortie commence

### Requirement: Projet généré hors de git

Le dossier de sortie par défaut du projet généré SHALL être ignoré par git ; aucune ressource extraite du jeu ne SHALL être commitée.

#### Scenario: Après une conversion

- **WHEN** le convertisseur a écrit le projet dans son dossier de sortie par défaut
- **THEN** `git status` ne montre aucun fichier du projet généré

### Requirement: Lecture des formats sans duplication

Le convertisseur SHALL lire les images et la structure de `TITLE.B` avec le même code que les outils existants du dépôt (bibliothèque `PsxFormats`, sans MonoGame, utilisée aussi par `PsxTools` et les viewers) ; aucun second lecteur du même format ne SHALL exister.

#### Scenario: Viewer et convertisseur

- **WHEN** le viewer `TITLE.B` de DbzLegendsAnalyser et le convertisseur lisent le même fichier
- **THEN** ils passent par le même lecteur et obtiennent les mêmes groupes de sprites
