## Purpose

Convertir les 36 archives de personnages de DRAGON BALL Z LEGENDS en sprites animés CasaEngine, visibles sous 8 angles dans une arène, sans recopier à la main aucune valeur du jeu d'origine.

## ADDED Requirements

### Requirement: Lecture des archives de personnages

La bibliothèque `PsxFormats` SHALL lire les 36 fichiers `AT1/*.B` et `AT2/*.B` selon le format décrit dans le design, avec les tables communes de `VS.EXE`. Elle SHALL refuser un fichier incohérent avec un message qui nomme le fichier et l'entrée.

Preuve : `ActivateFighterInSlot` 0x8002749C à 0x80027520 de `VS.EXE`, format contrôlé sur les 36 fichiers. Niveau : CERTAIN.

#### Scenario: Toutes les archives du disque

- **WHEN** on lit les 36 fichiers
- **THEN** on obtient 1066 séquences, réparties comme dans le design, avec les mêmes numéros d'image dans les 5 vues

#### Scenario: Fichier tronqué

- **WHEN** une position lue dans la table tombe hors du fichier
- **THEN** la lecture échoue avec un message qui nomme le fichier et l'entrée

#### Scenario: Image de taille inattendue

- **WHEN** on demande une image de la séquence 7 de `BU.B` dont la taille ne correspond pas à son groupe
- **THEN** cette demande échoue avec un message, et les autres images du fichier restent lisibles

### Requirement: Entrées obligatoires

Le convertisseur SHALL exiger les 36 archives et `CHR_DATA/EFF_AUTO.B`, et contrôler dans `VS.EXE` les instructions qui portent les valeurs utilisées.

Preuve : table des noms 0x8008330E, échelle 0x800478CC, ombre 0x80047A24. Niveau : CERTAIN.

#### Scenario: Fichier manquant

- **WHEN** l'un de ces fichiers manque
- **THEN** le convertisseur s'arrête avec un code de sortie non nul et un message qui nomme le fichier, sans écrire de projet partiel

#### Scenario: Exécutable différent

- **WHEN** une instruction ou le flux d'attente n'est pas celui attendu
- **THEN** le convertisseur s'arrête avec un message qui nomme la valeur et son adresse, sans écrire de projet partiel

### Requirement: Images des personnages

Le convertisseur SHALL écrire pour chaque fichier une planche avec les images de ses deux animations d'attente. Chaque sprite SHALL garder les pixels et les couleurs d'origine, y compris la dernière ligne et la dernière colonne, que la console n'affichait pas. Son origine SHALL être le point du sol du personnage.

Preuve : `DrawSpriteGroup` 0x80052DB4 pour l'origine et le bord non affiché ; images regardées pour ce bord (design, décision 2). Niveau : CERTAIN.

#### Scenario: Pixels relus

- **WHEN** on relit un sprite de la planche
- **THEN** il a la taille de l'image de l'archive, chaque pixel est celui de l'archive, et la couleur 0 est transparente

#### Scenario: Bords propres

- **WHEN** on contrôle la dernière ligne et la dernière colonne de chaque image convertie
- **THEN** leurs pixels appartiennent au dessin : ni morceau d'un dessin voisin, ni trait parasite

### Requirement: Animations d'attente

Le convertisseur SHALL écrire pour chaque fichier une animation d'attente au sol et une en l'air, en boucle, avec des durées en secondes. Une durée SHALL NOT être exprimée en nombre d'images de la console.

Preuve : flux 0 à 0x80102078, test de hauteur 0x801020A0, `VSync(3)` 0x80062474. Niveau : CERTAIN pour les séquences et la cadence visée, PROBABLE pour la cadence réelle.

#### Scenario: Durées

- **WHEN** on lit les animations écrites
- **THEN** l'attente au sol a 2 images de 0,2006 s, celle en l'air 4 images de 0,1003 s, à 0,0001 s près

### Requirement: Huit angles de vue

Chaque animation SHALL être un jeu de 8 directions, tous les 45°, avec 5 vues dessinées et 3 miroirs. La vue de face SHALL être la première direction.

Preuve : choix de la vue 0x80045AF0, table 0x80082E24. Niveau : CERTAIN.

#### Scenario: Tour complet

- **WHEN** la caméra fait un tour autour d'un personnage immobile
- **THEN** on voit successivement la face, le profil, le dos et l'autre profil, comme le donne la table du jeu

#### Scenario: Changement d'angle pendant l'animation

- **WHEN** la direction change au milieu de la boucle
- **THEN** l'animation continue au même instant, sans repartir du début

### Requirement: Taille et place dans le monde

Le personnage SHALL être dessiné parallèle à l'écran, à 1,1428 unité par pixel. Le sol sous lui SHALL NOT cacher ses pieds.

Preuve : `DrawFighterSprite` 0x800477EC, échelle 0x800478CC. Niveau : CERTAIN pour la taille et l'orientation.

#### Scenario: Échelle

- **WHEN** la caméra est à 585 unités et l'image fait 240 lignes
- **THEN** un pixel de sprite couvre un pixel de l'image, à 1 % près

#### Scenario: Pieds visibles

- **WHEN** on regarde `NP.B` de profil au sol, avec la caméra d'aperçu
- **THEN** les 8 lignes de pixels sous son origine sont visibles

### Requirement: Ombre

Chaque personnage SHALL avoir une ombre ronde, noire à 50 %, large de 48 unités, posée sur le sol sous lui, même quand il est en l'air.

Preuve : `DrawFighterShadow` 0x80047A24, groupe 0x8007F7B8. Niveau : CERTAIN pour l'image, la taille et la couleur. L'inclinaison diffère du jeu (design, décision 7).

#### Scenario: Personnage en l'air

- **WHEN** le personnage est à 100 unités de haut
- **THEN** son ombre reste au sol, à la verticale du personnage

### Requirement: Duel au repos

Le convertisseur SHALL écrire un monde où deux combattants différents se font face dans une arène, posés au sol et animés au repos, aux places et avec le cadrage du début d'un combat.

Preuve : places 0x80083DBA et 0x80083DDE, distance et cible 0x8002897C à 0x80028A78, inclinaison 0x80027EC8 ; relevé dans l'émulateur. Niveau : CERTAIN.

#### Scenario: Début du duel

- **WHEN** le monde du duel commence
- **THEN** le joueur est à gauche et regarde à droite, l'adversaire est à droite et regarde à gauche, et leur taille à l'écran est celle du jeu à un pixel près, sur 240 lignes

#### Scenario: Tour de la caméra

- **WHEN** la caméra fait un tour
- **THEN** chaque combattant montre à chaque angle la même vue que dans le jeu, et ses pieds ne sont jamais coupés par le sol

### Requirement: Mondes d'aperçu

Le convertisseur SHALL écrire un monde d'aperçu par fichier, avec le personnage au sol et en l'air dans l'arène 1, filmé par une caméra qui tourne à vitesse constante en degrés par seconde. Le projet SHALL continuer de démarrer sur l'écran titre.

Preuve : aucune, c'est un choix d'aperçu et non un comportement du jeu.

#### Scenario: Ouverture dans l'éditeur

- **WHEN** l'auteur ouvre l'un des 36 mondes dans CasaEngine.Editor et lance Play
- **THEN** le personnage s'anime sous tous les angles, sans erreur de chargement
