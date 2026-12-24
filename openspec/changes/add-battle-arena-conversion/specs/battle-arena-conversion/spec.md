## Purpose

Convertir les 8 arènes de combat de DRAGON BALL Z LEGENDS en mondes 3D CasaEngine, filmés par la caméra d'ouverture du jeu, sans recopier à la main aucune valeur du jeu d'origine.

## ADDED Requirements

### Requirement: Lecture des fichiers d'arène

La bibliothèque `PsxFormats` SHALL lire `STG/STG1TX.B` à `STG/STG8TX.B` selon le format du chargeur du jeu, décrit dans le design. Elle SHALL refuser un fichier incohérent avec un message qui nomme le fichier et l'enregistrement.

Preuve : chargeur 0x80061BD8 de `VS.EXE`, format contrôlé sur les 8 fichiers. Niveau : CERTAIN.

#### Scenario: Les huit fichiers du disque

- **WHEN** on lit les 8 fichiers du disque
- **THEN** chacun donne l'image du sol (704, 0), sa palette (0, 482), l'image des montagnes (960, 0) et sa palette (0, 484)

#### Scenario: Fichier tronqué

- **WHEN** la position d'un enregistrement tombe hors du fichier
- **THEN** la lecture échoue avec un message qui nomme le fichier et l'enregistrement

### Requirement: Valeurs lues dans VS.EXE

Le convertisseur SHALL lire dans `VS.EXE` les valeurs de l'arène : couleurs de fond, projection, caméra d'ouverture, tailles du sol et des montagnes. Avant d'utiliser une valeur portée par une instruction, il SHALL vérifier que l'instruction attendue est à l'adresse attendue.

Preuve : table des couleurs 0x80082C30, projection 0x800621E8 à 0x800621F0, caméra 0x800278F8 à 0x80027960. Niveau : CERTAIN.

#### Scenario: Exécutable différent

- **WHEN** l'instruction à l'adresse d'une constante n'est pas celle attendue
- **THEN** le convertisseur s'arrête avec un message qui nomme la constante, l'adresse, l'instruction attendue et l'instruction trouvée, sans écrire de projet partiel

### Requirement: Un monde par arène

Le convertisseur SHALL écrire 8 mondes 3D, un par arène, chacun avec son sol, ses montagnes, sa couleur de fond et sa caméra. Le projet SHALL continuer de démarrer sur l'écran titre.

Preuve : 8 noms de fichiers dans la table 0x80082BA0. Niveau : CERTAIN.

#### Scenario: Ouverture dans l'éditeur

- **WHEN** l'auteur ouvre l'un des 8 mondes dans CasaEngine.Editor
- **THEN** le monde se charge sans erreur et montre l'arène correspondante

#### Scenario: Fichier d'arène manquant

- **WHEN** le dossier d'entrée ne contient pas l'un des 8 fichiers `STG/STGxTX.B`
- **THEN** le convertisseur s'arrête avec un code de sortie non nul et un message qui nomme le fichier, sans écrire de projet partiel

### Requirement: Sol

Le sol SHALL être un plan horizontal à la hauteur 0, couvert par l'image du sol de l'arène, répétée depuis le centre, sans lissage des pixels. Il SHALL s'étendre au moins jusqu'au pied des montagnes dans toutes les directions.

Preuve : `DrawStageGroundGrid` 0x80041724, coordonnées d'image 0x80041610 à 0x80041668, hauteur 0x800417F4. Niveau : CERTAIN.

#### Scenario: Échelle de l'image

- **WHEN** on mesure le sol généré
- **THEN** 31 pixels de l'image couvrent 256 unités du monde

### Requirement: Sol jusqu'aux montagnes

Aucune bande de ciel ne SHALL apparaître entre le sol et les montagnes, avec la caméra d'un combat comme avec celle d'une scène de super attaque. Le sol ne SHALL pas se voir au-dessus des montagnes.

Preuve : la grille du sol 0x80041724 et la bande des montagnes 0x80041D20 suivent la cible de la caméra (design, décision 3). Niveau : CERTAIN.

#### Scenario: Caméra loin du centre

- **WHEN** la caméra d'une scène de super attaque s'éloigne du centre de l'arène, en 4:3, 16:9 ou 21:9
- **THEN** chaque colonne de l'image montre le sol, puis les montagnes, puis le ciel, sans ciel entre les deux premiers

### Requirement: Images entières

Les images générées SHALL contenir tous les pixels du dessin : 64×64 pour le sol, 128×128 pour chaque vue des montagnes. La taille d'un pixel du sol et le point de départ de chaque image SHALL rester ceux du jeu.

Preuve : la console ne dessine jamais la dernière ligne ni la dernière colonne d'une case du sol (0x8004165C) ou d'une vue des montagnes (0x80041CB4). Ces pixels prolongent pourtant le dessin dans les 8 arènes (design, décision 3). Décision de l'auteur du 2026-12-23. Niveau : CERTAIN.

#### Scenario: Image du sol

- **WHEN** on compare l'image générée à celle du fichier, de 64×64 pixels
- **THEN** elles sont identiques

#### Scenario: Raccords

- **WHEN** l'image du sol se répète, ou qu'une vue des montagnes touche la suivante
- **THEN** le dessin continue sans coupure

### Requirement: Montagnes

Les montagnes SHALL être un décor fixe qui entoure l'arène, visible de l'intérieur. L'image SHALL être la paire de vues, placées côte à côte et répétées 8 fois sur un tour. Le décor SHALL être posé sur le sol, sans lissage des pixels et sans image inversée.

