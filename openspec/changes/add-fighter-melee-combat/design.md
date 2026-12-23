# Design

## Context

Voir `proposal.md` pour les raisons et `docs/FIGHTER_MELEE_COMBAT.md` pour les faits du jeu.

Existe déjà : `FighterArchiveLoader` lit les séquences, les délais et l'adresse des flux ; `FighterFlightAnimations` écrit les animations du vol ; `FighterFlight` et `FighterEnergy` donnent le mouvement et le ki, sans affichage, avec `FiniteStateMachine`.

API du moteur lues dans `D:/development/repo/ce-union` (`b0c683740`), sans build :

| Besoin | API |
|---|---|
| Test d'un coup | `IPhysicsWorld.ShapeSweep`, filtre par canal |
| Moment d'un son ou d'un effet | événements d'`.anim2d`, `AnimatedSpriteComponent.AnimationEventTriggered` ; avec une animation directionnelle, seule la première direction les envoie |
| Diffusion des événements du jeu | `World.GameplayEvents`, un `GameplayEventBus` |
| Pas fixe | `CharacterMotionSystem.FixedTimeStep` et `BeforeStep` |
| Données | `.typeddata` et `TypedDataSchemaRegistry` |
| Son placé dans le monde | `AudioService.PlaySoundAt` |

## Goals / Non-Goals

**Goals:**

- Une attaque décrite par des données, jouée de la même façon à 30, 60 et 144 images par seconde.
- Des règles testables sans monde, sans affichage et sans manette.
- Des contrats que B, C, D et E peuvent utiliser avant la fin de ce changement.

**Non-Goals:**

- Rejouer un flux de la console, ou reproduire ses effets de calcul.
- Un système d'attaques générique dans le moteur : ces règles sont propres au jeu.

## Decisions

### 1. Le convertisseur traduit les flux, le jeu ne les voit pas

Un lecteur C# des flux, `FighterStreamReader`, rejoint `PsxFormats`. Il rend des enregistrements typés pour les 20 opérations. Le convertisseur en tire trois choses :

| Dans le flux | Dans le projet généré |
|---|---|
| Image choisie, image suivante, délai | `.anim2d`, temps en secondes |
| Voix, poussière, image rémanente | événements d'`.anim2d` : `Voice`, `Smoke`, `Dust`, `SpeedLines`, `AfterimageStart`, `AfterimageEnd` |
| Vitesse, visée, recalage, test de coup, fin | données d'attaque |

Le convertisseur contrôle que les 36 archives désignent les mêmes flux et que chaque flux a la forme attendue. Sinon il s'arrête, comme pour les constantes du vol.

Alternative écartée : écrire les valeurs à la main dans la DLL. Elles ne seraient plus liées au disque.

Règle moderne : données d'attaque et animations séparées, comme les montages d'Unreal ou les clips d'Unity.

### 2. Une attaque est un document de données

`dbz-legends.battle-melee-settings`, version 1, commun :

- par attaque : approche (durée, vitesse), distance de frappe et de recalage, début et fin de la fenêtre de coup, nombre et intervalle des coups, portée, fin si elle touche, fin si elle rate, réaction, gardable ou non, suites ;
- par réaction : direction, vitesse, durée du mouvement, durée totale ;
- réglages : fenêtre du contre, compteur, étourdissement, verrou de cible.

`dbz-legends.fighter-melee`, version 1, une ligne par numéro de personnage : ki et apport de chaque attaque, avec et sans aura ; ki d'un tir ; nombre de tirs.

Les valeurs communes ne sont pas recopiées 38 fois. Un personnage aux coups différents demanderait un nouveau champ : aucun n'en a besoin dans le jeu.

Règle moderne : `ScriptableObject` d'Unity, `DataAsset` d'Unreal, `Resource` de Godot.

### 3. Une attaque a des phases

Approche, frappe, fin. Le temps d'une attaque part du début de la frappe, donc une approche courte ou longue ne change pas le moment du coup.

