# Design

## Context

Le vol, le ki et l'état de l'aura existent dans `DbzLegendsGame/Battle/`. Rien ne tire et rien ne s'affiche autour des combattants. La motivation est dans la proposition.

Conversions : 1 pas = 1 / 19,942 s. Un angle de 0x1000 vaut 360°. Une unité du jeu vaut une unité du monde (ADR-0004).

### Le tir dans le jeu

| Donnée | Valeur | Preuve | Niveau |
|---|---|---|---|
| Charge maximale | 40 pas = 2,006 s | `UpdateFighterState21` 0x8004BF50 | CERTAIN |
| Boules d'une salve | table × charge / 40, au moins 1 | 0x800835CB | CERTAIN |
| Cadence | 1 boule par pas = 19,942 par seconde | 0x8004BF50 | CERTAIN |
| Coût d'une boule | table × 100 / 8 | `SpendFighterKi` 0x8004A108, table 0x80083968, colonne 1 | CERTAIN |
| Vitesse | 32 par pas = 638,1 unités par seconde | flux 3, table 0x800217F0 | CERTAIN |
| Durée de vie | 40 pas = 2,006 s, soit 1280 unités | flux 3 | CERTAIN |
| Dispersion | aucune sous 10 pas de charge ; ±10 sous 20 pas ; puis ±20 en x et z, ±10 en y | flux 0x21, 0x80104D68 à 0x80104E68 | CERTAIN |
| Visée | des pieds du tireur à ceux de la cible, plus la dispersion | flux 0x21, 0x80104E38 à 0x80104E73 : opérations 0x0C, 0 et 1 (`AimAtTarget` 0x80054C10) | CERTAIN |
| Passage à travers une cible de l'autre côté de z = 0 ou x = 0 | défaut du repliement sur 16 bits, non repris | 0x800438C0 ; mesuré (tâche 5.5) | CERTAIN en z, lu seulement en x |
| Départ | décalage de la main, trois bandes de hauteur de visée, ajouté au point de la pose | 0x80042F74, table 0x80082C8A | CERTAIN |
| Contact | combattants, puis sol et décor | `UpdateAttackEventTask` 0x800429A8 | CERTAIN |
| Cible touchable, déviée ou traversée | drapeaux de la cible | `FUN_8004ee48` 0x8004EE48 | CERTAIN |
| Déviation | deux angles changés, chacun de −135° à +135° | 0x8004EE48 | CERTAIN |
| Puissance | table, colonne 1 | `AddSlotGaugeContribution` 0x8004E108, table 0x800835E4 | CERTAIN |

Exemples, par numéro de personnage :

| Numéro | Boules à pleine charge | Ki par boule | Salve complète | Puissance |
|---|---|---|---|---|
| 1 | 20 | 200 | 1,00 s, 4000 | 1 |
| 3 | 30 | 150 | 1,50 s, 4500 | 1 |
| 21 | 10 | 175 | 0,50 s, 1750 | 1 |
| 34 | 25 | 150 | 1,25 s, 3750 | 3 |

### Les effets dans le jeu

Toutes les images viennent d'`EFF_AUTO.B` : une image de 256×256 à 0xA0, une autre à 0x355C, cinq palettes au début. Chaque image dure un pas, soit 0,05 s. Le jeu choisit la suite et avance d'une image dans le même pas : plusieurs effets ne montrent donc jamais la première image de leur suite (tâche 2.4). L'échelle est de 1,125 unité par pixel (0x1000 + 0x200), sauf la flamme.

| Effet | Images | Usage | Mélange |
|---|---|---|---|
| 0 | 3 | coup simple | découpé |
| 2 | 3 | coup gardé | découpé |
| 3 | de côté : 15, puis 16 et 17 en boucle ; ailleurs : 19, puis 20, 21, 22, 21 en boucle | boule de ki, 16×16, suite choisie par vue | découpé |
| 4 | 42 à 46, puis 47, 48, 49, 49 en boucle | flamme de charge, taille par personnage (0x80082ED4) | alpha 50 % |
| 5 | 7 | fumée des attaques 0x24 et 0x25, au sol | découpé |
| 6 | 7 | fumée de l'état 0x19, aux pas 5, 6 et 9 | découpé |
| 7 à 11 | 55, 56, 56 ; 58 trois fois ; 60, 62, 64 deux fois | éclairs de charge | découpé, sauf un pixel isolé |
| 12 | 5 | coup fort, tourné vers l'attaquant | découpé |
| 14 | 6 : 24, 25, 26 puis 23 trois fois ; de côté 51, 52, 53 puis 50 | poussière du sol, suite choisie par vue | découpé |
| 15 | 7 | impact d'une boule | découpé |
| 17 | 4 | coup d'une série | découpé |
| 18 | 1, pendant 4 pas | traits de vitesse, attaques 0x26 à 0x28 | découpé |
| 19 | 101, 102, 100 en boucle | lueur de la main | additif |