Preuve : `InitializeStageBackdropStrip` 0x80041AA8, `DrawStageBackdropStrip` 0x80041D20, défilement 0x80041D80 à 0x80041E3C. Niveau : CERTAIN.

#### Scenario: Place du décor

- **WHEN** on regarde le centre de l'image depuis la caméra d'ouverture
- **THEN** le pied et le haut du décor sont sur les mêmes lignes que la bande du jeu, placée à 2385 unités du centre, de 28 unités sous le sol à 868 au-dessus

#### Scenario: Horizon courbé, limite provisoire

- **WHEN** on regarde les bords d'une image de 320×240 depuis la caméra d'ouverture
- **THEN** l'horizon est courbé : le pied du décor est au plus 10 lignes plus bas que dans le jeu, et les montagnes sont décalées de 9 pixels au plus en largeur
- **AND** cet écart est accepté pour ce morceau seulement ; il est à revoir avec la caméra de combat (morceau 3)

#### Scenario: Tour complet

- **WHEN** la caméra fait un tour complet autour du centre
- **THEN** la paire d'images défile 8 fois, sans couture visible au point de départ

### Requirement: Éclaircissement au loin

Le sol SHALL s'éclaircir avec la distance à la caméra. Dans le jeu, sa couleur est multipliée par environ `1 + profondeur / 8192`, au plus par 2. Les montagnes SHALL garder leurs couleurs. Le monde SHALL obtenir cet effet avec le brouillard du moteur, à toute hauteur de caméra.

Preuve : sol, 0x80041888 à 0x80041998 ; montagnes, teinte neutre 0x80 posée une seule fois (0x80041AFC à 0x80041CE0). Niveau : CERTAIN pour le jeu. Le rendu par le brouillard est une approximation.

#### Scenario: Sol proche et sol lointain

- **WHEN** on compare la couleur moyenne du sol au premier plan et au pied des montagnes
- **THEN** le sol lointain est plus clair que le sol proche
- **AND** sa couleur moyenne suit la formule du jeu, dans les 8 arènes, grâce à une couleur de brouillard plus claire que le sol (`color_intensity`)

#### Scenario: Haut des montagnes

- **GIVEN** le matériau des montagnes sans brouillard (`disable_fog`)
- **WHEN** on regarde le haut des montagnes, peint de la couleur du ciel
- **THEN** il a exactement la couleur de fond du monde, sauf dans l'arène 8, où les fichiers du jeu diffèrent d'un cran de bleu (31 contre 30 sur 31)

### Requirement: Cadrage de la caméra d'ouverture

La caméra SHALL viser un point à 352 unités au-dessus du centre de l'arène, à une distance de 1568 unités, inclinée de 22,5° vers le bas.

Preuve : cible 0x800278F8, inclinaison 0x8002790C, distance 0x8002791C. Niveau : CERTAIN.

#### Scenario: Cadrage

- **WHEN** on compare une image du monde généré à une capture du plan d'ouverture du jeu, au même angle
- **THEN** au centre de l'image, l'horizon, le bas des montagnes et l'échelle du sol sont à la même place, à 3 pixels près dans une image de 320×240

### Requirement: Affichage dans toute la fenêtre

Les mondes de combat SHALL utiliser toute la fenêtre, à sa vraie résolution, au lieu de l'affichage 320×240 du projet. Le champ vertical SHALL rester celui du jeu pour toute forme de fenêtre. Une fenêtre plus large SHALL montrer plus de décor sur les côtés, et le sol et le décor SHALL couvrir toute sa largeur. Les menus SHALL garder l'affichage du projet.

Preuve : demande de l'auteur du 2026-12-23. Ce n'est pas un comportement du jeu d'origine.

#### Scenario: Fenêtre 4:3

- **WHEN** un monde d'arène est affiché dans une fenêtre 4:3
- **THEN** l'image a le cadrage du jeu et remplit la fenêtre

#### Scenario: Fenêtre 16:9

- **WHEN** un monde d'arène est affiché dans une fenêtre 16:9 de même hauteur
- **THEN** le centre de l'image est identique à l'image 4:3, et le sol, le décor et le ciel vont jusqu'aux deux bords, sans bande noire

#### Scenario: Écran titre

- **WHEN** l'écran titre est affiché dans une fenêtre 16:9
- **THEN** il garde son image de 320×240, agrandie par un facteur entier, avec des bandes noires

### Requirement: Rotation de la caméra en temps

La caméra SHALL tourner autour de sa cible à vitesse constante, environ 10,5° par seconde, à la fréquence de l'écran. Le monde généré ne SHALL contenir aucune action comptée en frames.

Preuve : pas de 6/4096 de tour à 0x80027958, niveau CERTAIN. La cadence de 19,942 pas par seconde est mesurée dans PCSX-Redux le 2026-12-23 : un pas toutes les 3 images de l'écran.

#### Scenario: Un tour

- **WHEN** 34,2 secondes se sont écoulées
- **THEN** la caméra a fait un tour, à 0,1 seconde près, quelle que soit la fréquence de l'écran

### Requirement: Aucune ressource du jeu dans git

Les images, mondes et modèles générés SHALL rester dans le dossier de sortie ignoré par git.

#### Scenario: Après une conversion

- **WHEN** on lance une conversion complète dans `projects/`
- **THEN** `git status` ne montre aucun fichier généré
