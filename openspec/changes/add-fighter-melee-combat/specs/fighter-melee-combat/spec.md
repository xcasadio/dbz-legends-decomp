## Purpose

Faire frapper, garder, contrer, enchaîner et subir les combattants de DRAGON BALL Z LEGENDS, avec les règles du jeu d'origine et en temps réel.

## ADDED Requirements

### Requirement: Coups légers

L'ordre de coup léger SHALL lancer l'un des deux coups, à égalité de chance. Le coup SHALL durer 0,75 s, toucher au plus une fois pendant ses 0,45 premières secondes, et atteindre un adversaire à 70 unités au plus.

Preuve : `DecodeCommandFlagsClear` 0x80049A24, flux 0x80102CB0 et 0x80102D8C, segments 0x80101D5C ; mesuré. Niveau : CERTAIN.

#### Scenario: À portée

- **WHEN** le personnage 1 donne un coup léger à 60 unités
- **THEN** l'adversaire recule une fois, le coup coûte 1200 de ki et apporte 666

#### Scenario: Hors de portée

- **WHEN** l'adversaire est à 80 unités
- **THEN** le coup ne touche pas et coûte autant de ki

### Requirement: Attaques lourdes

Les trois lourds SHALL s'approcher de l'adversaire, le rejoindre à la distance de frappe s'il est à 200 unités au plus, puis frapper : 0,30 s après pour le haut, 0,40 s pour le bas, 0,55 s pour le retrait. Plus loin, ils SHALL frapper dans le vide. Toucher un autre combattant pendant l'approche SHALL faire tituber l'attaquant.

Preuve : flux 0x80102E68, 0x801032C0 et 0x80103F90 ; mesuré depuis 150 unités. Niveau : CERTAIN.

#### Scenario: Haut, depuis 150 unités

- **WHEN** le lourd vers le haut part à 150 unités d'un adversaire immobile
- **THEN** l'adversaire est projeté entre 0,40 s et 0,50 s après l'ordre, puis monte de 640 unités à 2 % près

#### Scenario: Trop loin

- **WHEN** l'adversaire est à 400 unités
- **THEN** l'attaquant frappe dans le vide et ne le rejoint pas

### Requirement: Rafales

Pendant son coup léger, si l'adversaire titube, le combattant SHALL pouvoir lancer une des trois rafales. Elle ne SHALL pas pouvoir être gardée.

Preuve : `DecodeCommandFlags200FF` 0x800496A8 ; mesuré. Niveau : CERTAIN.

#### Scenario: Adversaire qui ne titube pas

- **WHEN** le coup léger n'a pas touché et que le joueur demande une rafale
- **THEN** aucune rafale ne part

### Requirement: Coups d'une rafale

Une rafale SHALL donner 50 coups, un toutes les 0,10 s, chacun pour un cinquantième du coût et de l'apport de l'attaque. L'adversaire SHALL monter, descendre ou reculer selon la rafale.

Preuve : flux 0x80104634, 0x801047F4 et 0x801049F0 ; mesuré. Niveau : CERTAIN pour les coûts et les déplacements ; le rythme régulier est un choix (décision M3).

#### Scenario: Rafale complète

- **WHEN** le personnage 1 donne une rafale en avant complète, sans aura
- **THEN** elle coûte 1400 de ki, apporte 3996 et éloigne l'adversaire de 400 unités à 5 % près

#### Scenario: Ki épuisé

- **WHEN** le ki passe sous 400 pendant la rafale
- **THEN** la rafale s'arrête, et l'attaquant est épuisé

### Requirement: Poursuite et chaîne

Après un lourd qui touche, le combattant qui a au moins 400 de ki SHALL pouvoir poursuivre l'adversaire avec la direction du coup. Une autre direction SHALL annuler cette chance. À l'arrivée, il SHALL pouvoir enchaîner un lourd ou une rafale ; sans demande, il SHALL redevenir libre. Un lourd SHALL aussi pouvoir être lancé pendant une rafale.

Preuve : 0x8004BB70, 0x8004B9CC, 0x8004B68C, 0x8004BD3C ; mesuré. Niveau : CERTAIN.

#### Scenario: Haut, poursuite, rafale

- **WHEN** le joueur donne un lourd vers le haut, puis Haut, puis trois fois le bouton de coup
- **THEN** il rejoint l'adversaire en l'air et commence une rafale en avant

#### Scenario: Adversaire enchaîné

- **WHEN** un combattant est poursuivi ou enchaîné
- **THEN** le seul ordre accepté est l'échappée

### Requirement: Garde

Tant que la garde est tenue, un coup léger, un lourd ou un projectile de l'adversaire visé SHALL n'avoir ni réaction ni apport à la jauge. Le combattant SHALL reculer de 20 unités en 0,10 s.

Preuve : 0x8004DFC4, 0x8004E758, flux 0x801029E4. Niveau : CERTAIN.

#### Scenario: Lourd gardé

- **WHEN** un lourd arrive sur un combattant en garde
- **THEN** il recule de 20 unités, n'est pas projeté, et l'attaquant ne peut pas poursuivre

### Requirement: Contre

