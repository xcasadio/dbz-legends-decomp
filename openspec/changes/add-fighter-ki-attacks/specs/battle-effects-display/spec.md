## Purpose

Montrer pendant le combat l'aura, la charge, les étincelles, la poussière et la rémanence du jeu d'origine, avec les fonctions courantes du moteur et des durées en secondes.

## ADDED Requirements

### Requirement: Forme de l'aura

L'aura allumée SHALL être visible autour du combattant, à la couleur et à la taille du personnage. Elle SHALL être couchée dans le sens du mouvement pendant un déplacement, et debout sinon.

Preuve : `UpdateFighterAura` 0x800340A8, `DriveFighterAura` 0x8004FD24. Niveau : CERTAIN.

#### Scenario: Départ en vol

- **WHEN** un combattant immobile avec aura commence à avancer
- **THEN** l'aura passe de la forme debout à la forme couchée, dans le sens du vol

### Requirement: Mouvement de l'aura

L'aura SHALL tourner à 280° par seconde et disparaître en 0,50 s. La forme couchée SHALL apparaître en 0,15 s, puis montrer derrière le combattant une traînée qui s'allonge jusqu'à la longueur de l'aura. La forme debout SHALL apparaître avec une impulsion.

Preuve : 0x800340A8, 0x800326AC, 0x80032C24, 0x80033564, 0x800338E0. Niveau : CERTAIN.

#### Scenario: Extinction

- **WHEN** le joueur éteint l'aura
- **THEN** elle pâlit et n'est plus visible après 0,50 s

### Requirement: Impulsion de l'aura

L'aura debout SHALL grandir puis revenir à sa taille au début des attaques 0x13, 0x14 et 0x23 à 0x28. La courbe MUST être la même à 30, 60 et 144 images par seconde.

Preuve : 0x800340A8. Niveau : CERTAIN.

#### Scenario: Attaque avancée

- **WHEN** un combattant avec aura commence l'attaque 0x26
- **THEN** son aura grandit, puis retrouve sa taille normale

### Requirement: Charge de ki

Pendant la charge de ki, l'aura SHALL être éteinte. La flamme de charge, à la taille du personnage, SHALL rester jusqu'à la fin de la charge, et un éclair SHALL apparaître tous les 0,10 s autour du corps.

Preuve : flux 0x1D et 0x1E, effets 4 et 7 à 11, table 0x80082ED4. Niveau : CERTAIN.

#### Scenario: Fin de charge

- **WHEN** le joueur arrête de charger
- **THEN** la flamme disparaît et aucun nouvel éclair n'apparaît

### Requirement: Lueur de la main

Une lueur additive SHALL suivre la main du combattant pendant la charge du tir et pendant la salve.

Preuve : flux 0x21, effet 19. Niveau : CERTAIN.

#### Scenario: Dernière boule

- **WHEN** la dernière boule d'une salve est partie
- **THEN** la lueur disparaît

### Requirement: Étincelles des coups

Chaque touche SHALL montrer son effet au point de contact : coup simple, coup d'une série, coup fort, coup gardé ou impact d'une boule. Le coup fort SHALL être tourné selon le côté de l'attaquant.

Preuve : `FUN_8004d32c`, `FUN_8004d694`, `FUN_8004d9f4`, `FUN_8004d574`, effets 0, 2, 12, 15 et 17. Niveau : CERTAIN.

#### Scenario: Coup gardé

- **WHEN** un coup simple touche un combattant en garde
- **THEN** l'étincelle bleue de la garde apparaît, pas celle du coup simple

### Requirement: Fumée, poussière et traits de vitesse

Un effet demandé par une animation SHALL naître à l'instant de son événement. La fumée des attaques 0x24 et 0x25 SHALL apparaître seulement quand le combattant est au sol.

Preuve : effets 5, 6, 14 et 18, flux 0x19, 0x24 et 0x25. Niveau : CERTAIN, conditions de la poussière comprises (tâche 1.1).

#### Scenario: Attaque en l'air

- **WHEN** l'attaque 0x25 part à 300 unités de haut
- **THEN** aucune fumée n'apparaît

### Requirement: Rémanence

Dans la variante de contre des attaques 0x26 à 0x28 et dans l'état 0x2A, le combattant SHALL laisser quatre images figées, une tous les 0,05 s. Chacune SHALL s'effacer en 0,25 s.

Preuve : `SpawnFighterAfterimage` 0x80026784, dessin 0x80026888. Niveau : CERTAIN.

#### Scenario: Contre

- **WHEN** un combattant lance la variante de contre de l'attaque 0x26
- **THEN** quatre images de lui restent sur son trajet, et la dernière a disparu 0,25 s après sa naissance

### Requirement: Fin des effets

Tous les effets d'un combattant SHALL disparaître quand il quitte le combat ou quand une scène commence.

Preuve : choix de conception, demandé par les parties D et E. Niveau : non applicable.

#### Scenario: Début d'une scène

- **WHEN** une scène de jauge pleine commence pendant une salve
- **THEN** il ne reste ni boule, ni aura, ni étincelle à l'image
