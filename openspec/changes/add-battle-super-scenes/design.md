# Design

## Context

`RunBattleSceneTask` (0x80034EAC) joue une scène en cinq phases : choix, chargement, préparation, lecture, fin. La lecture (`ExecuteAnimStreamBatch` 0x80036768) exécute jusqu'à 16 programmes à la fois. Chaque programme est une suite de lots de commandes, séparés par un nombre de pas.

Un fichier `CH_nn.BIN` contient des maillages, des images compressées et ces programmes. `docs/structure-ch-bin-files.md` décrit le format.

Le dépôt a déjà :

- `ChBinLoader` (`PsxTools`), qui lit la structure mais s'arrête à 12 segments et 256 lots par entrée ;
- `ChBinVisuals`, qui affiche les maillages dans l'analyseur et dépend de MonoGame ;
- `scene_stream_decoder.py`, sur `xcasadio/remove-psxram-class`, qui lit toutes les commandes et leurs longueurs prouvées ;
- le port C# des commandes, sur la même branche. Il sert de référence, sans être fusionné.

Moteur lu : `D:/development/repo/ce-union`, commit `b0c683740`, sans build.

## Goals / Non-Goals

**Goals:**

- Jouer chaque super attaque avec ses maillages, sa caméra, ses combattants, ses sons et ses voix.
- Ne laisser dans le projet que des assets CasaEngine ordinaires, modifiables dans l'éditeur.
- Appliquer les règles du jeu, que la scène soit vue, passée ou absente.
- Prouver chaque scène par un contrôle automatique.

**Non-Goals:**

- Un interpréteur de commandes PSX, dans le moteur ou dans la DLL du jeu.
- L'aspect exact de la console : tri par tables, pixels tremblants, palettes en mémoire vidéo.
- Les éléments hors périmètre de la proposition.

## Decisions

### 1. Le convertisseur évalue les programmes et écrit des pistes

`SceneEvaluator`, dans le convertisseur, joue chaque programme pas par pas, hors temps réel. Il enregistre l'état de chaque objet : pose, visibilité, couleurs, coordonnées de texture, caméra, images des combattants, sons et effets. Un second passage simplifie ces relevés en clés, en secondes.

C'est possible parce que la scène part toujours du même état : attaquant en (−20000, 0, −26383), cible en (−26383, 0, −26383), loin de tout. Elle ne lit ni la manette, ni la santé. Les conditions du programme ne dépendent que de lui-même, de la géométrie, du hasard et des attentes de la console.