Contre un lourd de l'adversaire visé, un combattant qui a au moins 400 de ki et n'est pas étourdi SHALL pouvoir contrer : direction de l'attaque puis garde, ou les deux ensemble, dans les 0,25 s avant l'impact. L'attaque SHALL être annulée, et la riposte SHALL partir aussitôt. Pour l'IA, la chance de base SHALL augmenter de 25, 35 ou 45 points, sans dépasser 100, quand un joueur enchaîne un de ses deux derniers lourds.

Preuve : 0x8004D0FC, 0x8004DE90, 0x80025F38. Niveau : CERTAIN.

#### Scenario: Contre d'un retrait au sol

- **WHEN** un combattant au sol contre le lourd en retrait
- **THEN** il riposte avec le lourd vers le haut

#### Scenario: Chance de l'IA

- **WHEN** la chance de base est 70, la difficulté est la plus haute et le joueur répète son lourd
- **THEN** la chance est 100

### Requirement: Réactions

Un coup SHALL faire tituber ou projeter sa cible selon sa sorte. Un lourd ou une rafale SHALL éteindre l'aura de la cible. Un combattant projeté SHALL être arrêté par les limites de l'arène, sans étourdissement, et SHALL faire tituber un combattant qu'il heurte.

Preuve : 0x8004DFC4, 0x8004CB24, flux 0x80103AA0, 0x80103768, 0x8010382C, 0x80104560 et 0x80103D74 ; mesuré. Niveau : CERTAIN.

#### Scenario: Retrait au sol

- **WHEN** un combattant au sol reçoit le lourd en retrait, sans rien derrière lui
- **THEN** il recule de 800 unités en 0,50 s, à 2 % près, puis se relève en 0,50 s

#### Scenario: Contre le bord

- **WHEN** la même projection rencontre le bord de l'arène
- **THEN** il s'arrête au bord jusqu'à la fin de la projection, puis se relève en 0,50 s

### Requirement: Projection vers le bas

Un combattant projeté vers le bas SHALL tomber de plus en plus vite jusqu'au sol, quelle que soit la hauteur. Au sol, il SHALL rebondir deux fois, puis rester à terre 2,06 s avant de se relever.

Preuve : flux 0x8010382C et 0x80104560 ; mesuré depuis 700 et 200 unités. Niveau : CERTAIN.

#### Scenario: Depuis 700 unités

- **WHEN** le lourd vers le bas touche un combattant à 700 unités de haut
- **THEN** il atteint le sol en 0,33 s à une image près, rebondit, puis se relève

### Requirement: Fin d'une projection

Sans étourdissement, un combattant projeté SHALL se relever en 0,50 s au sol, et redevenir libre en l'air. Pendant qu'il se relève, seule une poursuite ou une chaîne SHALL pouvoir le toucher.

Preuve : 0x8004CB24, 0x8004E758. Niveau : CERTAIN.

#### Scenario: Coup léger pendant le relevé

- **WHEN** un coup léger arrive sur un combattant qui se relève
- **THEN** il n'a aucun effet

### Requirement: Échappée

Un combattant projeté ou pris dans une rafale, avec au moins 400 de ki, SHALL pouvoir s'échapper par une esquive de 0,30 s et 300 unités, invulnérable, qui allume son aura. L'attaquant d'une rafale SHALL alors s'arrêter.

Preuve : 0x8004CB24, 0x8004CC64, 0x8004C7FC. Niveau : CERTAIN.

#### Scenario: Sortir d'une rafale

- **WHEN** la cible d'une rafale s'échappe
- **THEN** la rafale s'arrête, et l'échappée coûte 4000 de ki au personnage 1

### Requirement: Compteur et étourdissement

Une attaque lourde ou une rafale donnée dans une chaîne SHALL augmenter le compteur de 1, et la première SHALL le mettre à 2. Une rafale entière SHALL compter pour une. Chaque attaque comptée SHALL ajouter 0,60 s d'étourdissement, subi à la fin de la réaction. Le compteur SHALL s'arrêter à 99 et revenir à 0 après 1,05 s hors d'une chaîne.

Preuve : 0x8004D9F4, 0x80050A14, 0x8005A600 ; mesuré. Niveau : CERTAIN.

#### Scenario: Haut puis rafale

- **WHEN** un lourd vers le haut est suivi d'une poursuite et d'une rafale
- **THEN** le compteur est 2 pendant la rafale, puis 0 au plus 1,05 s après la chaîne, et l'adversaire reste étourdi 0,60 s

#### Scenario: Lourds sans chaîne

- **WHEN** deux lourds touchent sans poursuite entre eux
- **THEN** le compteur reste à 0

### Requirement: Coups simultanés

Deux coups qui touchent au même instant SHALL être appliqués tous les deux. Le résultat ne SHALL pas dépendre de l'ordre des combattants.

#### Scenario: Deux coups légers

- **WHEN** deux combattants se touchent au même instant
- **THEN** les deux titubent

### Requirement: Indépendance de la cadence

Les mêmes ordres, donnés aux mêmes instants avec le même tirage, SHALL produire les mêmes coups, les mêmes réactions, le même ki et le même compteur à 30, 60 et 144 images par seconde.

#### Scenario: Chaîne complète

- **WHEN** la même chaîne est jouée à 30, 60 et 144 images par seconde
- **THEN** la liste des événements est identique, et les positions finales sont égales à 1 unité près