Preuve : flux 0x800217F0, groupes 0x8007F8E8, suites 0x8007FC14, 0x8007FC5C et 0x8007FC70, délais 0x8007F89C. Les images ont été décodées et regardées une par une. Niveau : CERTAIN.

« Découpé » : ces palettes n'ont aucune couleur marquée semi-transparente. Les palettes 3 et 4 en ont, mais les éclairs et les traits n'utilisent que les couleurs pleines de la palette 3.

### L'aura et la rémanence dans le jeu

- **Aura** (`UpdateFighterAura` 0x800340A8, `DriveFighterAura` 0x8004FD24). Deux formes : couchée dans le sens du vol, ou debout. Texture 64×64 à 0x80081828, 10 palettes à 0x80081910, couleur par personnage à 0x800817D8. Tailles et hauteurs : 0x800811C0 et 0x800812F8 couchée, 0x8008125C et 0x80081568 debout. Mélange additif. CERTAIN.
- **Mouvement de l'aura** : 280° par seconde, apparition en 0,15 s (couchée) ou d'un coup avec une impulsion (debout), disparition en 0,50 s. Une impulsion d'échelle au début des attaques 0x13, 0x14 et 0x23 à 0x28. CERTAIN.
- **Rémanence** (`SpawnFighterAfterimage` 0x80026784, dessin 0x80026888) : une image figée par pas pendant 4 pas, 5 au plus par combattant. Gris 128, 96, 64, 32, 0. La seconde palette des 36 archives a les mêmes couleurs que la première, marquées semi-transparentes ; le mélange est additif. CERTAIN.

## Goals / Non-Goals

**Goals:**

- Retrouver les portées, les durées, les coûts et les images du jeu, pour les 38 numéros.
- Des règles de tir testables sans affichage.
- Un même résultat à 30, 60 et 144 images par seconde.

**Non-Goals:**

- Lire ou rejouer les flux de la console pendant le jeu.
- Écrire les règles des coups, de la garde ou de la jauge.
- Écrire les changements du moteur.

## Decisions

### 1. Deux documents de réglages

`FighterKiAttackTable` a une ligne par personnage : boules à pleine charge, ki par boule, puissance, trois décalages de main, taille de la flamme, couleur, tailles et hauteurs de l'aura. `KiAttackSettings` contient les valeurs communes. Les deux sont des `.typeddata`, enregistrés dans `BattleData`.

La partie A garde les autres colonnes des tables 0x80083968 et 0x800835E4. Aucune colonne n'est écrite deux fois.

Écarté : un fichier par attaque et par personnage. Il répéterait 38 fois les mêmes valeurs.

Règle moderne : données séparées du code, comme un `ScriptableObject` ou une `DataTable`.

### 2. La salve compte le temps, pas les pas

`KiBlastVolley` est une classe sans affichage. Elle reçoit le temps écoulé et l'état du bouton.

- **Charge** : tant que Carré est tenu. La charge monte de 0 à 1 en 2,006 s, puis reste à 1.
- **Salve** : au relâchement. Nombre de boules = partie entière de table × charge, au moins 1.
- **Cadence** : une boule tous les 0,0501 s. Une image longue peut en faire partir plusieurs ; chacune reçoit son heure exacte et avance du temps déjà passé.
- **Dispersion** : aucune sous 0,50 s de charge, petite sous 1,00 s, large ensuite.
- **Coût** : payé au départ de chaque boule. Le ki s'arrête à zéro et la salve continue.

La cadence est gardée parce qu'elle fixe la durée et la force d'une salve. Ce n'est pas un délai caché.

Le dernier point, la salve sans ki, est mesuré dans le jeu (tâche 1.2). Un coup reçu pendant la charge ou la salve l'annule : les boules déjà parties continuent.

Règle moderne : accumulateur de temps, solution courante pour une arme automatique.

### 3. La boule balaie sa trajectoire

