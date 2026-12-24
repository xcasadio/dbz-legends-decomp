# Design

## Context

Le projet généré a un écran titre, 8 arènes et bientôt les personnages. Il n'a ni code de jeu, ni commandes. Les faits du jeu sont dans `docs/CASAENGINE_BATTLE_STUDY.md` (§4.3, 4.4, 4.7 et 4.10).

Les API du moteur ont été lues dans `D:/development/repo/ce-directional` (`855a49aae`) et `D:/development/repo/ce-rebinding`, sans build ni lancement.

### Mesures du 2026-12-23

PCSX-Redux, sauvegarde en plein combat, mode forcé à 0, limites de l'arène normale, adversaire immobile. Un relevé par pas de jeu. Hauteurs positives vers le haut. Ces trajectoires servent de référence aux tests, sauf l'esquive de côté, qui a sa propre règle (décision 3).

| Cas | Départ, adversaire | Relevé |
|---|---|---|
| Avancer | (−400, 0, 0), (400, 0, 0) | 9, 9, 18, 27, 36, 37… par pas ; arrêt à x = 375, au 24e pas |
| Avancer en 3D | (−400, 600, −300), (300, 0, 300) | arrêt en (280, 0, 283) |
| Reculer | (−50, 300, 0), (50, 0, 0) | 8, 16, 24, 32, 35… ; arrêt à x = −480 |
| Avancer avec aura | (−400, 0, 0), (400, 0, 0) | 55 par pas ; ki −42 par pas |
| Reculer avec aura | (−50, 300, 0), (50, 0, 0) | 52 par pas ; arrêt à x = −435 |
| Esquive haute | (−187, 0, 0), (200, 0, 0) | 50 par pas, 15 pas, arrivée à 750 |
| Esquive basse | (−213, 600, 0), (200, 600, 0) | (−36, +36) par pas ; figée à 744 jusqu'au 15e pas |
| Esquive de côté, de près | (−60, 300, 0), (60, 300, 0) | arrivée en (407, 300, −8), à 347 de l'adversaire |
| Esquive de côté, bloquée | (−200, 300, 0), (200, 300, 0) | arrêt en (34, 300, −464) au 11e pas |
| Charge | ki 8000 | +300 par pas ; plafond 16000 |
| Épuisement | aura, ki 700 | bloqué 61 pas à 364, puis 400 |

## Goals / Non-Goals

**Goals:**

- Retrouver les vitesses, les distances et le cadrage du jeu, avec un mouvement continu.
- Poser la structure du code de jeu que les morceaux 4 à 8 étendront.
- Régler les deux points reportés par l'auteur : l'horizon courbé et le brouillard.

**Non-Goals:**

- Rejouer les flux d'animation de la console ou son avance par pas de 0,05 s.
- Écrire les plans des changements moteur manquants.

## Decisions

### 1. Une DLL de jeu, dans ce dépôt

`custom-tools/DbzLegendsGame/` contient la logique et référence `CasaEngine`. Le convertisseur la copie dans le projet généré et écrit `GameplayDllName`. Le calcul du vol est une classe sans dépendance à l'affichage, testée seule.

Alternative écartée : tout mettre dans le moteur. Les règles de DBZ Legends n'ont rien de générique.

Règle moderne : c'est la séparation habituelle entre moteur et jeu.

### 2. Des données en secondes, dans un `.typeddata`

Un document pour les 38 numéros de personnage et un pour les réglages communs (ADR-0388 du moteur). Le convertisseur les écrit avec les types de la DLL de jeu.

| Donnée | Jeu, par pas | Écrit |
|---|---|---|
| Vitesse avant, arrière | tables 0x8008302C, 0x8008307C | × 19,942, par seconde |
| Durée d'accélération | quart du maximum, en 4 pas | 0,20 s |
| Facteur de l'aura | 15 / 10 | 1,5 |
| Coût de l'aura | colonne 8 × 100 / 28 | × 19,942, par seconde |
| Esquive | 50, 15 pas | 997,1 par seconde, 0,752 s |
| Charge | 300 | 5983 par seconde |
| Épuisement | 60 pas, seuil 400 | 3,01 s, 400 |

