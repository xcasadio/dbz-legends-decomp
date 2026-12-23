## ADDED Requirements

### Requirement: Nuages

Chaque arène SHALL avoir 80 nuages, à des places fixes du monde, de 600 à 1400 unités de haut, parallèles à l'écran et agrandis 5 fois. Les arènes 3 et 7 SHALL utiliser leur image de 88×40 pixels, les autres celle de 96×32.

Preuve : `DrawStageTiledSpritesTask` 0x80040F78, table 0x80082750, images 0x80082720 et 0x80082738. Niveau : CERTAIN.

#### Scenario: Image selon l'arène

- **WHEN** on ouvre les mondes des arènes 1 et 3
- **THEN** un nuage mesure 480×160 unités dans la première et 440×200 dans la seconde

### Requirement: Visibilité des nuages

Les nuages SHALL être visibles quand le milieu des combattants est assez bas, selon la règle du jeu : hauteur inférieure à 0,375 H + 0,86 V, avec H et V leurs écarts horizontal et vertical (plus un terme de près, voir le design). Sinon, et hors combat, ils SHALL être cachés. Le changement SHALL se faire par un fondu de 0,25 seconde.

Preuve : test 0x80041090 sur la cible de la caméra du jeu, calculée à 0x800289DC ; captures de PCSX-Redux. Niveau : CERTAIN pour la règle. Le fondu est un ajout (question 6).

#### Scenario: Combattants au sol

- **WHEN** les deux combattants sont au sol, à 400 unités l'un de l'autre
- **THEN** les nuages sont visibles

#### Scenario: Combattants en haut

- **WHEN** les deux combattants sont à 768 unités de haut, à 400 unités l'un de l'autre
- **THEN** aucun nuage n'est visible

#### Scenario: Plan d'ouverture

- **WHEN** la caméra d'ouverture tourne
- **THEN** aucun nuage n'est visible

## MODIFIED Requirements

### Requirement: Montagnes

Les montagnes SHALL être un décor plat, vertical, toujours tourné vers la caméra et placé derrière sa cible, à 2385 unités, de 28 unités sous le sol à 868 au-dessus. L'horizon SHALL être droit. L'image SHALL être la paire de vues, placées côte à côte, qui défile 8 fois quand la caméra fait un tour. Le décor SHALL être sans lissage des pixels et sans image inversée. Il SHALL rester derrière tout le reste, quelle que soit la distance de la caméra.

Preuve : `InitializeStageBackdropStrip` 0x80041AA8, `DrawStageBackdropStrip` 0x80041D20, défilement 0x80041D80 à 0x80041E3C. Niveau : CERTAIN. Dans le jeu, la distance derrière la cible va de 2341 à 2667 selon sa hauteur ; une distance fixe est un écart voulu.

#### Scenario: Place du décor

- **WHEN** on compare le pied du décor à celui du jeu, au centre de l'image, avec la caméra placée comme celle du jeu, à l'ouverture et dans les cadrages de combat mesurés
- **THEN** l'écart est de 3 lignes au plus, dans une image de 240 lignes

#### Scenario: Horizon droit

- **WHEN** on regarde le pied du décor d'un bord à l'autre de l'image
- **THEN** il est sur la même ligne, à 1 pixel près

#### Scenario: Tour complet

- **WHEN** la caméra fait un tour complet autour du centre
- **THEN** la paire d'images défile 8 fois, sans couture visible au point de départ

#### Scenario: Caméra loin

- **WHEN** la caméra est à 3840 unités de sa cible
- **THEN** le décor remplit toute la largeur de l'image, en 4:3 et en 16:9

### Requirement: Éclaircissement au loin

Le sol SHALL s'éclaircir avec la distance à la caméra : sa couleur est multipliée par environ `1 + distance / 8192`, au plus par 2. Cet effet SHALL rester juste quand la caméra change de hauteur. Les montagnes SHALL garder leurs couleurs. Le monde SHALL l'obtenir avec le brouillard du moteur.

Preuve : sol, 0x80041888 à 0x80041998 ; montagnes, teinte neutre 0x80 posée une seule fois (0x80041AFC à 0x80041CE0). Niveau : CERTAIN pour le jeu. Le rendu par le brouillard est une approximation.

#### Scenario: Sol proche et sol lointain

- **WHEN** on compare la couleur moyenne du sol au premier plan et au pied des montagnes
- **THEN** le sol lointain est plus clair que le sol proche

#### Scenario: Caméra basse et caméra haute

- **WHEN** on mesure la couleur moyenne du sol à la même distance, avec la caméra à 100 puis à 1000 unités de haut
- **THEN** l'écart est de 2 niveaux au plus, sur 255

#### Scenario: Haut des montagnes

- **WHEN** on regarde le haut des montagnes, peint de la couleur du ciel
- **THEN** il a exactement la couleur de fond du monde, sauf dans l'arène 8, où les fichiers du jeu diffèrent d'un cran de bleu (31 contre 30 sur 31)