`KiBlastProjectile` avance tout droit et cherche un contact sur tout le segment entre l'ancienne et la nouvelle position. Une boule rapide ne traverse donc personne, à toute cadence. Comme dans le jeu, le segment est sans épaisseur et le corps d'un combattant est une boîte de 50 unités, des pieds à la tête (0x80101BA4).

**Corrigé le 2026-12-24.** Le premier choix était `PhysicsWorld.ShapeSweep`. Le volume physique d'un combattant est centré sur ses pieds, pour le contrôleur : une boule à hauteur de main (45) passait au-dessus. De plus, les corps physiques ne suivent qu'une fois par image. `KiBlastBodyContacts` lit donc la place des corps au pas courant, comme `BattleSpace` pour les coups.

Ordre des règles au contact d'un combattant :

1. Le tireur et son camp sont ignorés.
2. Une cible intouchable est traversée.
3. Une cible avec aura, ou en coup simple, **dévie** la boule : deux angles tirés entre −135° et +135°. La boule garde sa vitesse, sa durée de vie et son camp.
4. Sinon la boule disparaît et appelle `IHitResolver.Resolve`, comme tout autre coup.

Le sol arrête la boule, sans effet ni jauge : dans le jeu, c'est le plan de hauteur 0 (nœud 0x80082DE8). Les bords de l'arène ne l'arrêtent pas. Une boule en fin de vie disparaît sans effet.

Le hasard vient d'un générateur reçu en paramètre, donc les tests sont stables.

Les boules sont réutilisées dans une réserve. À 6 combattants et 30 boules chacun, il en faut 180 au plus pour une salve de tous : la durée de vie (2,0 s) dépasse celle d'une salve (1,5 s), et une nouvelle salve demande une nouvelle charge. La réserve peut grandir si ce calcul est dépassé.

Écarté : un corps physique avec réponse de collision. La boule ne pousse rien.

Règle moderne : balayage continu et réserve d'objets, comme un projectile Unity ou Unreal.

### 4. La boule est un sprite directionnel

Le jeu a deux suites d'images, choisies selon la vue : allongée de côté, ronde ailleurs. Le moteur sait déjà choisir une animation selon l'angle horizontal (`DirectionalAnimation2d`), donc la boule est un jeu de 8 directions sur 2 animations.

Écart accepté : un tir très incliné montre la forme horizontale. Une image orientée selon la vitesse (« Stretched Billboard » dans Unity, « Velocity Aligned » dans Niagara) serait plus juste. Pour une image de 16 pixels, ce n'est pas demandé au moteur.

### 5. Trois familles d'effets

| Famille | Effets | Forme |
|---|---|---|
| Courts, déclenchés une fois | 0, 2, 5, 6, 7 à 11, 12, 14, 15, 17, 18 | `.vfx` avec un `.particle` : une particule, une planche d'images |
| Tenus, attachés au combattant | 4, 19, rémanence | `.anim2d` sur `AnimatedSpriteComponent` |
| Aura | — | `.staticModel` et script |

**Pourquoi séparer.** Un `.vfx` a une durée fixe et ne boucle pas. La flamme et la lueur durent tant que le bouton est tenu.

**Lecture.** `CutsceneDirector.PlayEffect` joue un `.vfx` hors cinématique, sur le temps du monde. C'est l'usage prévu par la documentation du moteur.

**Images.** Le convertisseur assemble chaque image, avec ses morceaux et sa rotation, dans une planche à cases égales. Les particules en mode `Alpha` attendent des couleurs prémultipliées : le convertisseur les écrit ainsi. La poussière vue de côté a aussi deux versions. Le coup fort a deux versions, gauche et droite ; le jeu choisit selon le côté de l'attaquant à l'écran.

**Place au hasard.** Coup simple : −5 à +4 en x et z, 26 à 35 vers le haut. Éclairs : un tous les 0,10 s, −20 à +19 en x et z, 1 à 70 vers le haut, dans l'ordre 7, 8, 9, 10, 11.

Règle moderne : chaque effet utilise le composant prévu pour lui.

### 6. L'aura est un modèle animé par un script

Le convertisseur écrit la forme couchée et la forme debout, avec les couleurs des sommets, et 10 matériaux additifs. `StaticModelComponent.SetMaterialOverride` choisit la couleur, `EffectDraw` règle l'opacité.

`FighterAuraView` lit l'état du combattant et règle :

- la forme : couchée dans le sens du vol pendant un déplacement, debout sinon ;
- la rotation : 280° par seconde ;
- l'apparition : 0,15 s pour la forme couchée, une impulsion pour la forme debout ; la disparition en 0,50 s ;
- la traînée de la forme couchée, qui s'allonge ;
- l'impulsion au début d'une attaque avancée.