- **Hasard** (13 scènes) : tirage fixé à la conversion.
- **Attentes de la console** (chargement d'une voix, disque) : durée nulle.
- **Attente de la fin d'une voix ou d'une animation** : durée réelle, prise dans les données converties.
- **Clés** : interpolation linéaire quand la valeur évolue peu à peu, saut quand le programme place un objet. Une clé est retirée si l'erreur reste sous 0,5 unité, 0,25° ou 1/255 de couleur.
- **Coéquipiers absents** : leur rôle reçoit un figurant sans image, car une cinématique du moteur échoue si une entité manque. L'évaluateur joue la scène avec 0, 1 et 2 coéquipiers de chaque côté. Si les autres pistes changent, le convertisseur s'arrête et le dit ; la tâche 4.1 traite alors ce cas.

*Écarté* : porter l'interpréteur dans la DLL. Ce serait recréer la PSX et contourner les cinématiques du moteur. *Écarté* : refaire les 50 scènes à la main.

Règle moderne : une cinématique cuite en pistes est l'usage d'Unity (Timeline), d'Unreal (Sequencer) et de Godot (AnimationPlayer).

### 2. Une scène = cinq sortes d'assets

| Asset | Contenu |
|---|---|
| `.cutscene` | ordre des plans, figurants, sons, répliques, effets, évènements |
| `.cameratrack` | position, rotation et angle de vue de la caméra |
| `.vfx` | les maillages de la scène, un élément par groupe qui bouge ensemble |
| modèles et textures | maillages de `CH_nn.BIN`, images rassemblées en planches |
| `Battle/super-scenes.typeddata` | scènes par personnage, dégâts, musique |

Les actions citent des rôles : `$attacker`, `$attackerAlly1`, `$attackerAlly2`, `$target`, `$targetAlly1`, `$targetAlly2`, `$stage`. Le même fichier sert donc pour toute cible.

`$stage` est une entité placée loin de l'arène. Toutes les positions sont données par rapport à elle.

### 3. Des figurants

La scène crée jusqu'à six figurants : un sprite orienté, avec la planche et les animations du personnage. Les combattants du combat sont suspendus par E et cachés. À la fin, les figurants sont détruits.

Une raison technique s'ajoute : les cinématiques du moteur refusent de déplacer une entité qui a un contrôleur de personnage, et un combattant en vol en a un.

*Écarté* : prendre les vrais combattants. Il faudrait couper leur contrôleur, leur IA et leur état, puis tout remettre si la scène est passée.

Règle moderne : équivalent des « spawnables » de Sequencer dans Unreal.

### 4. Règles et déroulement

| Classe (`DbzLegendsGame.Battle`) | Rôle |
|---|---|
| `SuperSceneSelector` | choix de la scène et tour de rôle ; aucune dépendance au monde |
| `SuperSceneOutcome` | dégâts, ki et places de fin ; aucune dépendance au monde |
| `SuperScenePlayer` | figurants, fondus, cinématique, musique, passage |

Déroulement :

1. `SuperAttackRequested(attacker, target)` arrive de E.
2. Fondu au noir en 0,4 s (8 pas de 0x20 sur 255).
3. Écran noir : figurants créés, caméra de scène active, musique de la scène.
4. Fondu d'entrée en 0,4 s, puis cinématique.
5. Fin, ou START après 0,5 s : fondu au noir. `SuperSceneOutcome` s'applique **une seule fois**, écran noir.
6. Figurants détruits, caméra du combat rendue, fondu d'entrée en 0,2 s (4 pas de 0x40).
7. `SuperAttackFinished()`.

`SuperSceneOutcome` ne dépend pas de la cinématique. Passer la scène n'exige donc aucune fonction « aller à la fin » dans le moteur.

Dégâts : la valeur de la table, limitée à la santé restante. Un coup fatal est permis. Le K.-O. qui suit appartient à E.

Places de fin (0x800822D0) : attaquant (400, 0, 0), ses coéquipiers (500, 0, −400) et (400, 0, 400) ; cible (−400, 0, 0), ses coéquipiers (−500, 0, 400) et (−400, 0, −400). Un combattant sans santé n'est pas replacé : le jeu l'envoie hors de vue, ce que E remplace par sa disparition.

### 5. Commandes du jeu et fonctions du moteur

Les nombres sont ceux des 50 scènes : fichiers, puis occurrences.

| Commandes | Usage | Sens | Dans CasaEngine |
|---|---|---|---|
| 01, 17, 18, 19, 23 | 50 / — | attente, boucle, variables, fin, condition | disparaissent à la conversion |
| 02, 00, 04, 24, 32 | 0 | inutilisées ici | rien |
| 03 `load_set` | 50 / 102 | charge une image ou une palette | textures en planches |
| 05 `anm_set` | 50 / 2179 | animation d'un combattant | **manque 1** |
| 06, 07, 08 | 50 / 6525 | position, rotation, échelle | maillages : pistes `.vfx` ; combattants : **manque 2** |
| 09, 0A | 50 / 3916 | dessine un maillage | élément `mesh` d'un `.vfx` |
| 0B `colrol_set` | 11 / 51 | palette qui tourne | planche d'images, `flipbook` ou **manque 3** |
| 0C `eye_set` | 50 / 2855 | caméra | `.cameratrack` et `PlayCameraTrack` |
| 0D, 20 | 50 / 888 | change l'image ou ses coordonnées | **manque 3** |
| 0E, 13 | 40 / 1386 | couleurs des sommets, transparence | pistes `color`, `opacity`, `blend` ; dégradé animé : **manque 5** |
| 0F, 15, 16 | 37 / 1001 | comparaisons et distances | calculées à la conversion |
| 10, 11, 12 | 17 / 368 | rayon fait de segments qui s'allonge | pistes `scale`, `position`, `visible` |
| 14, 1D, 1E, 1F | 50 / 2998 | orienter, avancer, viser | calculées à la conversion |
| 1A, 1B, 1C, 31, 25 | 27 / 289 | déplace des sommets | échelle si possible ; sinon **manque 5** |
| 21 `eff_set` | 26 / 271 | effet commun du combat | `PlayEffect` sur un `.vfx` de B |
| 22, 28, 29 | 37 / 638 | test de contact | calculé à la conversion |
| 26, 2A | 26 / 135 | ordre de dessin | profondeur réelle ; `depth_bias` du matériau |
| 27 `ch_eff_set` | 48 / 441 | effet en suite d'images | `flipbook`, ou **manque 3** si le rythme varie |
| 2B `auto_rgb` | 5 / 21 | teinte d'un combattant | **manque 1** |
| 2C `cheff_wait` | 1 / 20 | attend une suite d'images | calculée à la conversion |
| 2D, 30 | 50 / 535 | bruitages | `PlaySound` |
| 2E `chse_vol` | 36 / 97 | volume qui monte ou descend | **manque 4** |
| 2F `voice_call` | 42 / 266 | charge, attend et joue une réplique | `PlaySound` sur le bus Voice |

Fondus : `FadeScreen`. Musique : `PlayMusic`, `StopMusic`, `FadeMusic`. Évènements : `Event`.

**Les manques, en changements génériques**

1. **`add-cutscene-sprite-animations`** — CERTAIN. `PlayClip` ne joue que les maillages à squelette, et `TintSprite` ne vise qu'un sprite fixe. Il faut une action qui joue une animation nommée d'un sprite animé ou orienté (attendre, boucler, vitesse, image de départ), et une teinte progressive. Unity : piste d'animation de Timeline sur un `SpriteRenderer`. Unreal : piste Paper2D dans Sequencer. Godot : piste sur `AnimatedSprite2D`.
2. **`add-cutscene-transform-tracks`** — CERTAIN. Les gestes existants vont d'un point à un autre. Il faut une action qui joue une piste de clés position, rotation, échelle sur une entité, par rapport à une autre. Unity : Transform Track. Unreal : Transform Track. Godot : piste 3D d'`AnimationPlayer`.
3. **`add-effect-mesh-uv-tracks`** — CERTAIN. Un élément `mesh` ne connaît que le `flipbook`, au rythme constant. Il faut deux pistes, décalage et échelle de texture. Le dessin a déjà la valeur (`StaticModelEffectDraw.UvTransform`). Unity : `_MainTex_ST` animé. Unreal : Panner. Godot : `uv1_offset` animé.
4. **`add-cutscene-sound-fades`** — CERTAIN. `PlaySound` lance un son et l'oublie. Il faut pouvoir le nommer, puis changer son volume en un temps donné ou l'arrêter. Le service audio sait déjà le faire (`FadeVoice`, `StopWithFade`). Unity : fondus des clips audio de Timeline. Unreal : piste de volume. Godot : piste sur `volume_db`.
5. **`add-effect-mesh-vertex-tracks`** — À CONFIRMER. Couleurs et formes animées par sommet. Une grande part peut se réduire à une couleur ou à une échelle pour tout l'élément. La tâche 2.4 compte ce qui reste. Unity et Unreal : formes mélangées et cache d'animation de sommets. Godot : `BlendShape`.

Aucun manque n'est contourné dans la DLL. Une tâche qui en dépend reste ⚠️.

Ces changements touchent les mêmes fichiers du moteur : cinématiques pour 1, 2 et 4, effets pour 3 et 5. Ordre conseillé : 1 et 2, puis 3, puis 4, puis 5 s'il est confirmé.

### 6. Images, transparence et couleurs

- Chaque couple image et palette utilisé devient une case de planche. Les palettes animées donnent plusieurs cases.
- Transparence PSX : le mode moyenne devient `alpha` à 50 %, l'addition `additive`, la soustraction `subtractive`, l'addition au quart `additive` à 25 %.
- Un maillage qui mélange des parties opaques et transparentes est séparé en deux éléments.
- L'ordre des tables d'affichage est remplacé par la profondeur réelle. Un défaut visible se corrige par le `depth_bias` du matériau.

### 7. Contrats

| Avec | D reçoit | D fournit |
|---|---|---|
| E | `SuperAttackRequested(attacker, target)`, combattants suspendus ; composition des équipes par `BattleRoster` ; START pendant la phase `SuperAttack` | `SuperAttackFinished()`, une fois, dégâts et places appliqués |
| A | santé et ki modifiables par une méthode de A ; nom des séquences d'images hors vol, avec leur durée ; animation par défaut 0x1D de l'attaquant | la liste des séquences demandées par les scènes (tâche 2.3) |
| B | un `.vfx` par effet appelé, avec une ancre | la liste des effets et de leurs réglages (tâche 2.3) |
| Sons | `scene-NN-tone-N`, `voice-clip-NNNN`, `battle-cue-NN`, `sequence-00` à `sequence-07` | rien |

E met sa musique en pause ; D joue la sienne et l'arrête. E la reprend à `SuperAttackFinished`.

**Demande à E** : son plan ignore START pendant une super attaque. D lit START lui-même pendant cette phase. La pause reste refusée.

### 8. Contrôle

**Automatique, pour les 50 scènes** (`DbzLegendsConverter.Tests`) :

- toutes les commandes sont lues, aucune n'est inconnue ;
- le nombre de commandes par sorte est celui du décodeur Python ;
- la scène se termine, avec 0, 1 et 2 coéquipiers ;
- chaque asset cité existe et le validateur de cinématiques du moteur ne signale rien ;
- les pistes simplifiées restent dans les tolérances de la décision 1.

**Contre le jeu** : une mesure dans PCSX-Redux relève la pose de la caméra et des combattants à chaque pas, pour `CH_01` et trois autres scènes. L'évaluateur doit donner les mêmes valeurs, hors hasard.

**Planches** : huit images par scène, jeu à gauche, CasaEngine à droite, aux mêmes instants. Elles restent hors de Git.

**Cadences** : la scène d'essai est rejouée à 30, 60 et 144 images par seconde ; durée et état final identiques.

### 9. Place du code

- `ChBinLoader` passe de `PsxTools` à `PsxFormats` : il ne dépend pas de MonoGame (ADR-0001). Il lit alors chaque liste en entier. `ChBinVisuals` et l'analyseur utilisent la même classe.
- `SceneCommandReader` va dans `PsxFormats`. Ses longueurs viennent de `scene_opcode_lengths.json`, recopié avec sa source.
- `SceneEvaluator` et les écrivains vont dans le convertisseur.
- Une ADR enregistre la décision 1. Elle prend le premier numéro libre sur toutes les branches au moment de l'écrire.

## Risks / Trade-offs

- [Une condition du programme dépend d'un état que l'évaluateur ne connaît pas] → il s'arrête en nommant la commande et l'adresse ; jamais de valeur supposée.
- [L'évaluateur se trompe sur une commande] → comparaison pas à pas avec le jeu sur quatre scènes, qui couvrent ensemble les commandes les plus chargées.
- [Trop de clés : `CH_28` a 6267 commandes et `CH_37` 5432] → mesurer la taille des assets à la tâche 2.4, avant d'écrire les autres scènes.
- [Trop d'éléments : jusqu'à 246 faces et 40 groupes par scène] → regrouper ce qui bouge ensemble ; mesurer le temps d'image à la tâche 3.4.
- [La profondeur réelle change l'ordre de certaines faces] → planches de comparaison, puis `depth_bias`.
- [Les changements du moteur tardent] → les tâches 1 et 2 n'en ont pas besoin, ni les règles 3.1 et 3.2.
- [Conflits avec A, B, E et les sons sur `Program.cs` et `ProjectWriter.cs`] → un écrivain séparé, une seule ligne d'appel.

## Migration Plan

Aucune : le projet généré est refait à chaque conversion. Si les scènes manquent, le combat garde ses règles (décision M7).

## Open Questions

Aucune question bloquante. La cadence d'une scène, le décor visible et les champs +0x162 sont relevés par la tâche 1.2.
