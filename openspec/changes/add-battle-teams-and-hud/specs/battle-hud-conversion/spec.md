## Purpose

Décrit ce que le convertisseur lit sur le disque pour les règles et l'affichage du combat, et ce qu'il écrit dans le projet CasaEngine.

## ADDED Requirements

### Requirement: Portraits

Le convertisseur SHALL écrire les 38 têtes de `FACE.B`, avec leurs trois dessins de 48×48.

Preuve : 38 blocs de 0x1000 octets : palette de 16 couleurs, puis dessins à +0x20, +0x4A0 et +0x920. Niveau : CERTAIN.

#### Scenario: Conversion complète

- **WHEN** on convertit le disque
- **THEN** le projet contient 114 portraits de 48×48

#### Scenario: Taille inattendue

- **WHEN** `FACE.B` n'a pas une taille de 38 × 0x1000 octets
- **THEN** le convertisseur s'arrête avec un message qui nomme le fichier et les deux tailles

### Requirement: Images de l'affichage

Le convertisseur SHALL écrire les images d'`OV_CHR_A.B` utilisées : panneau, barres, « CONNECT », lettres, chiffres, « PAUSE » et cadre de la jauge centrale. Il SHALL utiliser la palette que le jeu donne à chaque image, et les dégradés de `VS.EXE` pour la barre centrale.

Preuve : 0x80057A7C, 0x80058338, 0x80059E94, dégradés 0x800842B8 et 0x800843B8. Niveau : CERTAIN.

#### Scenario: Couleurs des équipes

- **WHEN** on ouvre les panneaux générés
- **THEN** celui de l'équipe 1 est bleu et celui de l'équipe 2 est rouge

### Requirement: Valeurs des règles

Le convertisseur SHALL lire dans `VS.EXE` les santés, places, limites, multiplicateurs, durées et vitesses de ces specs, et les écrire en secondes. Il SHALL contrôler les instructions qui portent ces valeurs.

#### Scenario: Exécutable différent

- **WHEN** une instruction attendue n'est pas à son adresse
- **THEN** le convertisseur s'arrête avec un message qui nomme la constante et l'adresse, sans écrire de projet partiel

### Requirement: Aucune ressource du jeu dans git

Les images et données extraites du disque ne SHALL jamais entrer dans git.

#### Scenario: Après une conversion

- **WHEN** on convertit le disque dans le dossier prévu
- **THEN** `git status` ne montre aucun fichier généré