**Impulsion.** Le jeu ajoute une vitesse d'échelle à chaque pas et lui retire 300. L'échelle suit donc une parabole. Le script calcule cette courbe selon le temps, avec les mêmes valeurs. Le résultat ne dépend pas de la cadence.

La charge de ki éteint l'aura et montre la flamme et les éclairs, comme dans le jeu.

Le petit modèle à 8 faces est la traînée de la forme couchée (tâche 1.1) : il est converti aussi.

Règle moderne : modèle, matériau additif et animation procédurale, sans exception dans le moteur.

### 7. La rémanence est un sprite figé

Une réserve de 5 sprites par combattant. Tous les 0,05 s pendant la fenêtre donnée par l'animation (4 images), un sprite libre copie l'animation, l'heure, la place et l'échelle, puis se fige. Il s'efface en 0,25 s, en additif.

Le sprite garde l'animation directionnelle, donc chaque caméra voit la bonne image. Une copie en `StaticSpriteComponent` perdrait ce choix : c'est pourquoi `add-animated-sprite-blending` est attendu.

Écart accepté : le jeu baisse la couleur en quatre paliers ; ici elle baisse de façon continue.

### 8. Ce qui n'est pas converti

- Effets 1 et 13 : aucun usage trouvé dans les flux de combat.
- Effet 16 : créé seulement par la commande 40 des scènes. La partie D le demandera au même convertisseur.

### 9. Contrats avec les autres parties

Les noms sont proposés. Le premier des deux plans exécuté crée le type.

| Sens | Contrat | Contenu |
|---|---|---|
| A → B | état `KiBlast` | A choisit l'ordre et l'état ; B gère la charge et la salve pendant cet état, puis rend la main |
| A → B | `KiBlastResponse` d'une cible | `Hit`, `Deflect` ou `PassThrough` |
| A → B | corps des combattants | volume de collision sur un canal connu |
| A → B | `HitLanded` | attaquant, cible, point, sorte (simple, série, fort), gardé ou non |
| A → B | événements d'animation | `Smoke`, `Dust`, `SpeedLines`, `AfterimageStart`, `AfterimageEnd`, `AuraPulse` |
| B → A | `IHitResolver.Resolve(HitRequest)` | tireur, cible, point, puissance. A décide garde, réaction et son |
| A → E | contribution à la jauge | A l'envoie pour tous les coups, tirs compris |
| B → C | charge de 0 à 1, boules prêtes, salve en cours | lecture seule |
| D → B | arrêt des effets | `StopAll` avant une scène ; les effets convertis sont réutilisables par leur nom |
| E → B | camp et cible | lus au départ de la boule |

**Garde contre une boule** : effet 2, aucune réaction, aucun gain de jauge (0x8004EE48). A applique cette règle.

**Santé.** Le jeu envoie la puissance à la jauge POWER BALANCE : 132 points pour une puissance de 1 (111 / 5, arrondi à 22, × 6). B ne fait que transmettre la puissance.

### 10. Choix du jeu, ou calcul de la console ?

| Valeur | Choix |
|---|---|
| Vitesse, portée, nombre, coût, puissance, dispersion, déviation | gardés : réglages du jeu |
| Cadence de tir | gardée, comptée en temps |
| Pas de ki payé en trop à la fin d'une salve | non repris |
| Collision testée une fois par pas | non reprise : balayage continu |
| Couleurs par paliers de la rémanence | non reprises : fondu continu |
| Limite de 30 rémanences en tout | non reprise : 5 par combattant suffisent |
| Tri et semi-transparence par pixel de la console | non repris : mélange alpha ou additif |

### 11. ADR

Une ADR décrira le choix des trois familles d'effets (décision 5). Son numéro sera donné au moment de l'écrire, parce que les parties A à F travaillent en parallèle.

## Risks / Trade-offs

- [Le moteur ne mélange pas encore les sprites animés] → flamme, lueur et rémanence attendent ; le reste avance.
- [Particules lissées à côté de sprites nets] → accepté au départ ; `add-particle-texture-filter` le corrigera.
- [Beaucoup de boules et d'effets en même temps] → réserve d'objets, puis mesure du temps de calcul avec 180 boules.
- [A nomme autrement les événements] → les règles de B ne dépendent que de petits types d'entrée.
- [La santé baisse peut-être ailleurs] → B envoie une puissance, pas un dégât : rien à changer ici.