**Pourquoi 0,20 s.** Le jeu écrit une montée par quarts, donc en 4 pas (question 8). En 0,5 s depuis l'arrêt, le combattant parcourt 295 unités, contre 283 dans le jeu, qui perd un pas de plus au départ.

**Épuisement.** Le jeu écrit 60 pas. Il en mesure 61, parce que son compteur doit descendre sous zéro. Ce pas de plus n'est pas repris.

Écart accepté : le jeu fait partir le recul 2 pas (0,10 s) après l'appui. Ce retard vient de sa lecture des commandes. Il n'est pas repris.

Règle moderne : données de jeu séparées du code, en unités de temps réel.

### 3. Le déplacement passe par le contrôleur de personnage

**`CharacterControllerComponent` ne convient pas tel quel.** Avant ce changement, son intention (`SetMoveIntent(Vector2)`) et son esquive (`RequestDash(Vector2)`) sont horizontales. Il n'a pas d'état de vol. La gravité peut être nulle et `Move(Vector3)` respecte les collisions, mais le jeu devrait gérer la vitesse et l'esquive.

**`add-character-flying-movement`, approuvé par l'auteur le 2026-12-23**, ajoute un mode de vol : intention, vitesse et accélération en trois dimensions, esquive à **direction fixe**, collisions avec glissement, normale du contact. Unreal a ce mode (« Flying »).

Ce que le jeu en fait :

- **Avancer et reculer** : intention de vol, vitesse du personnage, 0,20 s d'accélération.
- **Esquives haute et basse** : la même intention de vol, à 997,1 et dans une direction qui ne change pas. `RequestDash` n'est pas utilisé : les quatre esquives suivent ainsi un seul chemin (décidé sous le mandat, à confirmer à l'essai).
- **Esquive de côté** : une courbe, donc pas une esquive du moteur (choix de l'auteur, option B). Pendant 0,752 s, le jeu tourne l'intention à chaque pas.
- **Pas fixe** : `CharacterMotionSystem.FixedTimeStep` à 1/60 s, ordres donnés dans `BeforeStep`, affichage interpolé. C'est la pratique courante pour un déplacement avec collisions. La courbe de l'esquive n'en dépend pas.

Le jeu garde les règles : où aller, à quelle vitesse, quand s'arrêter. Avancer vise un point à 25 unités de l'adversaire.

**Esquive de côté.** Le combattant tourne autour de l'adversaire et s'en éloigne : sa direction fait un angle constant de 20° avec le cercle centré sur l'adversaire (`SideDashDegrees`). À 0°, il garderait sa distance ; plus l'angle est grand, plus il s'éloigne. L'esquive gagne toujours 750 × sin 20° = 257 unités.

| Distance de départ | Fin, dans le jeu | Fin, avec 20° | Tour autour de l'adversaire |
|---|---|---|---|
| 50 | 326 | 307 | 285° |
| 120 | 346 (mesuré : 347) | 377 | 180° |
| 400 | 516 | 657 | 77° |
| 800 | 864 | 1057 | 43° |

Les distances de 400 et 800 supposent une arène sans limite. **20° est un choix**, réglable dans les données : de près, l'esquive reste proche de celle du jeu, et depuis 120 unités elle finit derrière l'adversaire, comme lui. Avec 15°, les fins seraient 244, 314, 594 et 994.

Le code calcule le point exact de la courbe à la fin de chaque pas. Le résultat ne dépend donc pas de la cadence.

*Écarté, par décision de l'auteur du 2026-12-23 (« OK moderne »)* : viser l'adversaire avec 75 ms de retard. Cela redonnait les distances du jeu, mais ce retard vient du calcul par pas de la console, pas d'un choix de conception.

**Recul.** Un recul arrêté par une limite ne reprend qu'après un nouvel appui (confirmé par l'auteur le 2026-12-23).

