## Purpose

Faire voler un combattant de DRAGON BALL Z LEGENDS dans une arène CasaEngine, avec les vitesses, le ki, les limites et le cadrage du jeu d'origine, en temps réel et quelle que soit la fréquence de l'écran.

## ADDED Requirements

### Requirement: Valeurs de vol lues dans VS.EXE

Le convertisseur SHALL lire dans `VS.EXE` les vitesses, le coût de l'aura, l'esquive, la charge, les limites, les positions de départ et les réglages de caméra. Il SHALL les écrire en secondes et en unités par seconde, avec la cadence de 19,942 pas par seconde.

Preuve : tables 0x8008302C, 0x8008307C, 0x80083968 et 0x80083DBA ; fonctions 0x800512CC, 0x8004AD80 et 0x80027670. Niveau : CERTAIN.

#### Scenario: Personnage 1

- **WHEN** on lit les données générées pour le personnage 1
- **THEN** elles donnent 737,9 unités par seconde pour avancer, 698,0 pour reculer, et 838 de ki par seconde pour l'aura, à 0,2 % près

### Requirement: Contrôle des instructions

Avant d'utiliser une valeur portée par une instruction de `VS.EXE`, le convertisseur SHALL contrôler cette instruction.

#### Scenario: Exécutable différent

- **WHEN** une instruction attendue n'est pas à son adresse
- **THEN** le convertisseur s'arrête avec un message qui nomme la constante et l'adresse, sans écrire de projet partiel

### Requirement: Avancer vers l'adversaire

Tant que Haut est maintenu, le combattant SHALL voler vers son adversaire, en trois dimensions, et s'arrêter à 25 unités de lui. Il SHALL s'arrêter dès que Haut est relâché. Sans ordre, il SHALL rester immobile à sa hauteur, face à son adversaire.

Preuve : `DecodeCommandFlagsClear` 0x80049A24, flux 0x80102100, attente 0x80102078 ; mesuré. Niveau : CERTAIN ; nom du bouton PROBABLE.

#### Scenario: Traverser l'arène

- **WHEN** le personnage 1, sans aura, part de (−400, 0, 0) vers un adversaire immobile en (400, 0, 0)
- **THEN** il s'arrête en (375, 0, 0) après 1,2 seconde, à 0,1 seconde près

#### Scenario: Adversaire plus bas

- **WHEN** l'adversaire est au sol et le combattant à 600 unités de haut
- **THEN** le combattant descend en ligne droite vers lui

### Requirement: Reculer

Tant que Bas est maintenu, le combattant SHALL s'éloigner de son adversaire à l'horizontale, sans changer de hauteur et en lui faisant face. Il SHALL s'arrêter à la limite de l'arène. Arrêté par elle, il ne SHALL reculer de nouveau qu'après un nouvel appui.

Preuve : flux 0x801024E4 ; mesuré. Niveau : CERTAIN.

#### Scenario: Hauteur gardée

- **WHEN** le combattant recule depuis 300 unités de haut, face à un adversaire au sol
- **THEN** il reste à 300 unités de haut

#### Scenario: Bas gardé contre une limite

- **WHEN** une limite arrête le recul et que Bas reste maintenu
- **THEN** le combattant attend, et ne recule qu'après avoir relâché puis pressé Bas

### Requirement: Accélération et vitesse maximale

Le combattant SHALL atteindre sa vitesse maximale en moins de 0,3 seconde, quand il part de l'arrêt. L'aura SHALL multiplier cette vitesse par 1,5. La distance parcourue SHALL être la même à toute fréquence d'écran, à 1 % près.

Preuve : `ApplyFighterCommandState` 0x8004A638 ; mesuré : 9, 9, 18, 27, 36 puis 37 unités par pas. Niveau : CERTAIN. La durée retenue est celle des 4 pas écrits, 0,20 seconde.

#### Scenario: Départ arrêté

- **WHEN** le personnage 1 avance pendant 0,5 seconde depuis l'arrêt, sans aura
- **THEN** il a parcouru 283 unités, à 25 unités près, à 30, 60 et 144 images par seconde

### Requirement: Esquive

Avec l'aura, un double appui sur une direction SHALL lancer une esquive de 997 unités par seconde pendant 0,752 seconde, face à l'adversaire. Les deux appuis SHALL être séparés de 0,20 seconde au plus. Un double appui fait quand l'esquive est impossible SHALL être sans effet. Éteindre l'aura SHALL arrêter l'esquive.

Preuve : `MatchRepeatedFaceButton` 0x80048C20, `EnterFighterState1C` 0x8004AA9C, flux 0x80102898 ; mesuré. Niveau : CERTAIN.

#### Scenario: Sans aura

