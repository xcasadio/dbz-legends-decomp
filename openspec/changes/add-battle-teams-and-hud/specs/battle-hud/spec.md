## Purpose

Décrit ce que l'écran montre pendant un combat VS : panneaux des combattants, jauge centrale et enchaînements.

## ADDED Requirements

### Requirement: Panneaux des combattants

Chaque combattant présent SHALL avoir un panneau avec son portrait, sa santé et son ki. L'équipe 1 SHALL être à gauche, l'équipe 2 à droite et en miroir. Le combattant actif SHALL être en haut, dans un panneau plus grand. Les autres SHALL suivre dans l'ordre des places. Chaque panneau SHALL montrer aussi le portrait de sa cible, sauf pendant un enchaînement.

Preuve : 0x80083E1C, 0x80057A7C, 0x80058120, 0x8005C048 (la cible est dessinée pour toutes les places). Niveau : CERTAIN.

#### Scenario: Changement de combattant

- **WHEN** le troisième combattant devient actif
- **THEN** son panneau rejoint le haut en 0,40 seconde et grandit en 0,20 seconde, et les deux autres descendent

#### Scenario: Combattant vaincu

- **WHEN** un combattant est vaincu
- **THEN** son panneau reste pendant le K.-O., puis sort par le bord de son côté, et ceux du dessous remontent

#### Scenario: Super attaque

- **WHEN** une super attaque commence
- **THEN** tous les panneaux sortent de l'écran, et reviennent à la reprise du combat

### Requirement: Santé affichée

La barre de santé SHALL rejoindre la vraie santé : à 399 unités par seconde tant que l'écart atteint 20 unités, puis à 20 unités par seconde. À 0, elle SHALL se vider aussitôt. La barre de ki SHALL montrer la valeur réelle sans délai.

Preuve : 0x8005B1BC (20 puis 1 par pas), 0x8005A688 (santé à 0). Niveau : CERTAIN.

#### Scenario: Gros coup

- **WHEN** la santé passe de 1600 à 1200
- **THEN** la barre met environ 1,95 seconde à rejoindre 1200, à 30, 60 et 144 images par seconde

#### Scenario: Combattant vaincu

- **WHEN** la santé tombe de 600 à 0
- **THEN** la barre est vide aussitôt

### Requirement: Expression des portraits

Le portrait SHALL montrer le visage du combattant touché ou celui de l'attaque pendant l'action et 0,40 seconde après. Sinon il SHALL montrer le visage normal.

Preuve : 0x80055F94, 0x80058120. Le deuxième dessin est celui du combattant touché, le troisième celui de l'attaque. Niveau : CERTAIN.

#### Scenario: Coup reçu

- **WHEN** un combattant est touché
- **THEN** son portrait change aussitôt et redevient normal 0,40 seconde après la fin de la réaction

### Requirement: Jauge centrale

La jauge SHALL être en bas au centre, bleue du côté de l'équipe 1 et rouge du côté de l'équipe 2. La limite entre les couleurs SHALL suivre la valeur. Chaque couleur SHALL défiler vers l'autre à 20 pixels par seconde, et jusqu'à 160 pour celle qui gagne du terrain. Pleine, la jauge SHALL clignoter. Elle SHALL sortir de l'écran pendant une super attaque.

Preuve : 0x8005C6E4, 0x80059E94. Niveau : CERTAIN.

#### Scenario: Valeur moyenne

- **WHEN** POWER BALANCE vaut +15000
- **THEN** le bleu occupe 75 % de la barre

### Requirement: Compteur d'enchaînement

À partir de deux coups, le panneau de l'attaquant SHALL montrer le nombre de coups et « CONNECT » à la place de la santé et de la cible ; le ki SHALL rester visible. Il SHALL revenir à la santé quand l'enchaînement se termine. Le nombre SHALL être limité à 99.

Preuve : 0x80058120, 0x80058338. Niveau : CERTAIN.

#### Scenario: Deuxième coup

- **WHEN** un enchaînement passe de un à deux coups
- **THEN** le panneau se retourne en 0,40 seconde et montre 2

### Requirement: Meilleur enchaînement

Quand un enchaînement bat le record du combat, l'écran SHALL montrer « HiCONNECT » et le nombre. Le bandeau SHALL entrer par la gauche en 0,40 seconde, rester 3,21 secondes, puis sortir. Seules les équipes jouées par un humain SHALL compter, ou les deux si l'IA joue seule.

Preuve : 0x8005C048, 0x80084220, 0x80084234. Niveau : CERTAIN, sauf les équipes comptées, choix du projet.

#### Scenario: Record battu

- **WHEN** le record est de 5 et qu'un enchaînement atteint 6
- **THEN** le bandeau montre 6

### Requirement: Taille d'écran

L'affichage SHALL garder ses proportions et rester net à toute taille de fenêtre. En 16:9, les panneaux SHALL rester près des bords et la jauge au centre.

#### Scenario: Fenêtre large

- **WHEN** la fenêtre passe de 4:3 à 16:9
- **THEN** les panneaux suivent les bords gauche et droit, sans être étirés
