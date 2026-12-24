## Purpose

Donner à chaque combattant le tir de ki de DRAGON BALL Z LEGENDS : charge, salve, visée, vol, déviation et impact, en temps réel et quelle que soit la fréquence de l'écran.

## ADDED Requirements

### Requirement: Charge du tir

Le combattant SHALL charger son tir tant que Carré est tenu. La charge SHALL atteindre son maximum en 2,006 s, puis y rester jusqu'au relâchement.

Preuve : `UpdateFighterState21` 0x8004BF50. Niveau : CERTAIN.

#### Scenario: Charge tenue longtemps

- **WHEN** le personnage 1 tient Carré pendant 5 s puis le relâche
- **THEN** la salve compte 20 boules, comme après 2,006 s

### Requirement: Nombre de boules

Au relâchement, la salve SHALL compter le nombre de boules du personnage multiplié par la charge, arrondi en dessous, avec au moins une boule.

Preuve : table 0x800835CB, 0x8004BF50. Niveau : CERTAIN.

#### Scenario: Appui bref

- **WHEN** le joueur appuie sur Carré et le relâche aussitôt
- **THEN** une seule boule part

#### Scenario: Demi-charge

- **WHEN** le personnage 3 relâche Carré après 1,003 s
- **THEN** la salve compte 15 boules

### Requirement: Cadence de la salve

La salve SHALL tirer 19,942 boules par seconde. Le nombre de boules, leur heure de départ et leur trajectoire MUST être les mêmes à 30, 60 et 144 images par seconde.

Preuve : une boule par pas, 0x8004BF50. Niveau : CERTAIN.

#### Scenario: Trois fréquences

- **WHEN** la même salve de 20 boules est calculée à 30, 60 et 144 images par seconde
- **THEN** 2 s après le relâchement, les boules sont aux mêmes places, à 0,1 unité près

### Requirement: Coût en ki

Chaque boule SHALL coûter le ki du personnage au moment où elle part. Le ki MUST NOT passer sous zéro, et une salve commencée SHALL aller au bout.

Preuve : `SpendFighterKi` 0x8004A108, table 0x80083968, colonne 1 × 100 / 8. Fin sans ki : mesurée (tâche 1.2). Niveau : CERTAIN.

#### Scenario: Salve complète

- **WHEN** le personnage 1 tire 20 boules avec 16000 de ki
- **THEN** il lui reste 12000 de ki

### Requirement: Départ et visée

Une boule SHALL partir de la main du combattant et viser la place de l'adversaire au moment du départ. Elle MUST NOT suivre l'adversaire ensuite.

Preuve : 0x80042F74, table 0x80082C8A, flux 0x21 à 0x80104C70. Niveau : CERTAIN.

#### Scenario: Adversaire qui s'écarte

- **WHEN** l'adversaire se déplace de 200 unités après le départ d'une boule
- **THEN** la boule continue tout droit

### Requirement: Dispersion

La visée SHALL être exacte sous 0,50 s de charge, s'écarter de 10 unités au plus sur chaque axe sous 1,00 s, puis de 20 unités au plus à l'horizontale et 10 en hauteur.

Preuve : 0x80104D68 à 0x80104E68. Niveau : CERTAIN.

#### Scenario: Tir court

- **WHEN** dix tirs de 0,3 s de charge partent vers un adversaire immobile
- **THEN** les dix boules visent le même point

### Requirement: Vol de la boule

Une boule SHALL avancer en ligne droite à 638,1 unités par seconde et disparaître après 2,006 s, ou au contact du sol. Les limites de l'arène SHALL NOT l'arrêter.

Preuve : flux d'effet 3, 0x800429A8. Niveau : CERTAIN.

#### Scenario: Portée

- **WHEN** une boule ne touche rien
- **THEN** elle disparaît après 1280 unités, à 1 unité près

### Requirement: Impact

Une boule SHALL disparaître en touchant un adversaire et signaler le tireur, la cible, le point et la puissance. Elle MUST traverser le tireur, son camp et les combattants intouchables.

Preuve : `FUN_8004ee48` 0x8004EE48, `UpdateAttackEventTask` 0x800429A8. Niveau : CERTAIN.

#### Scenario: Coéquipier sur le trajet

- **WHEN** un coéquipier se trouve entre le tireur et l'adversaire
- **THEN** la boule le traverse et touche l'adversaire

#### Scenario: Affichage lent

- **WHEN** l'affichage tombe à 10 images par seconde
- **THEN** la boule touche encore un adversaire placé sur son trajet

### Requirement: Déviation

Une cible qui a son aura, ou qui donne un coup simple, SHALL dévier la boule. Les deux angles de la boule changent chacun au hasard, de 135° au plus, et elle continue son vol.

Preuve : 0x8004EE48. Niveau : CERTAIN.

#### Scenario: Cible avec aura

- **WHEN** une boule atteint un adversaire dont l'aura est allumée
- **THEN** l'adversaire n'est pas touché et la boule repart dans une autre direction, à la même vitesse

### Requirement: Boules qui se croisent

Deux boules SHALL se traverser sans effet, quel que soit leur camp.

Preuve : une boule n'est jamais ajoutée aux listes de collision (appels de `LinkHitboxNode`). Niveau : CERTAIN.

#### Scenario: Tirs face à face

- **WHEN** deux combattants se tirent dessus en même temps
- **THEN** les boules des deux salves continuent jusqu'à leur cible
