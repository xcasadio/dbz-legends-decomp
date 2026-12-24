## Purpose

Jouer la super attaque que déclenche une jauge POWER BALANCE pleine, puis en appliquer le résultat au combat.

## ADDED Requirements

### Requirement: Choix de la scène

Chaque personnage SHALL jouer ses scènes à tour de rôle, dans l'ordre de sa liste. Ce tour SHALL être commun aux deux équipes et repartir à zéro à chaque combat.

Preuve : 0x80035030, table 0x80082164. Niveau : CERTAIN ; le retour à zéro est un choix (M4).

#### Scenario: Personnage 1, trois super attaques

- **WHEN** le personnage 1 lance trois super attaques dans le même combat
- **THEN** il joue les scènes 1, 2 puis 1

### Requirement: Scène du personnage 36

Le personnage 36 SHALL jouer la scène 53 si ses deux coéquipiers sont aussi des 36, la 52 si seul le premier l'est, et la 51 sinon.

Preuve : 0x80035030. Niveau : CERTAIN.

#### Scenario: Trois personnages 36

- **WHEN** une équipe de trois personnages 36 lance une super attaque
- **THEN** la scène 53 est jouée, avec 550 points de dégâts

### Requirement: Déroulement

La scène SHALL commencer et finir par un fondu au noir. Pendant la scène, les combattants, leurs jauges et leur IA ne SHALL pas agir.

Preuve : fondus de `RenderBattleScene3D` 0x800358B8 et 0x80036A64. Niveau : CERTAIN.

#### Scenario: Côté droit

- **WHEN** l'équipe 2 lance la super attaque
- **THEN** son combattant actif tient le rôle de l'attaquant et la scène est la même que pour l'équipe 1

### Requirement: Dégâts

À la fin, la cible seule SHALL perdre les points de la scène, sans descendre sous 0. Le personnage 2 SHALL enlever 5 points de plus avec la scène 1. Les dégâts SHALL être appliqués une seule fois.

Preuve : 0x80036A64, table 0x80082264. Niveau : CERTAIN.

#### Scenario: Cible affaiblie

- **WHEN** la cible a 300 points de santé et la scène en enlève 500
- **THEN** sa santé est à 0 et le K.-O. suit la scène

#### Scenario: Coéquipiers de la cible

- **WHEN** la scène montre les coéquipiers de la cible
- **THEN** leur santé ne change pas

### Requirement: État après la scène

Après la scène, le ki de chaque combattant vivant SHALL être à 16000. Les vivants SHALL être replacés de part et d'autre du centre, l'attaquant en (400, 0, 0) et la cible en (−400, 0, 0).

Preuve : 0x80036A64, table 0x800822D0. Niveau : CERTAIN.

#### Scenario: Retour au combat

- **WHEN** une scène à trois contre trois se termine sans K.-O.
- **THEN** les six combattants sont à leurs places, avec 16000 de ki

### Requirement: Passer la scène

START SHALL passer la scène une demi-seconde après son début. Les dégâts, le ki et les places SHALL être les mêmes que si elle avait été vue en entier. Aucune scène ne SHALL pouvoir être mise en pause.

Preuve : choix M2. Le jeu ne permet pas de passer la scène (0x80062B5C, CERTAIN) : écart voulu.

#### Scenario: START pendant la scène

- **WHEN** un joueur appuie sur START une seconde après le début
- **THEN** l'image passe au noir, les sons de la scène s'arrêtent et le combat reprend avec le résultat complet

### Requirement: Musique et sons

La scène SHALL jouer sa musique, ses bruitages et ses répliques. Tous SHALL s'arrêter avec elle.

Preuve : table 0x8008222C, commandes 0x2D, 0x2E, 0x2F et 0x30. Niveau : CERTAIN.

#### Scenario: Scène CH_01

- **WHEN** on joue `CH_01`
- **THEN** la séquence 0 et les répliques 1482 et 1483 sont entendues

### Requirement: Scène absente

Si la scène ne peut pas être jouée, le combat SHALL continuer : fondu au noir, résultat appliqué, avertissement dans le journal.

#### Scenario: Fichier manquant

- **WHEN** la cinématique du personnage n'existe pas dans le projet
- **THEN** la cible perd les points prévus, le combat reprend et le journal nomme la scène
