# Design

## Context

Le projet généré a un écran titre, 8 arènes et bientôt les personnages. Il n'a ni code de jeu, ni commandes. Les faits du jeu sont dans `docs/CASAENGINE_BATTLE_STUDY.md` (§4.3, 4.4, 4.7 et 4.10).

Les API du moteur ont été lues dans `D:/development/repo/ce-directional` (`855a49aae`) et `D:/development/repo/ce-rebinding`, sans build ni lancement.

### Mesures du 2026-12-23

PCSX-Redux, sauvegarde en plein combat, mode forcé à 0, limites de l'arène normale, adversaire immobile. Un relevé par pas de jeu. Hauteurs positives vers le haut. Ces trajectoires servent de référence aux tests.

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
| Durée d'accélération | quart du maximum | 0,23 s |
| Facteur de l'aura | 15 / 10 | 1,5 |
| Coût de l'aura | colonne 8 × 100 / 28 | × 19,942, par seconde |
| Esquive | 50, 15 pas | 997,1 par seconde, 0,752 s |
| Charge | 300 | 5983 par seconde |
| Épuisement | 61 pas, seuil 400 | 3,06 s, 400 |

**Pourquoi 0,23 s.** Le jeu parcourt 1 + 1 + 2 + 3 + 4 quarts en 5 pas, soit 2,25 pas de retard sur la vitesse maximale. Une accélération constante de 4,5 pas, soit 0,23 s, donne la même distance.

Écart accepté : le jeu fait partir le recul 2 pas (0,10 s) après l'appui. Ce retard vient de sa lecture des commandes. Il n'est pas repris.

Règle moderne : données de jeu séparées du code, en unités de temps réel.

### 3. Le déplacement passe par le contrôleur de personnage

**`CharacterControllerComponent` ne convient pas tel quel.** Son intention (`SetMoveIntent(Vector2)`) et son esquive (`RequestDash(Vector2)`) sont horizontales. Il n'a pas d'état de vol. La gravité peut être nulle et `Move(Vector3)` respecte les collisions, mais le jeu devrait gérer la vitesse et l'esquive.

**Manque générique, `add-character-flying-movement` :** un mode de déplacement « vol » du contrôleur.

- Une intention, une vitesse maximale et une accélération en trois dimensions, sans gravité ni accroche au sol.
- Une esquive en trois dimensions, avec vitesse et durée, dont la direction peut changer pendant le mouvement.
- Un arrêt immédiat ou freiné, au choix.
- Les mêmes collisions et le même glissement que les autres modes.
- Un état lisible par les animations.

Il servirait à tout jeu avec vol, nage ou apesanteur. Unreal a ce mode (« Flying »).

Le jeu garde les règles : où aller, à quelle vitesse, quand s'arrêter. Avancer vise un point à 25 unités de l'adversaire.

**Esquive de côté.** Le jeu calcule la direction avec la position du pas précédent. En mouvement continu, sans retard, le combattant tournerait en cercle et resterait à la même distance. Une simulation montre qu'un retard de 1,5 pas (75 ms) sur la direction redonne la trajectoire du jeu :

| Distance de départ | Fin, règle du jeu | Fin, retard de 75 ms | Fin, sans retard |
|---|---|---|---|
| 50 | 326 | 326 | 55 |
| 120 | 346 (mesuré : 347) | 346 | 122 |
| 400 | 516 | 516 | 400 |
| 800 | 864 | 864 | 800 |

Les distances de 400 et 800 supposent une arène sans limite.

Règle moderne : le moteur déplace, le jeu décide. Aucun contournement dans la DLL.

### 4. Une machine à états

Les états sont attente, avance, recul, esquive, charge et épuisement. L'aura est à part : elle peut être allumée dans plusieurs états. `FiniteStateMachine` du moteur suffit.

Chaque combattant reçoit des ordres d'une source : le joueur, ou personne pour l'adversaire. L'IA (morceau 8) sera une autre source. C'est la structure du jeu (`SelectFighterCommand` 0x80049F54).

Règle moderne : solution courante, fournie par le moteur. Le numéro des états du jeu reste en commentaire seulement.

### 5. Des actions nommées et des doubles appuis

- Un `.buttonsMapping` désigné par `PlayerInputMapping` : `MoveUp`, `MoveDown`, `MoveLeft`, `MoveRight`, `Power` (Triangle), avec une touche de clavier en second choix.
- `Start` pour lancer le combat.
- Quatre suites `DashUp`, `DashDown`, `DashLeft`, `DashRight` : deux appuis en 0,20 s, avec `add-input-sequence-recognition`.
- Le jeu garde l'appui 5 pas : il est lu avec une tolérance de 0,25 s.

Droite et Gauche ne font rien seules, comme dans le jeu. Le côté de l'esquive est celui du regard du combattant : Droite va à +90° de la direction de l'adversaire. À l'écran, l'esquive part donc en profondeur (mesuré) : Droite va vers la caméra quand le combattant est à gauche de l'image, sa place de départ, et vers le fond quand il est à droite. Gauche fait l'inverse.

Règle moderne : aucune lecture directe de la manette dans la DLL.

### 6. Une caméra de groupe