Règle moderne : le moteur déplace, le jeu décide. Aucun contournement dans la DLL.

### 4. Une machine à états

Les états sont attente, avance, recul, esquive, charge et épuisement. L'aura est à part : elle peut être allumée dans plusieurs états. `FiniteStateMachine` du moteur suffit.

Chaque combattant reçoit des ordres d'une source : le joueur, ou personne pour l'adversaire. L'IA (morceau 8) sera une autre source. C'est la structure du jeu (`SelectFighterCommand` 0x80049F54).

Règle moderne : solution courante, fournie par le moteur. Le numéro des états du jeu reste en commentaire seulement.

### 5. Des actions nommées et des doubles appuis

- Un `.buttonsMapping` désigné par `PlayerInputMapping` : les actions du menu des boutons (`chase`, `distance`, `left`, `right`, `charge`, `guard`…), pour que les boutons choisis par le joueur comptent aussi pour le vol. Chaque action a une touche de clavier en second choix : flèches, puis W, A, S, D, Q, E, 1, 3, Tab et Entrée par leur place sur un clavier QWERTY (décidé sous le mandat, à confirmer à l'essai). Les deux joueurs lisent le même clavier.
- `start` pour lancer le combat.
- Quatre suites `dash-up`, `dash-back`, `dash-left`, `dash-right` : deux appuis en 0,20 s, avec `add-input-sequence-recognition`.
- Aucune mémoire des appuis : un double appui agit dès qu'il est reconnu, ou est perdu (question 10). Si enchaîner après une esquive paraît dur à l'essai, une courte tolérance sera ajoutée.

Droite et Gauche ne font rien seules, comme dans le jeu. Le côté de l'esquive est celui du regard du combattant : Droite va à +90° de la direction de l'adversaire. À l'écran, l'esquive part donc en profondeur (mesuré) : Droite va vers la caméra quand le combattant est à gauche de l'image, sa place de départ, et vers le fond quand il est à droite. Gauche fait l'inverse.

Règle moderne : aucune lecture directe de la manette dans la DLL.

### 6. Une caméra de groupe

**Aucune caméra du moteur ne cadre plusieurs cibles.** `OrbitCameraComponent` a une seule cible et ne bouge pas seule. `Follow2dCameraComponent` suit une cible, en 2D.

**`add-target-group-camera`, approuvé par l'auteur le 2026-12-23 (option A)**, cadre un groupe selon sa **taille à l'écran**, comme Cinemachine. Il ne copie pas la formule du jeu.

Réglages, repris de sa décision 2 : rayon 79, part de l'image 0,791 × 0,471, centre à 0,012 sous le milieu, décalage de 93,4 vers le haut, distance de 728 à 2850. Le champ (26,4°) et le décalage d'image (0 ; 0,4958) sont ceux de l'arène. Demi-vie de la cible : 0,05 s au départ, à régler à l'œil à l'essai (question 9).

| H, V | Distance du jeu | Nouvelle distance |
|---|---|---|
| 100, 0 | 692 | 738 |
| 400, 0 | 1142 | 1138 |
| 800, 0 | 1742 | 1946 |
| 100, 300 | 1901 | 2128 |
| 400, 768 | 3840 | 2850 |

**Écart connu et accepté par l'auteur** : 17 % en moyenne quadratique sur la distance, 48 % au pire.

**Limite passée de 3840 à 2850 le 2026-12-24**, à la demande du coordinateur, à confirmer par l'auteur. Le jeu mesure ses 3840 jusqu'à une cible qu'il abaisse sous les combattants ; notre caméra mesure jusqu'au milieu du groupe. Avec la même valeur, elle était environ 530 unités plus loin que celle du jeu quand un coup envoie un combattant à 744 unités au-dessus de l'autre. Elle passait derrière une rangée de nuages, à 3400 unités du centre, et le plus proche couvrait le bas de l'image.

Un combattant au-dessus de l'autre, places de la grille du test où un nuage à moins de 1000 unités couvre plus de 5 % de l'image : 38 % avant, 0 % après, 10 % dans le jeu. L'écart de distance, compté jusqu'au milieu des combattants, passe de 18 à 20 %. Une distance plus courte agrandit les combattants, qui restent entiers dans l'image.

Il reste des nuages proches quand les deux combattants sont en l'air. Le jeu les cache alors ; ici ils restent visibles, par choix de l'auteur (question 11).

**Couverture recalculée** le 2026-12-23, sur toutes les paires d'une grille de 125 places :

| Image | Sol utile, sur 3072 | Panneau utile, sur 3584 | Combattants, de 0 à 1 dans l'image |
|---|---|---|---|
| 4:3 | 2669 | 1886 | 0,19 à 0,73 en hauteur |
| 16:9 | 2898 | 2515 | 0,19 à 0,73 en hauteur |

Le sol et le panneau couvrent toujours l'image.

**Passage au combat.** Après START, le jeu fait par seconde : hauteur −179 jusqu'à −192, inclinaison −1,75° jusqu'à 18,28°, distance −80, angle +56,1° jusqu'à 180°. Il attend au moins 4,01 s, puis passe d'un coup au cadrage de combat (mesuré).

Décision de l'auteur du 2026-12-23 : ni ces quatre vitesses ni la coupe ne sont reprises. La caméra fait **un seul mouvement adouci de 4 s**, du plan d'ouverture au cadrage de combat (question 12). La tâche 5.3 choisira la fonction du moteur qui le fait.

Le reste du déroulement (manches, victoire) appartient au morceau 6.

Règle moderne : composant générique, réglé par des données.

### 7. Des murs invisibles pour les limites

Cinq volumes de collision fixes : quatre côtés et un plafond. Le sol a aussi son volume. Le contrôleur glisse contre eux. Le corps fait ±25 et 50 de haut (0x80101BA4). En vol, le contrôleur s'arrête à `SkinWidth` du contact. Le contrôleur rétrécit d'autant le volume testé : les faces du corps vont donc jusqu'au mur. Chaque face est reculée d'un demi-corps, 25 unités, sans autre marge, pour que l'origine du combattant s'arrête à 480 et 768. Les combattants ne se bloquent pas entre eux : leurs contacts appartiennent au morceau 4.

L'état « recul » se termine contre un mur. Une esquive se termine dès qu'elle est bloquée : contact, et presque plus de vitesse dans la direction voulue.

Les combattants ont le profil de collision `Fighter`, inscrit par la DLL : l'arène les arrête, un autre combattant non.

Alternative écartée : borner la position dans le code. Le moteur sait déjà le faire avec des collisions.

### 8. Un décor plat qui suit la caméra, et un sol dessiné en premier

**Le panneau.** Un `.staticModel` rectangulaire de 7168 unités de large, de −28 à 868 en hauteur. Un script du jeu le place à 2385 unités derrière la cible de la caméra, le tourne vers elle autour de l'axe vertical, et décale sa texture selon l'angle (`SetUvOffset`), à raison de 8 paires par tour. Il remplace le cylindre dans les 8 arènes.

Écart de hauteur avec le jeu, en lignes sur 240, calculé :

| Cadrage | Pied | Haut |
|---|---|---|
| Ouverture | 0 | 0 |
| H = 100, au sol | 1,3 | −7,7 (hors de l'image) |
| H = 400, au sol | 1,6 | −6,0 (hors de l'image) |
| Diagonale | 1,6 | −4,3 |
| H = 400, V = 768 | 2,5 | −0,7 |
| Les deux en haut | −1,7 | −0,2 |

**L'ordre de dessin.** Le panneau et le sol vont dans la couche `Background` des modèles (`render_layer`, ADR-0367 du moteur) : le sol d'abord, le panneau ensuite. Conséquences :

- Les nuages placés plus loin que le panneau restent visibles, comme dans le jeu.
- Le sol ne cache plus les pieds. En combat, le regard rase le sol sous 5 à 13° : il aurait fallu un décalage de profondeur de 40 à 320 unités, qui aurait faussé l'ordre entre combattants.
- Le décalage de `add-sprite-depth-offset` ne sert plus qu'à garder les pieds devant l'ombre.

**Alternatives écartées.**

- Agrandir le cylindre : il faudrait un rayon de plus de 4155 unités. Les montagnes seraient trop grandes et l'horizon resterait courbé.
- Un ciel panoramique : le pied des montagnes serait à l'horizon vrai, soit 26 à 61 lignes trop haut.
- Le mode vertical des sprites (`FaceCameraUpright`) : la couche `Background` et le décalage de texture n'existent que pour les modèles.

Règle moderne : un décor lointain lié à la caméra est courant dans les jeux en 2,5D. Il n'utilise que des fonctions existantes du moteur. La bande de la console, ses 8 polygones et son tri ne sont pas repris.

### 9. Un brouillard simple

Avec `add-fog-color-intensity` : brouillard linéaire de 0 à 8192, couleur moyenne du sol, intensité 8, sans atténuation par la hauteur. Le matériau du panneau coche « sans brouillard ».

Ce réglage donne `c × (1 + d / 8192)` en moyenne, à toute hauteur. Il remplace l'astuce actuelle, réglée pour la seule caméra d'ouverture. Il corrige aussi le sol trop terne des arènes 4 à 8. En combat, l'œil va de 100 à 1010 unités de haut, calculé avec les règles de la caméra.

Règle moderne : réglages courants, présents dans Godot.

### 10. Des nuages fixes dans le monde

80 `StaticSpriteComponent` en mode `FaceCamera`, échelle 5, mélange additif, aux places de la table 0x80082750. La hauteur vaut 500 moins la valeur de la table. Dans l'arène normale, le jeu ne les déplace jamais : sa répétition tous les 2000 ne sert qu'à la grande arène.

Ils sont **toujours visibles**, ouverture comprise (question 11). Le jeu les cache selon la hauteur de la cible de sa caméra ; cette règle n'est pas reprise. Aucun script ne s'en occupe.

Règle moderne : de simples images du monde.

### 11. Les images et l'ombre

- Séquences 2, 3, 4, 5, 6, 14 et 16 des 36 archives, avec le lecteur et l'écriture de `add-fighter-sprite-conversion`. Les noms d'assets disent leur rôle, prouvé. La 15 n'est pas convertie : le vol ne la montre jamais (mesuré) et son rôle est inconnu (question 14).
- **Images entières**, comme à l'attente (« OK audit » de l'auteur, 2026-12-23 ; `add-fighter-sprite-conversion`, décision 2). Preuve pour l'attente et le vol réunis : sur 3060 sprites, 201 ont des pixels dans la dernière ligne et 73 dans la dernière colonne (12 ont les deux). Ces bords, regardés un par un, sont tous des bouts de pied, de main, de queue, d'aile ou de cape. Aucun défaut, donc aucune image coupée.
- **Recul** : un seul rythme, 4 pas (0,20 s) par image, celui qui est écrit dans le flux (0x80102690). En l'air, le jeu garde le rythme plus rapide de l'animation d'avant ; ce n'est pas repris (question 13).
- **Vol à forte pente** : les trois images de la séquence 2, 0,05 s chacune, puis la dernière reste. Le jeu saute la première. Les deux dernières sont le même dessin. À juger à l'essai (question 13).
- L'aura multiplie la couleur du sprite par 2 (`SetFighterTint` 0x80047740 : 0xFF au lieu de 0x80), avec `ColorScale` ou son équivalent sur le sprite animé. La tâche 1.3 le vérifie.
- L'ombre est une entité à part, à la hauteur 0, que le script du combattant déplace.

### 12. Choix du jeu, ou calcul de la console ?

Relecture du 2026-12-23, demandée par l'auteur : chaque valeur vient-elle d'un choix de jeu, ou de la façon dont la PSX calculait ?

**Choix du jeu, gardés**

| Valeur ou comportement | Pourquoi |
|---|---|
| Vitesses par personnage, aura × 1,5, coûts, charge, seuil de 400 | réglages écrits dans des tables ou des constantes |
| Arrêt immédiat, arrêt à 25 unités devant l'adversaire et à sa hauteur | règles de déplacement explicites |
| Esquive : 0,752 s, 997 par seconde, 45° pour Bas, côtés en profondeur | constantes et angles explicites |
| Esquive avec l'aura seulement, une à la fois ; aura allumée par une esquive pendant la charge | conditions explicites |
| Limites de l'arène, positions de départ, places des nuages | données |
| Deux appuis en 0,20 s | délai court habituel ; le jeu compte 4 pas |
| Couleur × 2 avec l'aura, éclaircissement du sol au loin | choix d'image ; la façon de faire est celle du moteur |
| Dernière image de nuage qui gagne à une même place | concerne la lecture de `STG6TX.B` : elle désigne l'image que le jeu montre. Rien n'en reste dans le projet généré |

**Calcul de la console, retirés**

| Comportement | À la place |
|---|---|
| Esquive de côté visée depuis la position du pas précédent | angle de 20° (décision 3) |
| 61e pas de l'épuisement | 60 pas, soit 3,01 s |
| Demi-pas ajouté à l'accélération pour copier la distance du jeu | 4 pas, soit 0,20 s |
| Appuis gardés 5 pas | rien ; une courte tolérance si l'essai le demande |
| Nuages cachés selon la cible de l'ancienne caméra | toujours visibles |
| Quatre vitesses de caméra après START | un mouvement adouci de 4 s |
| Second rythme du recul, première image sautée de la séquence 2 | un rythme, toutes les images |
| Déjà écartés : départ du recul 2 pas après l'appui, pas refusé en entier aux limites, esquive basse figée en l'air, ki qui descend sous 400 avant d'y remonter, coupe de caméra | mouvement et durées continus |

L'auteur a tranché les cas incertains le 2026-12-23 : questions 8 à 14 de `proposal.md`. **À régler à l'essai** : souplesse de la caméra (0,05 s), tolérance sur les doubles appuis, images du recul et du vol à forte pente.

## Risks / Trade-offs

- **Plusieurs changements moteur ne sont pas prêts** → les tâches 1, 2 et 3 avancent sans eux ; les autres restent ⚠️.
- **Le ressenti peut différer** : le jeu avance par pas de 0,05 s → tests contre les trajectoires mesurées, puis essai par l'auteur.
- **Le ki n'est pas visible** avant le morceau 5 → la charge et l'épuisement se voient par la pose ; les valeurs sont testées.
- **Décor mobile** : un modèle est statique par défaut, et le moteur ne suit pas sa place. Le panneau porte donc une politique d'entité dynamique.
- **Fond et brouillard** : la couche `Background` n'a pas été vérifiée avec le brouillard → tâche 1.3.
- **Bords en 16:9** : le jeu était en 4:3. Le panneau et le sol sont assez larges par calcul (2898 unités de sol utiles au plus, sur 3072 ; 2515 de panneau, sur 3584) → la marge du sol est faible, test dédié.
- **Exigences de l'arène modifiées avant son archivage** → `openspec` refuse d'archiver ce changement tant que la spec de l'arène n'existe pas : archiver l'arène d'abord.

## Migration Plan

Rien à migrer. Le projet généré se recrée par une conversion.

## Open Questions

Voir « Questions pour l'auteur » dans `proposal.md`.