- **WHEN** le joueur appuie deux fois sur Droite, sans aura et sans Triangle
- **THEN** aucune esquive ne part

### Requirement: Direction de l'esquive

Droite et Gauche SHALL partir de côté, Haut à la verticale, Bas en arrière et vers le haut, à 45°. De côté, le combattant SHALL tourner autour de l'adversaire en s'en éloignant, avec un angle constant de 20° vers l'extérieur. La trajectoire SHALL être la même à toute fréquence d'écran.

Preuve : `UpdateFighterState1C` 0x8004AD80 ; mesuré. Niveau : CERTAIN pour les quatre directions. L'angle de 20° est un choix : la courbe du jeu vient de son calcul par pas, que l'auteur a refusé le 2026-12-23.

#### Scenario: Esquive verticale

- **WHEN** le joueur appuie deux fois sur Haut, avec l'aura, au sol
- **THEN** le combattant monte de 750 unités en 0,752 seconde, à 1 % près

#### Scenario: Esquive de côté, de près

- **WHEN** le combattant est à 120 unités d'un adversaire immobile et esquive à droite au centre de l'arène
- **THEN** il finit derrière lui, à 377 unités, à 1 % près, à 30, 60 et 144 images par seconde

#### Scenario: Esquive basse

- **WHEN** le joueur appuie deux fois sur Bas, avec l'aura, loin des limites
- **THEN** le combattant s'éloigne de 530 unités et monte de 530 unités, à 5 % près

### Requirement: Charge du ki

Tant que Triangle est maintenu sans aura ni direction, le combattant SHALL rester sur place et gagner 5983 de ki par seconde, jusqu'à 16000.

Preuve : flux 0x80102AA4 et 0x80102B10, +300 par pas ; mesuré. Niveau : CERTAIN.

#### Scenario: Remplir la réserve

- **WHEN** le ki vaut 8000 et que Triangle est maintenu
- **THEN** il atteint 16000 en 1,34 seconde, à 0,06 seconde près, puis ne monte plus

### Requirement: Aura

L'aura SHALL s'allumer quand le joueur appuie sur une direction, Haut ou Bas, avec Triangle maintenu, ou sur Triangle pendant un vol. Elle SHALL s'éteindre au prochain appui sur Triangle. Allumée, elle SHALL consommer le ki en continu, au coût du personnage, même à l'arrêt. Le sprite SHALL s'éclaircir d'un facteur 2.

Preuve : `DecodeCommandFlagsClear` 0x80049A24, `DriveFighterAura` 0x8004FD24, `SpendFighterKi` 0x8004A108, `SetFighterTint` 0x80047740 ; mesuré : 42 de ki par pas. Niveau : CERTAIN.

#### Scenario: Coût de l'aura

- **WHEN** le personnage 1 garde l'aura 2 secondes
- **THEN** il perd 1675 de ki, à 3 % près

### Requirement: Épuisement

Quand le ki passe sous 400 hors d'une attaque, l'aura SHALL s'éteindre et le combattant SHALL rester 3,01 secondes sans pouvoir agir. Son ki SHALL alors valoir 400.

Preuve : 0x8004CD84, état 0x20, flux 0x80103EA8 ; 60 pas écrits à 0x8004B12C. Niveau : CERTAIN. Le jeu en prend 61, à cause de son compteur : non repris.

#### Scenario: Ki vidé par l'aura

- **WHEN** l'aura fait passer le ki sous 400
- **THEN** les commandes n'ont plus d'effet pendant 3,01 secondes, puis le ki vaut 400 et le combattant répond

### Requirement: Limites de l'arène

Un combattant SHALL rester entre −480 et 480 en X et en Z, et entre 0 et 768 en hauteur. Il SHALL pouvoir atteindre la limite et glisser le long d'elle. Une esquive bloquée par une limite SHALL se terminer.

Preuve : `CreateFighterTask` 0x800512CC, `IntegrateBounded` 0x80054E24 ; mesuré. Niveau : CERTAIN pour les valeurs. Le glissement est un écart voulu (question 5).

#### Scenario: Recul rapide

- **WHEN** le combattant recule avec l'aura jusqu'au bord
- **THEN** il s'arrête à 480, à 1 unité près, sans jamais le dépasser

### Requirement: Images du vol

Chaque état SHALL montrer sa séquence, sous l'angle choisi par le moteur : attente 0 au sol et 1 en l'air, départ vers l'avant 3 puis 5, vol à plus de 45° de pente 2, recul 6, précédé de 4 en sortie d'esquive, de charge ou d'épuisement, esquive 5, charge 16, épuisement 14.

Preuve : flux 0x80102078, 0x801022DC, 0x8010264C, 0x80102690, 0x801028C4, 0x80102B34 et 0x80103EA8 ; images relevées dans PCSX-Redux. Niveau : CERTAIN. Deux écarts voulus : design, décision 11.