**Aucune caméra du moteur ne cadre plusieurs cibles.** `OrbitCameraComponent` a une seule cible et ne bouge pas seule. `Follow2dCameraComponent` suit une cible, en 2D.

**Manque générique, `add-target-group-camera` :** un composant qui place une caméra 3D selon un groupe d'entités.

- Une liste de cibles, modifiable en jeu.
- Une distance = base + poids horizontal × écart horizontal + poids vertical × écart vertical, avec un minimum et un maximum.
- Un décalage de la cible, proportionnel aux mêmes écarts, et un décalage de près.
- Un angle et une inclinaison fixes ou réglables.
- Un amortissement en secondes, séparé pour la cible et pour la distance.
- Une entrée en douceur depuis la pose d'une autre caméra.

Cinemachine (Unity) a une caméra de groupe de ce genre. Le détail appartient au plan du moteur.

Valeurs du jeu : base 544, poids 1,5 et 4,03, maximum 3840. L'amortissement de la cible a une demi-vie de 0,05 s. La distance n'en a pas. Le champ (26,4°) et le décalage d'image (0 ; 0,4958) sont ceux de l'arène.

**Passage au combat.** Après START, le jeu fait par seconde : hauteur −179 jusqu'à −192, inclinaison −1,75° jusqu'à 18,28°, distance −80, angle +56,1° jusqu'à 180°. Le plan reprend ces vitesses, puis laisse la caméra de groupe finir en douceur. Le jeu attend au moins 4,01 s, puis passe d'un coup au cadrage de combat (mesuré).

Le reste du déroulement (manches, victoire) appartient au morceau 6.

Règle moderne : composant générique, réglé par des données.

### 7. Des murs invisibles pour les limites

Cinq volumes de collision fixes : quatre côtés et un plafond. Le sol a aussi son volume. Le contrôleur glisse contre eux. Les volumes sont placés pour que l'origine du combattant s'arrête exactement à 480 et 768, avec un corps de ±25 et 50 de haut (0x80101BA4). Les combattants ne se bloquent pas entre eux : leurs contacts appartiennent au morceau 4.

L'état « recul » se termine contre un mur. Une esquive se termine dès qu'elle est bloquée.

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

Avec `add-fog-color-intensity` : brouillard linéaire de 0 à 8192, couleur moyenne du sol, intensité 2, sans atténuation par la hauteur. Le matériau du panneau coche « sans brouillard ».

Ce réglage donne `c × (1 + d / 8192)` en moyenne, à toute hauteur. Il remplace l'astuce actuelle, réglée pour la seule caméra d'ouverture. Il corrige aussi le sol trop terne des arènes 4 à 8. En combat, l'œil va de 100 à 1010 unités de haut, calculé avec les règles de la caméra.

Règle moderne : réglages courants, présents dans Godot.

### 10. Des nuages fixes dans le monde

80 `StaticSpriteComponent` en mode `FaceCamera`, échelle 5, mélange additif, aux places de la table 0x80082750. La hauteur vaut 500 moins la valeur de la table. Dans l'arène normale, le jeu ne les déplace jamais : sa répétition tous les 2000 ne sert qu'à la grande arène.

Un script du jeu règle leur opacité, avec un fondu de 0,25 s, selon la hauteur de la cible de la caméra (question 6).

Règle moderne : de simples images du monde. Seule la règle de visibilité vient du jeu.

### 11. Les images et l'ombre

- Séquences 2, 3, 4, 5, 6, 14, 15 et 16 des 36 archives, avec le lecteur et l'écriture de `add-fighter-sprite-conversion`. Les noms d'assets disent leur rôle, prouvé, sauf la 15 : le vol ne la montre jamais (mesuré), elle garde son numéro.
- L'aura multiplie la couleur du sprite par 2 (`SetFighterTint` 0x80047740 : 0xFF au lieu de 0x80), avec `ColorScale` ou son équivalent sur le sprite animé. La tâche 1.3 le vérifie.
- L'ombre est une entité à part, à la hauteur 0, que le script du combattant déplace.

## Risks / Trade-offs

- **Quatre changements moteur ne sont pas prêts, dont deux à créer** → les tâches 1, 2 et 3 avancent sans eux ; les autres restent ⚠️.
- **Le ressenti peut différer** : le jeu avance par pas de 0,05 s → tests contre les trajectoires mesurées, puis essai par l'auteur.
- **Le ki n'est pas visible** avant le morceau 5 → la charge et l'épuisement se voient par la pose ; les valeurs sont testées.
- **Fond et brouillard** : la couche `Background` n'a pas été vérifiée avec le brouillard → tâche 1.3.
- **Bords en 16:9** : le jeu était en 4:3. Le panneau et le sol sont assez larges par calcul (3005 unités utiles au plus, pour 3072 de sol) → la marge est faible, test dédié.
- **Exigences de l'arène modifiées avant son archivage** → `openspec` refuse d'archiver ce changement tant que la spec de l'arène n'existe pas : archiver l'arène d'abord.

## Migration Plan

Rien à migrer. Le projet généré se recrée par une conversion.

## Open Questions

Voir « Questions pour l'auteur » dans `proposal.md`.
