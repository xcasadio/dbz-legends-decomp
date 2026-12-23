## Purpose

Traduire les super attaques de DRAGON BALL Z LEGENDS en assets CasaEngine ordinaires, une fois pour toutes, à la conversion.

## ADDED Requirements

### Requirement: Lecture complète des scènes

Le convertisseur SHALL lire en entier les 50 fichiers de scène de `CH_BIN1` et `CH_BIN2`, sans `CH_NO`. Une commande inconnue SHALL arrêter la conversion avec le nom du fichier et la position.

Preuve : table des commandes 0x800822F4 ; 46 commandes différentes comptées dans ces fichiers. Niveau : CERTAIN.

#### Scenario: Scène CH_01

- **WHEN** on lit `CH_01.BIN`
- **THEN** on trouve 383 commandes de 30 sortes, et 37 entrées de maillage

#### Scenario: Commande inconnue

- **WHEN** un fichier contient une commande au-delà de 0x32
- **THEN** la conversion s'arrête avec le nom du fichier et la position, sans écrire de projet partiel

### Requirement: Données de scène lues dans VS.EXE

Le convertisseur SHALL lire dans `VS.EXE` les scènes de chaque personnage, les dégâts, la musique et les places de fin, après contrôle des instructions qui les utilisent.

Preuve : tables 0x80082164, 0x80082264, 0x8008222C et 0x800822D0. Niveau : CERTAIN.

#### Scenario: Personnage 1

- **WHEN** on lit les données générées pour le personnage 1
- **THEN** ses scènes sont la 1 et la 2, avec 500 et 650 points de dégâts et les musiques 0 et 1

### Requirement: Assets ordinaires

Chaque scène SHALL devenir une cinématique, un mouvement de caméra, des effets, des modèles et des textures CasaEngine. Le projet généré ne SHALL contenir ni programme de scène, ni interpréteur.

#### Scenario: Ouverture dans l'éditeur

- **WHEN** on ouvre une scène convertie dans l'éditeur
- **THEN** ses assets s'ouvrent et le validateur de cinématiques ne signale aucune erreur

### Requirement: Durées en secondes

Toutes les clés SHALL être en secondes, calculées avec la cadence mesurée. Les attentes dues au disque ou au chargement des voix SHALL être supprimées.

Preuve : attente de chargement dans la commande 0x2F ; cadence d'une scène INCONNUE jusqu'à la tâche 1.2.

#### Scenario: Trois fréquences d'écran

- **WHEN** on joue la même scène à 30, 60 et 144 images par seconde
- **THEN** elle dure le même temps, à une image près, et finit dans le même état

### Requirement: Résultat identique à chaque conversion

Deux conversions des mêmes fichiers SHALL donner les mêmes assets, y compris pour les 13 scènes qui tirent au sort.

#### Scenario: Conversion répétée

- **WHEN** on convertit deux fois `CH_06`
- **THEN** les fichiers écrits sont identiques

### Requirement: Fidélité au jeu

Pour les scènes mesurées, la caméra et les combattants SHALL suivre le jeu, à 0,5 unité et 0,25° près, hors tirage au sort et hors attentes de la console.

#### Scenario: Comparaison de CH_01

- **WHEN** on compare les pistes de `CH_01` au relevé fait dans l'émulateur
- **THEN** chaque pas relevé est dans la tolérance

### Requirement: Coéquipiers facultatifs

Une scène SHALL se jouer avec un, deux ou trois combattants de chaque côté. Un coéquipier absent ne SHALL rien changer au reste.

Preuve : rôles vides mis à zéro par 0x80035030. Niveau : CERTAIN.

#### Scenario: Duel

- **WHEN** on joue `CH_01` à un contre un
- **THEN** la scène va jusqu'au bout, sans coéquipier ni avertissement