#### Scenario: Reculer au sol ou en l'air

- **WHEN** le combattant recule au sol, puis en l'air
- **THEN** il montre la séquence 6 au même rythme, 0,20 seconde par image

#### Scenario: Voler en forte pente

- **WHEN** le combattant avance à plus de 45° de pente
- **THEN** il montre toutes les images de la séquence 2, puis garde la dernière

#### Scenario: Voler à plat

- **WHEN** le combattant avance à la hauteur de son adversaire depuis plus de 0,1 seconde
- **THEN** il montre la séquence 5

### Requirement: Ombre en vol

L'ombre SHALL rester au sol, sous le combattant. Le sol ne SHALL cacher aucune partie du combattant.

Preuve : `DrawFighterShadow` 0x80047A24. Niveau : CERTAIN.

#### Scenario: Combattant en l'air

- **WHEN** le combattant est à 300 unités de haut
- **THEN** son ombre est au sol, aux mêmes X et Z que lui

### Requirement: Caméra de combat

En combat, la caméra SHALL cadrer les deux combattants selon leur taille à l'écran, avec un angle fixe de 180° et une inclinaison de 16,875°. Sa distance SHALL rester entre 728 et 2850 unités. Les deux combattants SHALL rester dans l'image, en 4:3 et en 16:9.

Preuve : angle et inclinaison lus dans `RunBattleCameraTask` 0x80027670, et mesurés. Niveau : CERTAIN. Le cadrage à l'écran est un écart voulu par l'auteur (2026-12-23).

#### Scenario: Combattants visibles et entiers

- **WHEN** les combattants vont n'importe où dans l'arène
- **THEN** la plus grande image d'un combattant tient en entier dans le cadre pour chacun des deux, en 4:3 et en 16:9

#### Scenario: Coup vers le haut

- **WHEN** un coup envoie un combattant jusqu'à 768 unités au-dessus de l'autre, qui reste au sol
- **THEN** aucun nuage à moins de 1000 unités de la caméra ne couvre plus de 5 % de l'image

#### Scenario: Décor autour des combattants

- **WHEN** les combattants vont n'importe où dans l'arène
- **THEN** le sol et le décor lointain couvrent toute la largeur de l'image, en 4:3 et en 16:9

### Requirement: Amortissement de la caméra de combat

La cible de la caméra SHALL rattraper la moitié de son retard toutes les 0,05 seconde, à toute fréquence d'écran.

Preuve : 0x80028DD8, la moitié de l'écart à chaque pas ; mesuré. Niveau : CERTAIN. Valeur de départ, que l'auteur réglera à l'essai (question 9).

#### Scenario: Départ d'un combattant

- **WHEN** un combattant s'éloigne à vitesse constante
- **THEN** la caméra suit avec le même retard à 30, 60 et 144 images par seconde, à 1 unité près

### Requirement: Passage au combat

Après START, la caméra SHALL passer du plan d'ouverture au cadrage de combat en un seul mouvement adouci de 4 secondes, sans saut d'image. Les commandes de vol SHALL être sans effet jusque-là.

Preuve : `RunBattleCameraTask` 0x80027670, 80 pas au moins (0x8002796C). Niveau : CERTAIN. Mesuré : le jeu coupe au cadrage de combat ; le mouvement unique et sans saut est un écart voulu par l'auteur (question 12).

#### Scenario: START pendant l'ouverture

- **WHEN** le joueur appuie sur START
- **THEN** la caméra rejoint l'angle de 180° et le cadrage de combat, puis le combattant répond aux commandes

### Requirement: Monde d'essai du vol

Le convertisseur SHALL écrire un monde où le joueur dirige un combattant face à un adversaire immobile, placés en (160, 0, 0) et (−160, 0, 0) dans les axes du jeu, et un second où l'adversaire est à 400 unités de haut. Chacun SHALL avoir son fichier de lancement. Le projet SHALL continuer de démarrer sur l'écran titre.

Preuve : positions, `InitSlotRecords` 0x800594B4 et 0x80083DBA. Niveau : CERTAIN.

#### Scenario: Ouvrir le monde

- **WHEN** l'auteur ouvre `fighter-flight.json` ou `fighter-flight-air.json`
- **THEN** il voit le plan d'ouverture, appuie sur START et peut voler, esquiver et charger

### Requirement: Aucune ressource du jeu dans git

Les données, images et mondes générés SHALL rester dans le dossier de sortie ignoré par git.

#### Scenario: Après une conversion

- **WHEN** on lance une conversion complète dans `projects/`
- **THEN** `git status` ne montre aucun fichier généré