| Attaque | Coup | Fin si elle touche | Fin si elle rate |
|---|---|---|---|
| Léger | 0,00 à 0,45 s, un seul | 0,75 s | 0,75 s |
| Haut | 0,30 à 0,50 s | coup + 0,40 s | 1,10 s |
| Bas | 0,40 à 0,50 s | coup + 0,65 s | 1,10 s |
| Retrait | 0,55 à 1,05 s | coup + 0,55 s | 1,55 s |
| Rafale | 50 coups, un toutes les 0,10 s | 5,62 s | – |
| Poursuite | – | à 100 unités de l'adversaire | – |

**Recalage.** À la fin de l'approche, un adversaire à 200 unités au plus est rejoint à la distance de frappe en 0,05 s au plus, par le contrôleur du moteur, donc avec les collisions. Plus loin, l'attaque frappe dans le vide.

**Rafale en cercle.** Rayon 60, un tour en 0,80 s, d'un mouvement continu. **Rafale en avant** : à 60 unités, balancement de 60 de chaque côté en 0,40 s.

Règle moderne : phases « startup, active, recovery » des jeux de combat ; recalage comme le Motion Warping d'Unreal.

### 4. Le coup est un balayage de forme

Au pas fixe, pendant la fenêtre, un `ShapeSweep` part 25 unités derrière l'attaquant et va 45 devant, à 30 de haut, sur le canal des corps. Le lourd vers le bas balaie vers le bas. Chaque combattant ne peut être touché qu'une fois par coup.

Si la fenêtre s'ouvre ou se ferme entre deux pas, le test se fait dans le pas qui la contient : une fenêtre courte n'est jamais sautée.

Tous les coups d'un pas sont d'abord relevés, puis appliqués ensemble. L'ordre des combattants ne change donc rien.

Alternative écartée : `collision_keyframes` dans l'`.anim2d`. Le coup dépendrait du temps d'affichage de l'animation et non du pas fixe.

### 5. Une seule règle décide de l'effet

`HitResolver` reçoit une demande (`HitRequest` : attaquant, cible, attaque, position, instant) et rend un résultat (`HitResult`) : ignoré, gardé, contré ou touché, avec la réaction, l'apport et le compteur. Les projectiles de B passent par lui. Ordre des contrôles : cible qui s'échappe, à terre ou qui se relève ; contre ; garde ; effet.

`FighterMelee` tient l'attaque et la réaction en cours. Il rend un mouvement `FlightMotion`, comme `FighterFlight`. Quand une attaque ou une réaction est en cours, le vol attend. `FighterCombat` réunit vol, ki, corps à corps et santé pour un combattant.

Règle moderne : le jeu décide, le moteur déplace.

### 6. Les ordres viennent d'une source interchangeable

`IFighterOrderSource.Read(in FighterView view, float seconds)` rend des `FighterOrders`.

- `FighterOrders` contient les `FlightOrders` existants, l'aura voulue, l'attaque demandée (suites comprises), la garde tenue, le tir tenu, le lourd à contrer, l'échappée et l'appel d'un coéquipier.
- `FighterView` est en lecture seule : les deux combattants (`FighterSnapshot`), les actions permises, et l'attaque qui arrive avec le temps avant l'impact.
- Trois sources : la manette (ici), l'IA (C), et `IdleOrderSource` pour un adversaire immobile. En changer pendant le combat ne change rien d'autre.
- Les ordres portent des intentions, pas des boutons. `FighterAction` et `FighterCondition` viennent de C, complétés par l'échappée, l'appel et l'étourdissement. Le tirage entre les deux coups légers est fait par les règles, avec un générateur de hasard fourni.

**Contre de l'IA.** C donne une chance de base et fait le calcul, dans `FighterAi` (`add-fighter-ai`) : ce changement ne le refait pas. La règle ajoute 25, 35 ou 45 points, selon la difficulté, quand un joueur enchaîne un de ses deux derniers lourds. L'IA tire une fois, à l'arrivée de l'attaque.

Règle moderne : c'est la séparation « Controller » et « Pawn » d'Unreal.

### 7. Les événements passent par le bus du monde

Tous sont des `IBattleEvent`, publiés dans l'ordre où ils arrivent. Chacun porte son instant, en secondes de combat. Un combattant est désigné par sa place, 0 à 5.

