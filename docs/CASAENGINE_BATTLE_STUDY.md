# Étude : refaire le combat de DBZ Legends dans CasaEngine

Date : 2026-12-23. Branche : `xcasadio/battle-study`. Étude seulement : aucun code. Décisions de l'auteur au §8.

> « Toute décision suit cette règle : le jeu et les features s'implémentent comme dans un moteur de jeu moderne (Unity, Unreal, Godot). On ne recrée pas le fonctionnement de la PSX ; on n'ajoute au moteur aucune exception de feature qui ne soit pas « moderne » ; on ne contourne pas les features du moteur dans la DLL gameplay (décision de l'auteur du 2026-12-22). »

## 1. L'essentiel

- **Les combattants sont des sprites 2D placés dans un monde 3D**, pas des modèles 3D. Chaque pose existe en 5 angles de vue. Les modèles 3D ne servent qu'aux scènes de super attaque (fichiers CH_BIN).
- **Le format des combattants est maintenant lisible.** Aucun lecteur n'existait. Cette étude l'a contrôlé sur les 36 archives du disque (§4.2).
- **Premier morceau recommandé : l'arène vide, filmée par la caméra d'ouverture du jeu.** Il est petit et je ne lui connais pas de manque moteur bloquant.
- **Deuxième morceau : un combattant animé dans cette arène.** Il attend trois ajouts au moteur : un sprite animé qui fait face à la caméra, le choix de l'animation selon l'angle de vue, et un décalage de profondeur pour les sprites (§6).
- **Les règles du combat sont bien connues, les déplacements aussi depuis le 2026-12-23.** Vitesses, limites et caméra de combat sont lues dans le code et confirmées dans l'émulateur (§4.3 et §4.7).

## 2. Comment lire les preuves

| Niveau | Sens |
|---|---|
| CERTAIN | Lu dans le code du jeu ou contrôlé sur les fichiers du disque |
| PROBABLE | Déduit, avec un maillon non contrôlé |
| INCONNU | Non établi : à mesurer ou à demander |

- Les adresses sont celles de VS.EXE, sauf mention contraire. Dans le fichier, position = adresse − 0x80020000 + 0x800.
- **[B]** désigne le code C# de la branche `xcasadio/remove-psxram-class`, dossier `custom-tools/DbzLegendsAnalyser/DbzLegendsRemaster/VS_EXE/`. Il se lit avec `git show xcasadio/remove-psxram-class:<chemin>`.
- **[M]** désigne le moteur, `D:\development\repo\ce-anim-writer`, commit `e7c3961b8`, dossier `CasaEngine/Framework/` sauf mention contraire.
- Je n'ai interrogé ni Ghidra ni l'émulateur. Les faits viennent du code transcrit, des documents du dépôt, et de lectures directes de VS.EXE et des archives AT.
- Le code C# transcrit sert de référence pour les règles et les valeurs, pas de modèle d'architecture.

### Cadence du combat

- **CERTAIN** : la boucle principale (`main` 0x80062134) appelle `VSync(3)` à 0x80062470. L'instruction de l'image charge bien 3 dans `a0`.
- La cadence visée est donc de 59,826 / 3 = **19,942 pas par seconde**, comme l'écran titre.
- **Mesuré le 2026-12-23** : avec deux auras allumées, 26 pas durent 77 rafraîchissements, soit 2,96 par pas. Le jeu tient sa cadence (de 2 à 4 rafraîchissements selon le pas).
- **INCONNU** : la cadence réelle avec plus d'effets à l'écran. Si un pas dure plus de trois rafraîchissements, le jeu ralentit. Le jeu mesure son temps de calcul (`g_FrameBusyHblanks`), mais personne n'a relevé cette valeur en combat.
- Les durées en secondes ci-dessous utilisent 19,942. Les données du projet CasaEngine seront en secondes, jamais en images.

## 3. Carte du combat

Un combat oppose deux équipes de 3 combattants au plus. Un seul combattant par équipe est dirigé à la fois, mais les autres restent en jeu.

| # | Système | Connaissance | Données prêtes à convertir | Morceau (§7) |
|---|---|---|---|---|
| 4.1 | Déroulement et règles | Bonne | Règles dans le code | 6 |
| 4.2 | Personnages, sprites et animations | Bonne | Format lu, lecteur à écrire | 2 |
| 4.3 | Déplacement et vol | Bonne | Tables dans VS.EXE | 3 |
| 4.4 | Commandes et enchaînements | Bonne | Règles dans le code | 3, 4 et 7 |
| 4.5 | Coups et collisions | Bonne | Flux d'animation à décoder | 4 |
| 4.6 | Boules d'énergie et effets | Moyenne | Partielle | 7 |
| 4.7 | Caméra | Bonne (arène normale) | Valeurs dans le code | 1 et 3 |
| 4.8 | Jauges et affichage | Bonne | Portraits lisibles | 5 |
| 4.9 | Adversaire dirigé par le jeu (IA) | Moyenne | Table de profils | 8 |
| 4.10 | Décors | Bonne | Lecteur présent | 1 |
| 4.11 | Sons et musique | Moyenne | Lecteur à écrire | 9 |
| 4.12 | Scènes de super attaque | Moyenne | Lecteur présent, à compléter | 10 |
| 4.13 | Passage du menu au combat et retour | Bonne | Sans objet | 6 et 11 |

Corrections apportées à la liste de départ :

- « Modèles et animations » devient deux systèmes : les sprites des combattants (4.2) et les scènes 3D de super attaque (4.12).
- La jauge centrale POWER BALANCE est une **règle** du combat, pas un simple affichage : pleine, elle déclenche la super attaque.
- Le choix du combattant actif et de sa cible fait partie des règles du combat à trois contre trois.

## 4. Fiches par système

### 4.1 Déroulement d'un combat et règles

**Rôle.** Prépare le combat, suit les équipes, la jauge centrale, les K.-O. et la fin.

**Fonctions principales.** `UpdateBattleManager` 0x80055E3C, avec quatre états : `RunBattleArm` 0x80055EE0, `RunBattleRound` 0x80055F94, `RunBattleHandback` 0x800578E0, `RunBattleIdle` 0x80057A40. Entrée en jeu : `RunFighterSubstitution` 0x80026D98 et `ActivateFighterInSlot` 0x80027340.

| Règle | Valeur | Preuve | Niveau |
|---|---|---|---|
| Équipes | Emplacements 0 à 2 contre 6 à 8 | `CreateFighterSlots` 0x800511A8 | CERTAIN |
| Lancement | Bouton START, puis plan d'ouverture d'au moins 80 pas (environ 4 s) | 0x80056358 ; [B] `BattleCamera.cs`, 0x8002796C | CERTAIN |
| Santé | 0 à 1600 | SlotRecord +2 | CERTAIN |
| Ki | 0 à 16000 | SlotRecord +4 | CERTAIN |
| POWER BALANCE | −30000 à +30000, somme des apports de chaque équipe | 0x80055FE4 à 0x80056274 | CERTAIN |
| Équipe la moins nombreuse | Ses apports sont multipliés par 5/4 à 1 contre 3, par 8/4 à 2 contre 3 et par 6/4 à 1 contre 2 | 0x80055FE4 à 0x80056274 | CERTAIN |
| Jauge pleine | Lance la scène de super attaque, puis revient à 0 | 0x800563F8 et 0x800565FC | CERTAIN |
| K.-O. | Santé à 0, disparition en 64 pas (environ 3,2 s) ; mesuré en jeu. La valeur 128 ne sert que si le combat n'est pas lancé | `EnterFighterKoState` 0x800507D0 ; 0x8005A7D8 et 0x8005A7DC ; 0x80056C64 | CERTAIN |
| Fin du combat | Une équipe entièrement éliminée | `RunBattleRound` | CERTAIN |

**Attention.** `docs/tasks/VS_EXE_REPRISE.md` est dépassé sur deux points. Le combat se lance avec START (0x800), pas R1. Le chemin `DeliverPendingHitEvent` 0x8004E758, qu'il dit mort, est le chemin réel des coups dans [B] : appelé 54 fois sur le banc d'essai du portage (plan de la branche `xcasadio/remove-psxram-class`).

**Dépend de** : 4.2, 4.5 et 4.12.

**CasaEngine.** `GameplayMode` porte les règles d'un monde ([M] `Gameplay/GameplayMode.cs:5`), exécuté par `GameplayModeRunner`. Les valeurs vont dans un document `.typeddata` (ADR-0388, `Assets/Data/TypedDataAsset.cs`). Aucun manque connu.

### 4.2 Personnages, sprites et animations

**Rôle.** Affiche les 38 personnages jouables et joue leurs animations.

**Fonctions principales.** `LoadFighterArchivesByOrdinal` 0x80026AC0, `ActivateFighterInSlot` 0x80027340, `AnimStreamOp_SelectSpriteFrame` 0x800554E8, `AnimStreamOp_AdvanceSpriteFrame` 0x8005574C, `LookupSpriteCell` 0x80045B70, choix de la vue 0x80045AF0, appliqué par 0x80055C6C, `UploadFighterTexture` 0x80047B10, `DrawFighterSprite` 0x800477EC, `DrawFighterShadow` 0x80047A24, `DrawSpriteGroup` 0x80052DB4.

**Fichiers.** `AT1/*.B` (19) et `AT2/*.B` (17). La table de VS.EXE a 38 entrées pour 36 fichiers : `VG.B` et `VGI.B` servent deux fois.

**Format d'une archive AT (CERTAIN).** Le premier mot donne la position d'une table de 16 entrées :

| Entrée | Contenu |
|---|---|
| 0 à 4 | Images compressées en LZSS, 4 bits par pixel, une table par angle de vue |
| 5 | Groupes de sprite : taille, décalage, échelle, rotation |
| 6 | Durées des images : une seule table par personnage, valable pour les 5 angles |
| 7 à 11 | Séquences, une table par angle de vue |
| 12 | Segments de coup, dans VS.EXE à 0x80101D8C (voir plus bas) |
| 13 | Table commune, dans VS.EXE à 0x801019D8 ; rôle PROBABLE : conditions de choix d'état (voir plus bas) |
| 14 | Flux d'animation, qui pilotent aussi les coups et les déplacements |
| 15 | Palette de 32 couleurs |

- Une séquence est un nombre d'images, puis trois numéros par image : groupe, image, segment de coup. Le nombre d'images est sur un octet.
- Une valeur supérieure ou égale à 0x80000000 est une adresse dans VS.EXE : beaucoup de séquences sont communes à tous les personnages. **Le convertisseur a donc besoin de VS.EXE en plus des archives.**
- Une durée `d` tient l'image pendant `d + 1` pas.

**Durées (CERTAIN).** Elles ne dépendent pas de l'angle. Le flux d'animation choisit une ligne de la table 6 en même temps que la séquence. 30 fichiers utilisent la table commune 0x80101A30 ; `GKN`, `GT`, `GX`, `PC`, `RC` et `VT` ont la leur, avec des lignes en plus.

**Séquences 8 et 9 de `BU.B` (CERTAIN).** La première version de cette étude y voyait des durées différentes selon l'angle. C'était une erreur : c'est le troisième nombre, le segment de coup, qui diffère. Il vaut [5, 5] et [6, 6] dans les vues 0 à 2, [0, 5] et [0, 6] dans les vues 3 et 4. Ce sont les deux seules séquences sur 1066. Le morceau 4 devra en tenir compte.

**Choix de l'angle** (0x80045AF0, table 0x80082E24) : secteurs de 45° centrés, 5 images et 3 en miroir, sans marge entre deux secteurs. Niveau : CERTAIN.

**Contrôle fait pour cette étude.** Un script jetable, hors dépôt, a lu les 26 premières séquences des 5 vues dans les 36 fichiers :

- 8 679 couples groupe et image distincts, aucune erreur de lecture ;
- 8 662 images ont exactement la taille annoncée ;
- 17 images (BU et DB) sont plus grandes que le groupe qui les affiche ;
- le dessin de `GKN.B` montre bien Goku, de dos (vue 0) à de face (vue 4).

**Compléments du 2026-12-23** (plan du morceau 2, lectures directes des 36 archives et des instructions de VS.EXE ; Ghidra ne répondait pas) :

- **Nombre de séquences (CERTAIN)** : de 26 à 35 par fichier, 1066 au total. Les numéros de groupe et d'image les plus hauts tombent exactement sur la dernière entrée de leurs tables, ce qui confirme le compte. Les cinq vues ont toujours les mêmes nombres d'images et les mêmes numéros d'image.
- **Les 17 images hors taille** (13 dans `BU.B`, 4 dans `DB.B`) appartiennent toutes à la séquence 7. Aucun flux décodé ne la lance : elles ne sont PROBABLEMENT jamais affichées. Deux chaînes de flux par archive n'ont pas été décodées jusqu'au bout.
- **Palette (CERTAIN)** : les couleurs 16 à 31 sont les couleurs 0 à 15 avec le bit de semi-transparence, dans les 36 fichiers. Elles servent aux images rémanentes (`SpawnFighterAfterimage` 0x80026784, palette suivante à 0x8002685C).
- **Entrée 12 (CERTAIN)** : 9 pointeurs vers des listes de segments de coup : un nombre, puis 7 valeurs de 16 bits par segment (ajout de la vitesse, position, longueur). `HitTestBoundNode` les lit à 0x80054570 et `HitTestProximityLists` à 0x800540CC. Ce ne sont pas des points d'ancrage.
- **Entrée 13** : 7 pointeurs. Le premier mène à 31 lignes de 14 octets : trois couples minimum et maximum, puis un nombre qui ressemble à un numéro d'état. La structure est CERTAINE, le rôle PROBABLE. Aucune lecture n'a été trouvée dans VS.EXE. Elle n'a pas d'effet sur les images.
- **Attente (CERTAIN)** : le flux 0, commun à tous (0x80102078), joue la séquence 0 au sol (2 images de 4 pas) et la séquence 1 en l'air (4 images de 2 pas). Le test de hauteur est à 0x801020A0.
- **Échelle (CERTAIN)** : un pixel de sprite vaut 4681/4096 = 1,1428 unité (0x800478CC).

**Reste INCONNU.** Le nom de chaque séquence, hors attente, et celui des personnages derrière les codes de fichier.

**CasaEngine.**

- Les animations se stockent en `.anim2d` ([M] `Assets/Animations/Animation2dData.cs`), avec des durées en secondes et des événements.
- **Manque 1** : `AnimatedSpriteComponent` dessine à plat, avec X, Y et un ordre en Z ; il ignore l'orientation ([M] `Scene/Entities/Components/AnimatedSpriteComponent.cs:519-567`). Seul `StaticSpriteComponent` suit la transformation complète.
- **Manque 2** : rien ne choisit une animation selon l'angle entre le personnage et la caméra.
- **Manque 4** : les pieds d'un sprite face à la caméra passent sous le sol, qui les cache. Le jeu n'a pas ce problème, car la console n'a pas de test de profondeur. Il faut un décalage de profondeur propre au sprite (§6).

### 4.3 Déplacement et vol

**Rôle.** Déplace le combattant dans l'arène, au sol et en l'air, toujours par rapport à son adversaire.

**Fonctions principales.** `UpdateFighter` 0x80050AE4, `ApplyFighterCommandState` 0x8004A638, et les opérations de flux `IntegrateBounded` 0x80054E24, `AimAtTarget` 0x80054C10, `ApplyVectorAlongAngles` 0x80054990.

| Fait | Preuve | Niveau |
|---|---|---|
| Arène normale : X et Z de −480 à 480, hauteur de 0 à 768 | `CreateFighterTask` 0x800512CC | CERTAIN |
| Grande arène (mode 1) : X et Z de −20000 à 20000, hauteur de 0 à 3000 | Même fonction | CERTAIN |
| La limite de hauteur ne s'applique que dans l'état 0 | 0x80050B38 | CERTAIN |
| Un état « aura » (bit 0x40000) éclaircit le sprite et consomme du ki en continu | `DriveFighterAura` 0x8004FD24, `SetFighterTint` 0x80047740 | CERTAIN |
| Effet de cet état sur la vitesse | × 15 / 10, `ApplyFighterCommandState` 0x8004A638 ; mesuré : 55 au lieu de 37 | CERTAIN |
| Haut maintenu donne l'état 2, bas maintenu l'état 10 ; ce sont deux déplacements, avec une vitesse maximale par personnage | `DecodeCommandFlagsClear` 0x80049A24 ; tables 0x8008302C et 0x8008307C | CERTAIN |
| L'état 2 avance vers l'adversaire, l'état 10 recule | Flux 0x80102100 et 0x801024E4 ; mesuré | CERTAIN |
| L'état 0x1C est une esquive rapide | `EnterFighterState1C` 0x8004AA9C, `UpdateFighterState1C` 0x8004AD80, flux 0x80102898 ; mesuré | CERTAIN |
| L'état 0x1D charge le ki sur place, puis passe en 0x1E | Flux 0x80102AA4 et 0x80102B10 ; mesuré | CERTAIN |
| Positions de départ : (160, 0, 0) contre (−160, 0, 0) ; santé 1600, ki 16000 | `InitSlotRecords` 0x800594B4, données 0x80083D72 et 0x80083DBA | CERTAIN |

**Complément du 2026-12-23.** « Mesuré » veut dire : relevé pas par pas dans PCSX-Redux, avec le personnage 1, dans l'arène normale (mode 0) et face à un adversaire immobile. Un pas dure 1 / 19,942 s. Toutes les mesures sont égales aux valeurs du code.

- **Avancer (état 2)** : en trois dimensions, vers un point situé à 25 unités de l'adversaire. Le combattant s'y arrête net. Aucune gravité : il reste en l'air.
- **Reculer (état 10)** : à l'horizontale, dos à la direction. Il s'arrête à la limite X ou Z. L'ordre part 2 pas plus tard que pour avancer.
- **Vitesses maximales** : tables 0x8008302C (avancer) et 0x8008307C (reculer), un mot de 16 bits par numéro de personnage. Avancer va de 31 à 40 unités par pas (618 à 798 par seconde), reculer de 30 à 37 (598 à 738). Personnage 1 : 37 et 35, soit 738 et 698 par seconde.
- **Accélération** : un quart du maximum par pas. Mesuré : 9, 9, 18, 27, 36, 37. L'arrêt est immédiat.
- **Esquive (état 0x1C)** : 50 unités par pas (997 par seconde) pendant 15 pas (0,752 s), sans accélération, en restant face à l'adversaire.
  - Gauche et droite : de côté. La direction suit l'adversaire avec un pas de retard, donc l'esquive s'éloigne : partie de 120 unités, elle finit à 347.
  - Haut : verticale. Bas : en arrière **et vers le haut**, à 45° (0xFA00), et non vers le bas.
  - Une limite arrête l'esquive de côté. Pour l'esquive basse, le combattant reste figé jusqu'à la fin des 15 pas.
- **Charge** : +300 par pas (5983 par seconde), au plus 16000. Elle coupe l'aura.
- **Aura** : coût par pas = colonne 8 de la table 0x80083968 × 100 / 28 (`SpendFighterKi` 0x8004A108). Personnage 1 : 42 par pas, soit 838 par seconde, même immobile.
- **Épuisement (état 0x20)** : quand le ki passe sous 400, l'aura se coupe et le combattant reste bloqué 61 pas (3,06 s). Son ki remonte alors à 400.
- **Limites** : si un seul axe sort de l'arène, tout le pas est refusé (`IntegrateBounded` 0x80054E24). Mesuré : un recul avec aura s'arrête à 435 au lieu de 480.
- **Images** : avancer montre la séquence 3 pendant 2 pas, puis la 5 ; au-delà de 45° de pente, la 2. Reculer : 6, à 4 pas par image depuis le sol et 2 en l'air ; la 4 ne vient avant que si l'état précédent dépasse 0x11 (0x80102624, 0x80102638). Esquive : 5. Charge : image 0 de la 16 pendant 1 pas, puis ses images 1 et 2. Épuisement : 14. La séquence 15 n'est jamais montrée : un saut toujours pris (0x80102AC0) évite ses commandes. CERTAIN, relevé image par image dans PCSX-Redux.
- **Contact** : le flux de l'état 2 a une branche qui tourne autour de l'adversaire pendant 80 pas (0x80102488). Elle ne s'est jamais produite face à un adversaire immobile. Elle relève des coups (morceau 4).

**Dépend de** : 4.2 et 4.4.

**CasaEngine.** `CharacterControllerComponent` ne convient pas tel quel à un vol libre (lu le 2026-12-23, `855a49aae`). L'intention de déplacement et l'esquive sont horizontales (`SetMoveIntent(Vector2)`, `RequestDash(Vector2)`), et il n'a pas d'état de vol. La gravité peut être nulle, et `Move(Vector3)` passe bien par les collisions, mais le jeu devrait alors gérer lui-même vitesse, accélération et esquive. **Manque 4** : un mode de vol (§6).

### 4.4 Commandes et enchaînements

**Rôle.** Transforme les appuis en ordres. Le jeu garde un historique de 20 pas (environ 1 s).

**Fonctions principales.** `ReadFighterPadCommand` 0x80049E30, `DecodeCommandFlagsClear` 0x80049A24, `DecodeCommandFlags200FF` 0x800496A8, `DecodeCommandFlags7F00` 0x80049534, reconnaissances 0x80047CF8 à 0x80048C20.

| Entrée | Ordre | Sens |
|---|---|---|
| Haut maintenu, bas maintenu | 2, 10 | Déplacements (4.3) |
| Triangle maintenu, aura coupée | 0x1D | Charge du ki : +300 par pas |
| Même direction deux fois, avec l'aura | 0x1C | Esquive (4.3) ; 4 pas au plus entre les appuis (0,20 s), `MatchRepeatedFaceButton` 0x80048C20 |
| Triangle maintenu + direction, rond ou carré ; ou Triangle pendant un vol | – | Allume l'aura |
| Triangle, aura allumée | – | Éteint l'aura |
| Rond | 0x13 ou 0x14, tirés au hasard | Coup, à nommer |
| Croix maintenue | 0x17 | Garde (PROBABLE) |
| Carré | 0x21 | Attaque chargée ou tir (à nommer) |
| Haut puis Rond, bas puis Rond, 2 pas d'écart au plus | 0x26, 0x27 | Attaques avancées |
| À l'opposé de l'adversaire, puis vers lui 3 pas au plus après, puis Rond 3 pas au plus après | 0x28 | Attaque avancée |
| Vers l'adversaire deux fois puis Rond, tour horaire, tour antihoraire | 0x25, 0x23, 0x24 | Suites possibles pendant un enchaînement |
| L1 et L2 | – | Change de combattant actif ; change de cible pour le joueur 2 (0x80057064) |
| R1 et R2 | – | Change de cible ; change de combattant actif pour le joueur 2 (0x80057064) |

- Le lien entre bits et ordres est CERTAIN.
- Le nom des boutons est PROBABLE. Il suit la disposition standard de la manette PSX, que START (0x800) confirme. Les commentaires de [B] parlent de « boutons de face » pour les bits 0x1000 à 0x8000 : dans cette disposition, ce sont les directions.
- Le joueur peut changer ses boutons : les tables sont à 0x801FF020 et 0x801FF03C.
- Corrigé le 2026-12-23, après relecture des fonctions dans Ghidra. L'historique range le pas courant en premier.
  - 0x26 et 0x27 ne sont pas des doubles appuis : Rond au pas courant (0x20), et haut (0x1000) ou bas (0x4000) dans les 3 derniers pas, pas courant compris (0x80047FB8, 0x8004808C). CERTAIN pour les bits.
  - 0x28 (0x80047E18) finit par la direction que 0x25 (0x80048160) demande deux fois, et commence par l'opposée. CERTAIN pour l'ordre.
  - Le sens « vers l'adversaire » reste PROBABLE. Il dépend du bit 0x40000000 de l'état du combattant, dont le sens n'est pas établi.
- Le coût en ki de chaque attaque est dans la table 0x80083968, 40 lignes de 12 octets (CERTAIN).

**CasaEngine.** Les actions passent par `.buttonsMapping` et `PlayerInput`. **Manque 3** : `InputMapping` ne connaît que l'état courant et le précédent ([M] `Input/InputMapping.cs:12-13`). Je n'ai trouvé aucune reconnaissance de double appui, de suite ou de rotation.

### 4.5 Coups et collisions

**Rôle.** Décide si un coup touche, puis applique dégâts, réaction et apport à la jauge.

**Fonctions principales.** `StepAnimStream` 0x800539D0, `HitTestBoundNode` 0x800544F4, `HitTestProximityLists` 0x8005404C, essai de collision 0x800438C0, `DeliverPendingHitEvent` 0x8004E758, `DispatchFighterReactionState` 0x8004CEA0, `AddSlotGaugeContribution` 0x8004E108.

- **CERTAIN** : l'animation porte le moment du coup. Un flux est une liste d'actions datées : changer d'image, avancer, tester un coup, jouer un son, créer un projectile.
- **CERTAIN** : 20 opérations existent, toutes transcrites dans [B] `AnimStreamOps.cs`.
- **CERTAIN** : le corps d'un combattant est une boîte de ±25 en X et Z, et de 50 en hauteur (0x80101BA4). Un coup est un segment testé contre ce volume.
- **CERTAIN** : le compteur d'enchaînement va de 0 à 99 et retombe à zéro 21 pas (environ 1,05 s) après la fin de l'enchaînement (`UpdateFighterComboTimer` 0x80050A14).
- **À faire** : lister, pour chaque attaque, ses dégâts, sa portée et sa réaction.

**CasaEngine.** `IPhysicsWorld.ShapeSweep` fait le test, avec filtre par canal ([M] `Application/Components/Physics/IPhysicsWorld.cs:52-62`). Les événements d'`.anim2d` donnent le moment du coup, et `collision_keyframes` peut porter les volumes. Aucun manque connu.

### 4.6 Boules d'énergie et effets

**Rôle.** Projectiles, étincelles de coup, aura de ki et images rémanentes.

**Fonctions principales.** `CreateAttackEventTask` 0x80043598, `SpawnAttackEventFromStream` 0x800432B0, `CreateHitEffectTask` 0x800437EC, `CreateEffectStreamTask` 0x8003FE98, `BuildFighterAuraPrimitives` 0x80034818, `UpdateFighterAura` 0x800340A8, images rémanentes 0x80026784.

- **CERTAIN** : 20 flux d'effets sont listés à 0x800217F0. Les images viennent de `EFF_AUTO.B`, déjà affiché par un écran de l'analyseur.
- **CERTAIN** : l'aura est un petit volume de quadrilatères texturés (trois modèles, à partir de 0x80080ADC). Sa couleur dépend du personnage (0x800817D8).
- **INCONNU** : quel projectile appartient à quel personnage et à quelle attaque.

**CasaEngine.** `.vfx` pour les effets composés, avec maillages, particules et traînées ([M] `Effects/VisualEffectElements.cs`), et `.particle` pour les étincelles. Un projectile en sprite dépend aussi du manque 1.

### 4.7 Caméra

**Rôle.** Plan d'ouverture, puis cadrage permanent des deux adversaires.

**Fonction principale.** `RunBattleCameraTask` 0x80027670.

- **CERTAIN** : avant START, la caméra tourne autour du centre de 6/4096 de tour par pas, soit environ 10,5 degrés par seconde. Inclinaison 0x100 (22,5 degrés), hauteur 0x160, distance 0x620.
- **CERTAIN** : après START, elle descend et se rapproche pendant au moins 80 pas. La fin attend aussi que l'angle soit dans la bonne zone.
- **Corrigé le 2026-12-23, CERTAIN** : la caméra qui suit le combattant actif, avec un cadrage rapproché sous 0x2C1 unités, sert **seulement au mode 1** (grande arène). L'arène normale utilise une caméra de groupe (mode 0x8000), décrite ci-dessous.
- **CERTAIN, mesuré** : la caméra de groupe garde un angle fixe (180°) et une inclinaison de 0xC0, soit 16,875°. Avec H l'écart horizontal et V l'écart de hauteur entre les combattants :
  - distance ≈ 544 + 1,5 H + 4,03 V, au plus 3840, sans lissage. Mesuré : 692 (H = 100), 1142 (400), 1742 (800), 2575 (diagonale), 3840 (H = 400, V = 768) ;
  - cible : le milieu des combattants, abaissé de 0,375 H + 0,86 V. S'ils sont à moins de 256 unités, elle descend encore de (256 − écart) / 4 ;
  - la cible rattrape la moitié de son retard à chaque pas (0,05 s).
- **CERTAIN** : après START, par pas : hauteur −9 jusqu'à −0xC0, inclinaison −1 jusqu'à 0xD0, distance −4, angle +0x20 jusqu'à 0x7F0–0x810. Mesuré : distance finale 1316. Le cadrage de combat est ensuite pris **d'un coup** pour l'angle et la distance (1316 à 1024 en un pas) ; la cible glisse en 8 pas.
- **CERTAIN** : distance de projection 512 pour une image de 240 lignes, soit un champ vertical d'environ 26,4 degrés (`SetupGeometry` 0x800615CC, appelé par `main`).
- **INCONNU** : le sens des autres modes de `g_BattleCameraMode` 0x8008D124, utilisés par le mode 1.

**CasaEngine.** `PerspectiveCameraComponent` et `OrbitCameraComponent` suffisent pour l'ouverture. Aucune caméra du moteur ne cadre plusieurs cibles (recherche du 2026-12-23) : **manque 5** (§6).

### 4.8 Jauges et affichage

**Rôle.** Santé, ki, POWER BALANCE, portraits, compteur d'enchaînement.

**Fonctions principales.** `InitSlotRecords` 0x800594B4, `BuildSlotDigitQuads` 0x80058338, `InitCentralGaugeBar` 0x80059E94, `UpdateCentralGaugeBar` 0x8005C6E4, chargement des portraits 0x8005CBE0.

- **CERTAIN** : la santé affichée rejoint la santé réelle peu à peu, de 1 ou de 20 par pas.
- **CERTAIN** : `FACE.B` contient 38 portraits de 0x1000 octets, chacun en trois images de 48 pixels de côté. `OV_CHR_A.B` contient les dessins communs. L'analyseur affiche déjà les deux.
- **CERTAIN** : la table des positions est à 0x80083E1C.

**Dépend de** : 4.1.

**CasaEngine.** Un écran `.uiscreen` avec `MGProgressBar` (`MGUI/MGUI.Core/UI/MGProgressBar.cs:11`). Le projet RPGDemo le fait déjà : l'écran retrouve sa barre par `FindControl<MGProgressBar>` (`Projects/CasaEngine.RPGDemo/Scripts/Screens/MainHUDScreen.cs:56`). Aucun manque connu.

### 4.9 Adversaire dirigé par le jeu (IA)

**Rôle.** Choisit les ordres des combattants qu'aucun joueur ne dirige, coéquipiers compris.

**Fonctions principales.** `SelectAiFighterCommand` 0x80023890 et huit fonctions de décision, de 0x80024C78 à 0x800264D8.

- **CERTAIN** : l'IA produit les mêmes numéros d'ordre que la manette (`SelectFighterCommand` 0x80049F54). Un combattant peut donc passer du joueur à l'IA sans autre changement.
- **CERTAIN** : elle décide selon la distance, le ki et l'écart de hauteur, avec neuf tables de six variantes, de 0x80080204 à 0x800802C4. Le sens de chaque colonne est donné dans [`openspec/changes/add-fighter-ai/design.md`](../openspec/changes/add-fighter-ai/design.md), « Tables ».
- **CERTAIN** : un profil choisit une variante de chaque table. Le jeu lit le profil « difficulté × 37 + personnage − 1 » (0x80059504, confirmé dans l'émulateur dans les trois difficultés).
- **PROBABLE** : les 114 profils sont rangés par 38. En Super et en Potara, un combattant reçoit donc le profil d'un voisin.
- **CERTAIN** : l'IA remarque les attaques répétées et devient alerte pendant quelques secondes.

**CasaEngine.** `FiniteStateMachine` ([M] `AI/StateMachines/FiniteStateMachine.cs:6`), avec les profils en `.typeddata` (ADR-0011). Le `BehaviourTree` du moteur est inutilisable : il lève une exception au premier nœud, ne reçoit pas le temps écoulé et ne met jamais ses nœuds à jour. Manque signalé, sans plan : le jeu n'en a pas besoin.

### 4.10 Décors

**Rôle.** Huit arènes : ciel uni, sol quadrillé, bande de montagnes et nuages.

**Fonctions principales.** `InitBattleStageAssets` 0x800414EC, `DrawStageGroundGrid` 0x80041724, `InitializeStageBackdropStrip` 0x80041AA8, `DrawStageBackdropStrip` 0x80041D20, `DrawStageTiledSpritesTask` 0x80040F78.

| Élément | Description | Niveau |
|---|---|---|
| Fichiers | `STG1TX.B` à `STG8TX.B` | CERTAIN |
| Choix | `rand() & 7` au démarrage (0x800623F4) | CERTAIN |
| Même arène à chaque lancement | `srand` est appelé une fois (0x800621AC), sans argument fixé par `main` et sans source de hasard visible ; `rand` est ensuite appelé pour l'arène (0x800623EC). Deux sauvegardes prises juste avant un combat donnent l'arène 4 (2026-12-23) | PROBABLE |
| Numéro de cette arène | À mesurer dans l'émulateur | INCONNU |
| Sol | 23 × 23 cases de 256 unités, qui se répètent sous la caméra. L'image de 64×64 pixels couvre 512 unités | CERTAIN |
| Lumière du sol | Le sol **s'éclaircit** avec la distance, comme une brume : couleur × (1 + profondeur / 8192) environ, au plus × 2 (0x80041888 à 0x80041990) | CERTAIN |
| Montagnes | 2 images de 128×128 qui alternent sur 8 panneaux, agrandies 7 fois en largeur et en hauteur, à 2520 unités de leur propre origine, soit 2385 du centre pour la caméra d'ouverture. La bande défile avec l'angle de la caméra : 8 répétitions de la paire par tour. Leur teinte est neutre et ne change jamais (0x80041AFC à 0x80041CE0) | CERTAIN |
| Ciel | Une couleur unie par arène (table 0x80082C30) ; les nuages lointains sont peints dans l'image des montagnes | CERTAIN |
| Caméra d'ouverture | Vise un point à 352 unités du sol, à 1568 unités, inclinée de 22,5° ; un tour en 34,2 s (0x800278F8 à 0x80027964) | CERTAIN pour les valeurs, PROBABLE pour la durée du tour (cadence visée) |
| Nuages | 80 images fixes dans le monde (table 0x80082750), de 600 à 1400 unités de haut, X de ±3800, Z de ±3600, agrandies 5 fois, parallèles à l'écran. Le test à 0x80041090 porte sur la hauteur de la **cible** de la caméra : elles sont dessinées si elle est négative, ou vaut 1000 ou plus. Elles sont donc absentes du plan d'ouverture, présentes quand un combattant est bas, absentes quand les deux sont hauts (captures) | CERTAIN |
| Image des nuages | `STGxTX.B`, en (896, 0), palette (0, 508) : 96×32 pixels, ou 88×40 pour les arènes 3 et 7. Mélange additif | CERTAIN (mélange PROBABLE) |
| Objets cassables (`STGxMD.B`) | Aucun appel connu dans VS.EXE ; ils servent dans GAME.EXE | PROBABLE |

**CasaEngine.** Sol en `.staticModel` avec un matériau, éclaircissement au loin par le brouillard du monde (`docs/engine/fog.md`), montagnes en cylindre fixe autour de l'arène. Les nuages viennent avec la caméra de combat (morceau 3).

**Décor en combat (2026-12-23).** La caméra recule jusqu'à 3840 unités : elle sort du cylindre de montagnes, de rayon 2275,7. Dans le jeu, la bande est un panneau plat, toujours face à la caméra et environ 2520 unités derrière sa cible. L'horizon y est donc droit. Le morceau 3 doit remplacer le cylindre.

**Relecture du 2026-12-23.** Ghidra ne répondait pas. Les valeurs de cette fiche ont été relues dans les instructions de `VS.EXE`, et les 8 fichiers `STGxTX.B` ont été décodés : sol et montagnes sont corrects. Deux erreurs de la première version sont corrigées : le sol ne s'assombrit pas, et les montagnes ne sont pas 8 images différentes. Dans `STG3TX.B`, `STG4TX.B` et `STG6TX.B`, une image au moins, qui n'est ni le sol ni les montagnes, n'a pas la taille annoncée : cause INCONNUE.

### 4.11 Sons et musique

**Rôle.** Musique, bruitages et voix des personnages.

**Fonctions principales.** `RunSoundTask` 0x8005D1FC, `UpdateSound` 0x8005DA78, `StepBgmState` 0x8005E1EC, `PlaySoundEffect` 0x8005FD9C, `StartVoiceClipStream` 0x8005FF5C, `StepCharVoiceLine` 0x80060144, pistes CD 0x80060364.

**Fichiers.** `SOUND/BGM.B`, `ATB.B`, `ABTL.B`, `CHSE.B`, `CR.B` (115 Mo, voix), et les pistes audio du CD.

- **CERTAIN** : les fichiers et les fonctions qui les lisent.
- **CERTAIN** : la musique de combat est une séquence de `BGM.B`, pas une piste CD. Formats, fréquences et choix des sons : [`BATTLE_SOUND_STUDY.md`](BATTLE_SOUND_STUDY.md).

**CasaEngine.** `AudioService.PlaySound` et `MusicPlayer`, avec des `.wav` ([M] `Audio/AudioService.cs:663`). Le moteur ne lit pas les séquences musicales PSX. Je propose que le convertisseur produise des `.wav`, sans rien demander au moteur.

### 4.12 Scènes de super attaque

**Rôle.** Cinématique 3D jouée quand la jauge centrale est pleine.

**Fonctions principales.** `RunBattleSceneTask` 0x80034EAC, chargement 0x800356DC, `RenderBattleScene3D` 0x800358B8, `ExecuteAnimStreamBatch` 0x80036768.

- **CERTAIN** : ces scènes ont leur propre langage de 51 commandes (table 0x800822F4), différent de celui des combattants.
- **CERTAIN** : le format est en grande partie documenté dans `docs/structure-ch-bin-files.md`, et `ChBinLoader` en lit la structure.
- **CERTAIN** : le décodeur `scene_stream_decoder.py` n'existe que sur la branche `xcasadio/remove-psxram-class`.
- **INCONNU** : la synchronisation des voix, et la liste des commandes utilisées par chaque scène.

**CasaEngine.** Cutscenes, plans de caméra et `.vfx` à maillages. Il faudra une étude séparée pour comparer les 51 commandes aux actions du moteur.

### 4.13 Passage du menu au combat et retour

**Rôle.** Reçoit le mode et les six personnages, puis renvoie le résultat.

- **CERTAIN** : le mode est à 0x801FF100. Les six numéros de personnage vont de 0x801FF102 à 0x801FF10C, lus par 0x8005CBE0.
- **CERTAIN** : mode 0, deux joueurs ; mode 1, un joueur contre l'IA ; mode 2, IA contre IA (`SelectFighterCommand` 0x80049F54).
- **CERTAIN** : la sortie passe par `RunSubScreenTransitionTask` 0x80029200 et `RunExitToExecutableTask` 0x80031B5C.

**CasaEngine.** Un changement de monde avec un petit objet « configuration du combat ». Ne pas reproduire le bloc mémoire partagé.

## 5. Lecteurs, convertisseur et branches

### 5.1 Ce qui se convertit et ce qui manque

Le convertisseur ne produit aujourd'hui que l'écran titre (`docs/DBZ_LEGENDS_CONVERTER.md`). Rien du combat n'est converti.

| Données | Lecteur | À faire |
|---|---|---|
| Compression LZSS, images PSX | `PsxFormats` | Rien |
| `STGxTX.B` | `PsxFormats/StgTxLoader.cs`, d'après le chargeur du jeu (0x80061BD8) | Rien ; fait par `add-battle-arena-conversion` |
| `STGxMD.B` | `PsxTools/StgMdLoader.cs` | Inutile pour le mode VS |
| `CH_BIN` | `PsxTools/ChBinLoader.cs` | Le passer dans `PsxFormats`, ajouter le décodage des commandes |
| `FACE.B`, `OV_CHR_A.B`, `EFF_AUTO.B` | Code dans les écrans de l'analyseur | Extraire un lecteur dans `PsxFormats` |
| **`AT1`, `AT2`** | **Aucun** | À écrire ; format en 4.2 |
| **Flux d'animation des combattants** | Python, sur la branche seulement | À écrire en C# |
| **Tables de VS.EXE** | Aucun | À écrire sur le modèle de `TitleExeConstants` |
| **`SOUND/*.B`** | **Aucun** | À étudier puis à écrire |

### 5.2 Les branches contiennent des connaissances absentes d'ici

**Oui.** La plus complète est `xcasadio/remove-psxram-class` (105 commits d'avance). `refactor/psxram-removal` en a 90. La branche courante contient déjà tout `main` et `analysis/vs-exe-ghidra`. À lire là-bas :

- `docs/types/DbzLegendsTypes.h` : plus de 27 structures, dont le combattant, le combat et l'affichage ;
- environ 100 noms de fonctions prouvés et 350 variables globales nommées ;
- `custom-tools/scripts/vm_stream_decoder.py`, `scene_stream_decoder.py` et `vm_binding_table.json` ;
- la transcription des 20 opérations de flux et plusieurs corrections du combat.

Recommandation : ne pas fusionner ces branches pour cette refonte. Citer leurs fichiers, et réécrire en C# les deux décodeurs utiles au moment voulu. Attention : leur ADR-0001 porte le même numéro que le nôtre.

## 6. Changements CasaEngine à prévoir

Pour information : `add-ui-animation-document-writer`, attendu par la tâche 4.3 du convertisseur de l'écran titre, est archivé dans le moteur (`5ad7c518a`).

Propositions génériques. Les deux premières sont rédigées dans CasaEngineMonogame, branche `xcasadio/battle-engine-plans`, et attendent l'accord de l'auteur. Elles restent deux changements séparés : la première sert aussi aux décors simples et touche le rendu ; la seconde ajoute un format d'asset et un éditeur. Les autres ne sont pas créées.

| Identifiant proposé | Résumé | Bloque |
|---|---|---|
| `add-billboard-animated-sprites` | Un sprite animé suit la transformation 3D de son entité et peut faire face à la caméra, en entier ou autour de l'axe vertical, avec test de profondeur | Morceau 2 |
| `add-directional-sprite-animations` | Un jeu d'animations déclare plusieurs angles ; le moteur choisit l'angle et le miroir selon la caméra, sans relancer l'animation | Morceau 2 |
| `add-sprite-depth-offset` | Un sprite se rapproche de la caméra d'une distance réglable, pour le test de profondeur seulement ; son image à l'écran ne bouge pas. Mesures dans le design de `add-fighter-sprite-conversion`. Soumis à l'accord de l'auteur, pas encore rédigé | Morceau 2 |
| `add-input-sequence-recognition` | Une action peut demander un double appui, une suite, une rotation ou un appui répété, dans un délai en secondes | Morceaux 3 (esquive), 4 et 7 |
| `add-target-group-camera` | Une caméra cadre plusieurs cibles, avec distances limites et amortissement | Morceau 3 |
| `add-character-flying-movement` | Le contrôleur de personnage a un mode de vol : intention, accélération et esquive en trois dimensions, sans gravité ni accroche au sol | Morceau 3 |
| `add-fog-color-intensity` (plan en cours) | Un brouillard qui éclaircit, et des matériaux sans brouillard | Morceau 3 : brouillard juste à toute hauteur de caméra |

Ce sont des fonctions courantes d'un moteur moderne : sprites orientés vers la caméra, sprites directionnels, tampon d'entrées, caméra de groupe.

## 7. Découpage proposé

Chaque ligne deviendrait un changement OpenSpec de ce dépôt.

| # | Identifiant | À la fin, l'auteur peut… | Taille | Dépend de |
|---|---|---|---|---|
| 1 | `add-battle-arena-conversion` | voir les 8 arènes, filmées par la caméra d'ouverture | Petit | – |
| 2 | `add-fighter-sprite-conversion` | voir un personnage au choix, animé, sous tous les angles | Moyen | 1, trois changements moteur |
| 3 | `add-battle-flight` | voler dans l'arène face à un adversaire immobile et charger son ki | Moyen | 2, quatre changements moteur (§6) |
| 4 | `add-fighter-melee-combat` | frapper, garder, enchaîner et mettre K.-O. un adversaire | Grand | 3, suites d'entrées |
| 5 | `add-battle-hud` | lire santé, ki, portraits, enchaînement et POWER BALANCE | Moyen | 4 |
| 6 | `add-battle-team-rules` | jouer un combat complet à deux joueurs, 3 contre 3 | Moyen | 5 |
| 7 | `add-fighter-ki-attacks` | lancer boules d'énergie et attaques avancées, avec aura et effets | Grand | 4 |
| 8 | `add-fighter-ai` | jouer contre l'ordinateur | Moyen | 6 et 7 |
| 9 | `add-battle-audio` | entendre musique, bruitages et voix | Moyen | 4 |
| 10 | `add-battle-super-scenes` | voir une super attaque quand la jauge est pleine | Grand | 6, étude séparée |
| 11 | `add-battle-menu-flow` | choisir ses personnages, combattre et revenir au menu | Moyen | 6, menu de sélection |

### Contenu et limites

1. **Arène.** But : prouver la chaîne disque → convertisseur → monde 3D. Contenu : lecteur STG dans `PsxFormats`, sol, montagnes, couleur du ciel, éclaircissement au loin, caméra d'ouverture en secondes. Hors périmètre : nuages, objets cassables, combattants.
2. **Combattant.** But : rendre les personnages convertibles. Contenu : lecteur AT, tables de VS.EXE, textures, sprites et `.anim2d`, ombre au sol, animation d'attente. Commencer par Goku (`GKN.B`), finir par les 36 fichiers, qui servent aux 38 numéros. Hors périmètre : commandes et coups.
3. **Vol.** But : retrouver la sensation de déplacement. Contenu : actions, états 2, 10, 0x1D et 0x1C, limites de l'arène, caméra de combat, nuages. Hors périmètre : attaques, changement de combattant.
4. **Corps à corps.** But : le premier vrai échange de coups. Contenu : décodeur de flux, coups, garde, réactions, dégâts, enchaînements, K.-O. Hors périmètre : projectiles, équipes, IA.
5. **Affichage.** But : rendre l'état du combat lisible. Contenu : écran `.uiscreen`, lecteurs de `FACE.B` et `OV_CHR_A.B`. Hors périmètre : effet de la jauge pleine.
6. **Équipes.** But : une partie complète. Contenu : trois combattants par camp, changement d'actif et de cible, calcul de la jauge, victoire et recommencer. Les coéquipiers non dirigés restent passifs jusqu'au morceau 8, et la jauge pleine revient à zéro sans scène jusqu'au morceau 10.
7. **Attaques de ki.** But : le combat à distance. Contenu : ordres 0x21 à 0x28, coûts en ki, projectiles, aura, étincelles, images rémanentes. Hors périmètre : scènes de super attaque.
8. **IA.** But : jouer seul. Contenu : profils et décisions, coéquipiers compris. Hors périmètre : nouvelles tactiques.
9. **Sons.** But : un combat sonore. Contenu : lecteurs de banques, conversion en `.wav`, événements d'animation. Hors périmètre : lecture de séquences PSX par le moteur.
10. **Super attaques.** But : la récompense de la jauge. Contenu : commencer par une seule scène, puis étendre. Hors périmètre : scènes du mode histoire.
11. **Menus.** But : relier le combat au reste du jeu. Contenu : passage de la configuration et du résultat. Hors périmètre : écrans du mode histoire.

### Recommandation d'ordre

**Suivre l'ordre 1 à 11, en lançant tout de suite les deux changements moteur du morceau 2.**

- L'arène vient en premier car elle montre un vrai lieu du combat sans attendre le moteur. Elle fixe aussi l'échelle du monde et la caméra, dont tout le reste dépend.
- Le combattant vient ensuite car toutes les règles s'appuient sur ses animations.
- Les coups passent avant l'affichage : une jauge ne sert à rien sans combat.
- L'IA passe après les attaques de ki, sinon elle serait à refaire.
- Les super attaques passent tard : c'est le plus gros travail, et le combat reste jouable sans elles.
- Les morceaux 7 et 9 peuvent avancer en parallèle des morceaux 5 et 6.

## 8. Décisions de l'auteur (2026-12-23)

L'auteur a répondu « OK partout ». Les recommandations suivantes sont acceptées :

| # | Sujet | Décision |
|---|---|---|
| 1 | Premier morceau | L'arène seule (`add-battle-arena-conversion`) |
| 2 | Image | Pixels et 5 angles d'origine, avec des mouvements fluides à la fréquence de l'écran |
| 3 | Règles | Valeurs d'origine, converties en secondes ; les réglages éventuels se font à part |
| 4 | Émulateur | Une session avant le morceau 3 : cadence réelle, vitesses, sens des états 2, 10 et 0x1C, arène choisie, musique jouée |
| 6 | Grande arène du mode 1 | Après le morceau 6 |
| 7 | Branches PsxRam | Gardées comme référence, sans fusion |

**Question encore ouverte, n° 5 : le choix de l'arène.** Le jeu semble toujours prendre la même. L'arène sera-t-elle choisie par le joueur ou tirée au hasard ? Elle ne bloque pas le morceau 1, qui convertit les 8 arènes et permet de les voir une à une. Elle devra être tranchée pour les morceaux 6 et 11.

## 9. Risques

- **Volume des images.** 38 personnages en 5 angles font des milliers de sprites. Il faudra les regrouper en planches et mesurer le temps de chargement.
- **Ressenti du vol.** Les valeurs sont prouvées, mais un mouvement continu peut se ressentir autrement qu'un mouvement par pas de 0,05 s. L'auteur devra l'essayer.
- **Flux d'animation.** Ils mélangent image, déplacement, coup et son. Le convertisseur doit les séparer en animations, événements et données d'attaque, sans recopier l'interpréteur PSX.
- **Noms provisoires.** Les ordres et séquences n'ont pas de nom sûr. Les nommer trop tôt créerait des erreurs durables.
- **Moteur en mouvement.** Ces vérifications valent pour le commit `e7c3961b8`. Le moteur a avancé depuis (`5ad7c518a`) : jusqu'à `1b3c049a7`, les fichiers modifiés ne concernent que les animations d'interface et leur documentation ; la suite n'a été lue que par ses titres.

## 10. Ce qui reste INCONNU

- Cadence réelle en combat chargé.
- Rôle exact de la branche de contact de l'état 2 (0x80102488).
- Limites de −32767 vues dans des sauvegardes du mode 1.
- Nom des séquences de chaque personnage ; lecture et rôle exact de l'entrée 13 des archives AT.
- Dégâts, portée et réaction de chaque attaque ; projectile de chaque personnage.
- Sens des modes de caméra du mode 1 et des colonnes des profils d'IA.
- Rôle du champ +6 de SlotRecord (0 à 20000).
- Arène réellement choisie au lancement, et si elle change d'une partie à l'autre.
- Musique du combat, numéros des bruitages, synchronisation des voix.

## 11. Noms à proposer pour Ghidra

Rien n'a été modifié dans Ghidra.

| Adresse | Nom proposé | Raison |
|---|---|---|
| 0x80055C6C | `SelectFighterSpriteView` | Choisit les tables d'images et de séquences de l'angle de vue |
| 0x8005CBE0 | `LoadBattleRosterAndPortraits` | Lit les six numéros et charge les portraits |
| 0x80061BD8 | `LoadImageRecordTable` | Charge les images listées par un fichier STG |
| 0x80047FB8 | `MatchUpThenCircle` | Le bit 0x1000 est la direction haut, le bit 0x20 est Rond (PROBABLE) |
| 0x8004808C | `MatchDownThenCircle` | Le bit 0x4000 est la direction bas, le bit 0x20 est Rond (PROBABLE) |

Entrées 0 à 4 d'une archive AT : `viewImageTable[5]`. Entrées 7 à 11 : `viewSequenceTable[5]`. Entrée 12 : `hitSegmentTable`. Entrée 15 : `palette`.

## 12. Reprise

- **Fait** : lecture des documents et des branches, contrôle de `VSync(3)` et du format AT, vérification du moteur, fiches, découpage, décisions de l'auteur (§8).
- **Rédigé, à relire** : le changement OpenSpec `add-battle-arena-conversion` (morceau 1), et les plans moteur `add-billboard-animated-sprites` puis `add-directional-sprite-animations` (morceau 2).
- **Rédigé ensuite** : le changement `add-fighter-sprite-conversion` (morceau 2), à approuver par l'auteur.
- **À relire dans Ghidra** : les noms et les fonctions de l'arène (tâche 1.1 du morceau 1), car le serveur ReVa ne répondait pas le 2026-12-23.
- **Morceau 3 (2026-12-23)** : vol, caméra de groupe et nuages étudiés, mesures faites, changement `add-battle-flight` rédigé.
- **Prochaine étape** : l'auteur relit ces plans ; aucun code avant son accord.
- **Pour refaire le contrôle AT** : lire `u32` en tête de fichier, puis les 16 entrées de 4.2 ; décompresser avec `LzssDecompressor` ; comparer la taille à largeur × hauteur / 2.
