## Purpose

Donner au projet CasaEngine généré l'écran Options de DRAGON BALL Z LEGENDS et son écran de réglage des touches, avec les images, les textes et les règles du jeu d'origine.

## ADDED Requirements

### Requirement: Quatre lignes de l'écran Options

L'écran Options SHALL présenter, dans cet ordre, les lignes 音楽, 難易度, 操作設定 et 設定, avec les images et les positions de `SUB/USAGI.B` et de `SELECT.EXE`.

Preuve : `BuildOptionsScreen @ 0x8002B2DC`, `RunOptionsScreen @ 0x800315C0` ; textes lus sur l'image. Niveau : CERTAIN.

#### Scenario: Ouverture avec les défauts

- **WHEN** le joueur ouvre Options sans réglages enregistrés
- **THEN** les valeurs choisies sont ステレオ, ノーマル, 1P et セーブ

#### Scenario: Comparaison avec le jeu

- **WHEN** l'écran est affiché à la fin de son entrée
- **THEN** chaque image est à la même place que sur une capture du jeu d'origine en 320×240

### Requirement: Navigation entre les lignes

Haut et Bas SHALL changer de ligne en boucle, et SHALL se répéter quand la direction reste tenue. La ligne choisie SHALL être affichée à sa couleur normale et les autres à la moitié. L'écran SHALL accepter les manettes 1 et 2.

Preuve : `RunOptionsScreen @ 0x800315C0`, `FUN_80026208 @ 0x80026208`. Niveau : CERTAIN pour les règles et pour la cadence (étude, §1.4) ; les durées de répétition sont lues dans le code.

#### Scenario: Boucle vers le bas

- **WHEN** la ligne 設定 est choisie et le joueur appuie sur Bas
- **THEN** la ligne 音楽 est choisie

#### Scenario: Ligne retrouvée

- **WHEN** le joueur quitte Options depuis la ligne 操作設定, puis y revient pendant la même session
- **THEN** la ligne 操作設定 est choisie

### Requirement: Changement d'une valeur

Gauche et Droite SHALL changer la valeur de la ligne choisie, en boucle, avec effet immédiat. Aucun son de navigation ne SHALL être joué.

Preuve : `RunOptionsScreen @ 0x800315C0` ; `PlaySoundEffect @ 0x80025088` n'est appelé que par le test sonore. Niveau : CERTAIN.

#### Scenario: Difficulté en boucle

- **WHEN** la difficulté est ポタラ et le joueur appuie sur Droite
- **THEN** la difficulté devient ノーマル

#### Scenario: Deuxième manette absente

- **WHEN** la ligne 操作設定 est sur 1P, aucune deuxième manette n'est branchée, et le joueur appuie sur Droite
- **THEN** la ligne reste sur 1P

### Requirement: Sortie de l'écran Options

L'entrée Annuler SHALL jouer l'animation de sortie puis revenir à l'écran d'où vient le joueur. Les valeurs changées SHALL rester actives, sans être écrites sur le disque.

Preuve : `RunOptionsScreen @ 0x800315C0`, `UnwindOptionsScreen @ 0x8002BCBC`. Niveau : CERTAIN.

#### Scenario: Sortie sans enregistrer

- **WHEN** le joueur choisit スーパー puis appuie sur Annuler
- **THEN** l'écran se ferme, la difficulté active est スーパー, et le fichier de réglages n'a pas changé

### Requirement: Animations en temps

L'entrée et la sortie SHALL être décrites en secondes, à partir des pas du jeu et d'une cadence dont la source est notée. L'écran ne SHALL contenir aucune action comptée en frames.

Preuve : 32 images à l'entrée et à la sortie d'Options, 36 et 34 pour l'écran des touches, une image par balayage à 59,826 Hz (étude, §1.4). Niveau : CERTAIN.

#### Scenario: Même durée à deux cadences

- **WHEN** l'entrée est jouée à 30 puis à 60 images par seconde
- **THEN** elle dure le même temps dans les deux cas

### Requirement: Réglage des touches

L'écran des touches SHALL montrer les 11 boutons réglables du joueur choisi et l'action de chacun. Valider SHALL prendre une ligne ; valider sur une autre ligne SHALL échanger les deux actions. Quand une ligne est prise, la sélection SHALL passer à la ligne suivante et SHALL sauter la ligne prise pendant la navigation. Droite, Gauche et Start ne SHALL pas être réglables.

Preuve : `FUN_80028B38 @ 0x80028B38`, table `0x8002062C`, `PadMaskToButtonIndex @ 0x800343A4`. Niveau : CERTAIN.

#### Scenario: Échange

- **WHEN** le joueur prend la ligne Rond (近距離攻撃) puis valide sur la ligne Croix (防御)
- **THEN** Rond porte 防御, Croix porte 近距離攻撃, et les neuf autres lignes n'ont pas changé

#### Scenario: Abandon d'un échange

- **WHEN** une ligne est prise et le joueur appuie sur Annuler
- **THEN** la ligne est relâchée et redevient la ligne choisie, aucune action n'a changé, et l'écran reste ouvert

#### Scenario: Joueurs indépendants

- **WHEN** le joueur change les touches de 1P
- **THEN** les touches de 2P n'ont pas changé

#### Scenario: Menus toujours utilisables

- **WHEN** les actions de Rond et de Croix ont été échangées
- **THEN** Rond valide toujours et Croix annule toujours dans les menus

### Requirement: Retour aux touches par défaut

L'écran des touches SHALL proposer une ligne « valeurs par défaut » qui remet les 11 actions du joueur choisi à l'affectation d'origine, avec effet immédiat et sans écrire sur le disque.

Source : décision de l'auteur du 2026-12-23 (Q4). Le jeu d'origine n'a pas cette ligne.

#### Scenario: Remise aux défauts

- **WHEN** le joueur a changé les touches de 1P et de 2P, puis valide « valeurs par défaut » sur l'écran de 1P
- **THEN** les touches de 1P sont celles d'origine, et celles de 2P n'ont pas changé

### Requirement: Lecture contrôlée des fichiers du jeu

Le convertisseur SHALL lire les images dans `SUB/USAGI.B` et les constantes dans `SELECT.EXE` et `SLPS_003.55`, et SHALL s'arrêter avec un message clair si un fichier manque ou si une instruction attendue est absente.

#### Scenario: Fichier manquant

- **WHEN** `SUB/USAGI.B` est absent du dossier d'entrée
- **THEN** le convertisseur s'arrête avec un code non nul et nomme le fichier, sans projet partiel
