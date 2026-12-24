## Purpose

Décrit la liste des personnages du mode VS et le choix des deux équipes, jusqu'au départ vers le combat.

## ADDED Requirements

### Requirement: Liste des personnages

Le projet généré SHALL contenir les 38 combattants, dont 35 sélectionnables, dans l'ordre de la table du jeu et avec leur portrait. Les numéros 11, 19 et 38 ne SHALL pas être sélectionnables.

Preuve : tables 0x800206CC et 0x800206A8 de `SELECT.EXE`, table 0x80083320 de `VS.EXE`. Niveau : CERTAIN.

#### Scenario: Compte

- **WHEN** la liste générée est relue
- **THEN** elle a 38 numéros différents, dont 35 sélectionnables, et le premier est le numéro 1

### Requirement: Tous les personnages disponibles

Les 35 personnages SHALL être proposés dès la première partie, sans condition.

Preuve : demande de l'auteur du 2026-12-23. Le jeu en propose 6 à 35 selon 0x801FF002.

#### Scenario: Première partie

- **WHEN** un joueur ouvre le choix des équipes sans aucune sauvegarde
- **THEN** il peut choisir chacun des 35 personnages

### Requirement: Six places

L'écran SHALL montrer deux lignes de trois places, suivies de la case 設定終了. Une place SHALL être vide, marquée d'une croix, ou montrer le portrait d'un personnage. Chaque ligne SHALL porter sa plaque : 1P et 2P, 1P et COM, ou COM et COM selon le mode.

Preuve : `RunVsTeamSelect @ 0x80031E98`. Niveau : CERTAIN.

#### Scenario: Un joueur contre l'IA

- **WHEN** l'écran s'ouvre en mode 1P VS COM
- **THEN** la première ligne porte 1P et la seconde COM

### Requirement: Déplacement du curseur

Gauche et Droite SHALL passer d'une case à l'autre, sans boucler. Une direction tenue SHALL se répéter après 0,217 seconde, puis toutes les 0,084 seconde.

Preuve : `RunVsTeamSelect @ 0x80031E98`. Niveau : CERTAIN.

#### Scenario: Bord

- **WHEN** le curseur est sur 設定終了 et le joueur appuie sur Droite
- **THEN** le curseur ne bouge pas

#### Scenario: Répétition

- **WHEN** Bas est tenu une seconde à 30, 60 ou 144 images par seconde
- **THEN** le personnage change le même nombre de fois

### Requirement: Choix d'un personnage

Sur une place, Bas SHALL montrer le personnage suivant et Haut le précédent. La liste SHALL boucler en passant par la place vide. Un personnage déjà présent dans l'une des six places SHALL être sauté.

Preuve : `RunVsTeamSelect @ 0x80031E98`. Niveau : CERTAIN.

#### Scenario: Personnage déjà pris

- **WHEN** la place 1 montre le premier personnage de la liste et le joueur appuie sur Bas dans la place 2, vide
- **THEN** la place 2 montre le deuxième personnage

#### Scenario: Pris par l'autre joueur

- **WHEN** les deux joueurs demandent le même personnage pendant la même mise à jour
- **THEN** un seul l'obtient, et l'autre reçoit le suivant

### Requirement: Validation d'une équipe

Rond sur 設定終了 SHALL valider la ligne si elle a au moins un personnage. Rond SHALL être sans effet ailleurs, et sur une ligne vide.

Preuve : `RunVsTeamSelect @ 0x80031E98`. Niveau : CERTAIN.

#### Scenario: Équipe d'un seul personnage

- **WHEN** une ligne a un personnage et deux places vides, et le joueur valide
- **THEN** l'équipe est validée avec un seul personnage

#### Scenario: Ligne vide

- **WHEN** les trois places sont vides et le joueur valide
- **THEN** rien ne se passe

### Requirement: Deux joueurs en même temps

En mode 1P VS 2P, chaque joueur SHALL diriger seulement sa ligne, en même temps que l'autre. Croix SHALL annuler la validation de sa propre ligne. Croix SHALL quitter l'écran seulement si aucune ligne n'est validée.

Preuve : `RunVsTeamSelect @ 0x80031E98`. Niveau : CERTAIN.

#### Scenario: Mouvements indépendants

- **WHEN** le joueur 1 appuie sur Droite et le joueur 2 sur Bas au même instant
- **THEN** le curseur du joueur 1 avance, et le personnage du joueur 2 change

#### Scenario: Reprendre sa validation

- **WHEN** le joueur 2 a validé et appuie sur Croix
- **THEN** sa ligne redevient modifiable, et l'écran reste ouvert

#### Scenario: Annuler pendant que l'autre a validé

- **WHEN** seul le joueur 2 a validé et le joueur 1 appuie sur Croix
- **THEN** rien ne se passe

### Requirement: Un joueur pour les deux équipes

En modes 1P VS COM et COM VS COM, le joueur 1 SHALL remplir la première ligne, puis la seconde. Croix SHALL ramener de la seconde ligne à la première, et quitter l'écran depuis la première.

Preuve : `RunVsTeamSelect @ 0x80031E98`. Niveau : CERTAIN.

#### Scenario: Choisir l'équipe de l'IA

- **WHEN** le joueur 1 valide la première ligne en mode 1P VS COM
- **THEN** il dirige la ligne COM

#### Scenario: Revenir à sa ligne

- **WHEN** le joueur 1 appuie sur Croix dans la seconde ligne
- **THEN** le curseur revient sur 設定終了 de la première ligne

### Requirement: Clavier

Le clavier SHALL diriger le premier joueur sans manette, ou le joueur 1 si les deux ont une manette. Une touche ne SHALL jamais agir pour les deux joueurs.

Preuve : choix du projet (F9).

#### Scenario: Une manette et un clavier

- **WHEN** une seule manette est branchée en mode 1P VS 2P et une flèche du clavier est pressée
- **THEN** seule la ligne du joueur 2 réagit

### Requirement: Équipes gardées

Les places SHALL être gardées quand on quitte l'écran puis qu'on y revient, y compris après un combat, jusqu'à la fermeture du jeu.

Preuve : `RunVsTeamSelect @ 0x80031E98` pour les visites ; après un combat, choix du projet (F8).

#### Scenario: Changer de mode

- **WHEN** le joueur remplit une ligne, revient au choix du mode, puis ouvre de nouveau les équipes
- **THEN** la ligne montre les mêmes personnages, et aucune ligne n'est validée

### Requirement: Départ vers le combat

Quand les deux équipes sont validées, バトルスタート SHALL s'élargir pendant 0,368 seconde, puis les boules de cristal SHALL couvrir l'écran en 2,11 secondes. La musique SHALL s'éteindre avant le chargement. Aucune entrée ne SHALL agir pendant le départ.

Preuve : `RunVsTeamSelect @ 0x80031E98`, `FUN_8002cc04 @ 0x8002CC04`. Niveau : CERTAIN pour l'enchaînement ; l'extinction progressive est un choix du projet (F10).

#### Scenario: Départ

- **WHEN** la seconde équipe est validée à 30, 60 ou 144 images par seconde
- **THEN** le monde de combat est demandé après 2,47 secondes, à trois images près, et une seule fois

#### Scenario: Croix pendant le départ

- **WHEN** un joueur appuie sur Croix pendant l'animation
- **THEN** le départ continue