| Événement | Contenu | Pour |
|---|---|---|
| `OrderRequested` | combattant, action, accepté ou non | C, essais |
| `AttackStarted`, `AttackEnded` | combattant, attaque, dans une chaîne ou non | B, C, E |
| `ShotsRequested` | combattant, charge de 0 à 1, nombre de tirs | B |
| `HitLanded` | attaquant, cible, attaque, réaction, position, compteur | B, C, E |
| `HitGuarded`, `HitCountered` | attaquant, cible, attaque, position | B, C, E |
| `GaugeContributed` | combattant, quantité, tirs compris | E |
| `ReactionStarted`, `ReactionEnded` | combattant, réaction | B, E |
| `ComboChanged` | combattant, compteur | E |
| `AssistRequested` | combattant | E |
| `FighterKnockedOut` | combattant | D, E |

E déduit le portrait des attaques et des réactions. `KiBlastHit` est écrit par B ; `SuperAttackRequested`, `SuperAttackFinished` et `GameSession` par E.

**Santé.** `FighterHealth` : 1600 au départ, `Drain` appelé par D seulement, un seul K.-O. à 0. Le HUD la lit.

**Boules.** `IHitResolver.RespondToKiBlast` rend `Hit`, `Deflect` ou `PassThrough`. `IKiBlastVolley`, écrit par B, tient la charge et la salve pendant l'action de tir.

**Ce que E et D demandent** : `IBattleFighters` offre la suspension, la cible, la source d'ordres, l'assistance, la remise à zéro des compteurs, le ki au maximum et le replacement. Aucun temps ne passe pour un combattant suspendu.

**Coéquipier.** E répond à `AssistRequested` par `IBattleFighters.Assist`. Les règles savent jouer cette attaque ; E choisit qui.

Les types vivent dans `DbzLegendsGame/Battle/Contracts/`, un fichier par type (ADR-0013).

### 8. Les sons

Les sons existent déjà : `add-battle-sound-conversion` écrit `battle-cue-01` à `battle-cue-22` et 203 voix de coups. Ce plan prouve seulement quel personnage utilise quelle banque, et écrit ce lien dans les données.

Les événements `Voice0` à `Voice5` portent le numéro de la voix dans leur nom, parce qu'un événement du moteur n'a pas d'autre contenu ; un script joue la voix du personnage. Les bruitages d'impact viennent de `HitLanded`, `HitGuarded` et `HitCountered`.

Règle moderne : fichiers audio ordinaires, joués par `AudioService`.

### 9. Choix du jeu, ou calcul de la console ?

**Gardés** : durées, distances, vitesses, coûts, apports, conditions des suites, garde, contre, invulnérabilité en se relevant, compteur, étourdissement, verrou de 3,01 s.

**Retirés** :

| Dans le jeu | Ici |
|---|---|
| Un contact par pas pendant un coup léger | un coup |
| Contacts groupés des rafales, sauts de 45° | un coup toutes les 0,10 s, mouvement continu |
| Téléportation devant l'adversaire | déplacement de 0,05 s au plus |
| Priorité au combattant calculé en premier | coups du même pas appliqués ensemble |
| Apport tronqué à chaque contact | valeur exacte |
| Portée différente selon la vue (`BU`) | même portée |
| Vitesse de chute qui augmente à chaque pas | vitesse de départ et gravité, jusqu'au sol |

## Risks / Trade-offs

- **L'équilibre change un peu** : un coup léger donné de très près valait 1,5 fois plus, une rafale en cercle aussi → les facteurs sont dans les données ; à juger à l'essai.
- **Le contre dépend du temps avant l'impact** → il est calculé depuis les données de l'attaque, et testé à trois cadences.
- **Cinq parties écrivent dans la même DLL** → contrats livrés en premier, un fichier par type.
- **Le lien entre personnage et voix est inconnu** → tâche de preuve à part ; sans elle, le combat marche sans voix.
- **Affichage et commandes attendent le moteur** → les groupes 1 à 4 avancent sans eux.

## Migration Plan

Rien à migrer. Le projet généré se recrée par une conversion.
