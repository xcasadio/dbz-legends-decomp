## Purpose

Décrit les deux équipes d'un combat VS : leur composition, le combattant que chaque joueur dirige, sa cible et le passage à un coéquipier.

## ADDED Requirements

### Requirement: Composition des équipes

Un combat SHALL opposer deux équipes de un à trois combattants. Tous les combattants présents SHALL entrer ensemble, à leur place de départ, avec 1600 de santé et 16000 de ki. Une équipe SHALL être une liste sans place vide, et un personnage ne SHALL être présent qu'une fois dans le combat.

Preuve : 0x8005CBE0, 0x800511A8, 0x80026D98, 0x80083D72, 0x80083DBA. Niveau : CERTAIN.

#### Scenario: Trois contre trois

- **WHEN** un combat commence avec six combattants
- **THEN** l'équipe 1 est en (160, 0, 0), (160, 0, −100) et (160, 0, 100), et l'équipe 2 en (−160, 0, 0), (−160, 0, 100) et (−160, 0, −100)

#### Scenario: Équipe incomplète

- **WHEN** l'équipe 1 a deux combattants
- **THEN** ils occupent les deux premières places, et la troisième n'existe pas

#### Scenario: Équipe vide

- **WHEN** une équipe n'a aucun combattant
- **THEN** le combat refuse de démarrer, avec un message qui nomme l'équipe

#### Scenario: Personnage en double

- **WHEN** le même personnage est dans les deux équipes
- **THEN** la configuration est refusée, avec un message qui nomme le personnage

### Requirement: Qui dirige chaque combattant

Un joueur SHALL diriger seulement le combattant actif de son équipe. Tous les autres combattants SHALL recevoir leurs ordres de l'IA. Trois sortes de combat SHALL exister : deux joueurs, un joueur contre l'IA, et IA contre IA.

Preuve : mode à 0x801FF100, `SelectFighterCommand` 0x80049F54. Niveau : CERTAIN.

#### Scenario: Changer de combattant

- **WHEN** le joueur 1 passe de son premier à son deuxième combattant
- **THEN** le deuxième suit la manette et le premier suit l'IA, dès la même mise à jour

### Requirement: Changer de combattant actif et de cible

Les boutons de gauche (L1, L2) SHALL agir sur l'équipe de gauche de l'écran, et ceux de droite (R1, R2) sur l'équipe de droite. Sur sa propre équipe, un joueur SHALL changer de combattant actif ; sur l'autre, il SHALL changer la cible de son combattant actif. Le bouton 1 SHALL donner le suivant, le bouton 2 le précédent, en boucle, en sautant les combattants vaincus.

Preuve : 0x80057064. Niveau : CERTAIN.

#### Scenario: Joueur 1

- **WHEN** le joueur 1 appuie sur L1 puis sur R1
- **THEN** son combattant suivant devient actif, puis ce combattant vise l'adversaire suivant

#### Scenario: Joueur 2

- **WHEN** le joueur 2 appuie sur R1 puis sur L1
- **THEN** son combattant suivant devient actif, puis ce combattant vise l'adversaire suivant

#### Scenario: Dernier combattant

- **WHEN** un joueur n'a plus qu'un combattant et demande le suivant
- **THEN** rien ne change

#### Scenario: Pendant un K.-O. ou une super attaque

- **WHEN** un joueur demande un changement pendant un K.-O. ou une super attaque
- **THEN** la demande est ignorée

### Requirement: Cible de chaque combattant

Chaque combattant SHALL garder sa propre cible, même quand il n'est plus actif. Au départ, il SHALL viser le combattant de même place. Si cette place est vide, il SHALL viser le premier adversaire présent. Contre l'IA, chaque combattant de l'équipe 2 SHALL viser celui de même place, ou le combattant actif adverse si cette place est vide ou vaincue.

Preuve : 0x800596E4, 0x80059758, 0x80055F94, 0x8005769C. Niveau : CERTAIN.

#### Scenario: Cible gardée

- **WHEN** un combattant vise le troisième adversaire, cesse d'être actif, puis le redevient
- **THEN** il vise toujours le troisième adversaire

### Requirement: Remplacement après un K.-O.

Quand un combattant actif est vaincu, le premier coéquipier restant, dans l'ordre des places, SHALL devenir actif. Tout combattant qui visait un vaincu SHALL viser le combattant actif adverse.

Preuve : 0x8005A5B0, 0x8005769C. Niveau : CERTAIN.

#### Scenario: Combattant actif vaincu

- **WHEN** le deuxième combattant de l'équipe 1, actif, est vaincu et que les deux autres restent
- **THEN** le premier devient actif, et les adversaires qui visaient le deuxième visent le premier
