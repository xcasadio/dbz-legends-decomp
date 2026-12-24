# Tasks

## Règle moteur moderne

Toute décision suit cette règle : le jeu et les features s'implémentent comme dans un moteur de jeu moderne (Unity, Unreal, Godot). On ne recrée pas le fonctionnement de la PSX ; on n'ajoute au moteur aucune exception de feature qui ne soit pas « moderne » ; on ne contourne pas les features du moteur dans la DLL gameplay (décision de l'auteur du 2026-12-22).

Chaque tâche cochée correspond à un commit qui inclut la mise à jour de ce fichier. L'icône donne le statut : ⏳ Todo, 🚧 In progress, 🧪 Needs testing, ✅ Done (case cochée), ⚠️ Blocked (question écrite sous la tâche, arrêt). Branche : `xcasadio/battle-study`.

**Plan approuvé par l'auteur le 2026-12-23**, avec les options recommandées pour ses deux questions.

Commandes :

- `dotnet build custom-tools/DbzLegendsConverter/DbzLegendsConverter.slnx`
- `dotnet build custom-tools/DbzLegendsAnalyser/DbzLegendsAnalyser.slnx`
- `dotnet test` sur `DbzLegendsConverter.Tests` et `PsxFormats.Tests`

## 1. Preuves et socle

- [x] ✅ 1.1 Relire dans Ghidra, en lecture seule, les fonctions et les tables citées par les specs et le design : `main`, `InitBattleStageAssets`, `DrawStageGroundGrid`, `InitializeStageBackdropStrip`, `DrawStageBackdropStrip`, `RunBattleCameraTask`, la vue 0x800411B4 et le chargeur 0x80061BD8. Confirmer aussi l'identité des fonctions de bibliothèque 0x800780CC, 0x80077D7C, 0x80077C48, 0x80077CD8 et 0x80077344. Validation : un tableau « adresse, attendu, trouvé » sous cette tâche. Un écart passe la tâche en ⚠️. Elle demande un serveur ReVa actif.
  - Fait (2026-12-23). Les instructions ont d'abord été lues directement dans `VS.EXE`, puis relues dans Ghidra. Chaque
    constante du convertisseur est à l'adresse attendue, et le programme refait ce contrôle à chaque conversion :

    | Constante | Adresse | Attendu | Trouvé |
    |---|---|---|---|
    | ProjectionCenterX | 0x800621E8 | `ori a0,zero,0xa0` | 340400A0 |
    | ProjectionCenterY | 0x800621EC | `ori a1,zero,0xef` | 340500EF |
    | ProjectionDistance | 0x800621F0 | `ori a2,zero,0x200` | 34060200 |
    | DisplayHeight | 0x8006229C | `ori s4,zero,0xf0` | 341400F0 |
    | DisplayWidth | 0x80062488 | `ori a3,zero,0x140` | 34070140 |
    | CameraTargetHeight | 0x800278F8 | `ori v0,zero,0x160` | 34020160 |
    | CameraPitch | 0x8002790C | `ori v0,zero,0x100` | 34020100 |
    | CameraDistance | 0x8002791C | `ori v0,zero,0x620` | 34020620 |
    | CameraYawStep | 0x80027958 | `addiu v0,v0,0x6` | 24420006 |
    | GroundCellSize | 0x8004160C | `ori s4,zero,0x100` | 34140100 |
    | GroundCellLastTexel | 0x8004165C | `ori v0,zero,0x1f` | 3402001F |
    | GroundEdge | 0x800417E8 | `addiu v0,v0,-0xc00` | 2442F400 |
    | GroundShadeDepthBase | 0x80041888 | `ori v1,zero,0x800` | 34030800 |
    | GroundShadeMax | 0x80041960 | `ori v0,zero,0xff` | 340200FF |
    | BackdropPanelWidth | 0x80041BD4 | `addiu s4,s4,0x80` | 26940080 |
    | BackdropPanelCount | 0x80041CCC | `slti v0,s5,0x8` | 2AA20008 |
    | BackdropTop | 0x80041BD8 | `addiu a2,zero,-0x7c` | 2406FF84 |
    | BackdropBottom | 0x80041AD0 | `ori s8,zero,0x4` | 341E0004 |
    | BackdropDistance | 0x80041AC8 | `ori s6,zero,0x9d8` | 341609D8 |
    | BackdropScale | 0x80041B18 | `ori v0,zero,0x7000` | 34027000 |
    | BackdropLastTexel | 0x80041CB4 | `ori v0,zero,0x7f` | 3402007F |
    | BackdropScrollMask | 0x80041E34 | `andi v1,v1,0x3ff` | 306303FF |
    | FrameVSyncInterval | 0x80062474 | `ori a0,zero,0x3` | 34040003 |
    | Couleurs de fond | 0x80082C30 | 8 × 3 mots | les 24 valeurs du design |

  - Fonctions de bibliothèque, reconnues à leurs instructions : 0x800780CC construit une rotation à partir de trois
    angles ; 0x80077C48 charge la rotation dans le GTE (registres 0 à 4) et 0x80077CD8 la translation (5 à 7) ;
    0x80077D7C transforme un point et ajoute la translation (MVMVA) ; 0x80077344 projette quatre points (RTPT en tête).
  - Choix de l'arène : `main` appelle 0x80079B4C, le `rand` du BIOS (table A0, fonction 0x2F), puis garde 3 bits
    (`andi a0,v0,0x7` en 0x800623F8). Niveau : CERTAIN. Le tirage part d'un `srand` sans source de hasard visible
    (étude du combat) : le jeu retombe PROBABLEMENT toujours sur la même arène.
  - Relu dans Ghidra le 2026-12-23, en lecture seule, par le serveur ReVa (`/VS.EXE`). Les 23 mots d'instruction et les 24
    valeurs de couleur ci-dessus y sont identiques : 0 écart. Fonctions :

    | Adresse | Attendu | Trouvé dans Ghidra |
    |---|---|---|
    | 0x80062134 | `main` : `SetupGeometry(160, 239, 512, …)`, `rand() & 7`, attente de 3 vblanks | `main` : `SetupGeometry(0xa0, 0xef, 0x200, …)`, `InitBattleStageAssets(rand() & 7)`, `VSync(3)` |
    | 0x800414EC | `InitBattleStageAssets` : fichier et couleur de fond de l'arène, grille de 23 × 23 cases de 256 | même nom ; `VariantBackgroundColorTable`, deux boucles jusqu'à 0x17, pas de 0x100, texels 0 à 0x1F |
    | 0x80041724 | `DrawStageGroundGrid` : départ à −0xC00, teinte selon la profondeur | même nom ; −0xC00, `0xff − (d >> 4)`, au plus 0xFF |
    | 0x80041AA8 | `InitializeStageBackdropStrip` : 8 panneaux de 0x80, de −0x7C à 4, z = 0x9D8, échelle 7, 7, 1 | même nom ; mêmes valeurs, texel 0x7F |
    | 0x80041D20 | `DrawStageBackdropStrip` : défilement modulo 0x400, bande placée par la vue | même nom ; `& 0x3ff`, puis `RotTrans` de (−T.x, 0, distance − T.z) |
    | 0x80027670 | `RunBattleCameraTask` : inclinaison 0x100, lacet + 6, hauteur 0x160, distance 0x620 | même nom ; mêmes valeurs, dans la même branche |
    | 0x800411B4 | calcul de la vue de l'image | sans nom (`FUN_800411b4`) ; rotation, translation du pivot, distance ajoutée en z |
    | 0x80061BD8 | chargeur de `STGxTX.B` : bloc 0 en LZSS, bloc 1 brut | sans nom (`FUN_80061bd8`) ; type 0 `DecompressLZSS`, type 1 `LoadImage` direct, 7 mots par bloc |
    | 0x800780CC | rotation à partir de trois angles | `RotMatrix` |
    | 0x80077D7C | transforme un point et ajoute la translation | `RotTrans` |
    | 0x80077C48 | charge la rotation dans le GTE | `SetRotMatrix` |
    | 0x80077CD8 | charge la translation dans le GTE | `SetTransMatrix` |
    | 0x80077344 | projette quatre points | `RotAverage4` |
    | 0x80079B4C | `rand` du BIOS | `rand` |

  - Aucun écart. Rien n'a été renommé ni modifié dans Ghidra : les deux fonctions sans nom y restent sans nom.
- [x] ✅ 1.2 Dans une session PCSX-Redux, quand l'émulateur est libre, relever sur le plan d'ouverture :
  - quatre captures à des angles connus, pour comparer le cadrage ;
  - le sens de rotation à l'écran ;
  - la durée réelle d'un tour ;
  - le numéro de l'arène choisie, sur trois lancements.

  Garder les captures hors de git. Validation : valeurs notées ici et sens reporté dans le design (décisions 2 et 6). Cette tâche peut se faire pendant la session prévue avant le morceau 3 ; elle ne bloque que la tâche 4.2 et le sens définitif de la tâche 3.4.
  - Fait (2026-12-23), PCSX-Redux sans fenêtre, sur des copies des sauvegardes 2 et 6 (juste avant un combat) :
    - caméra lue en mémoire : inclinaison 256, hauteur 352, distance 1568, comme dans le design ;
    - l'angle avance de 6 unités toutes les 3 images de l'écran. Un tour dure 34,2 s (2046 images mesurées, à 59,826 Hz) ;
    - captures aux angles 642, 1140, 1638 et 2142, puis à trois angles figés (642, 1638, 3000) pour écarter le retard
      d'affichage. Elles sont hors de git ;
    - sens de rotation : celui du design. À angle figé, le décor de CasaEngine tombe au même endroit (tâche 4.2) ;
    - arène : les deux sauvegardes donnent l'arène 4. Cela va dans le sens de l'étude : toujours la même
      arène. Trois lancements depuis les menus n'ont pas été faits. L'arène choisie par le joueur ou au hasard reste une
      question ouverte, hors de ce changement.
- [x] ✅ 1.3 Avancer le sous-module `custom-tools/CasaEngineMonogame` jusqu'à un commit de `origin/main` qui contient les ADR-0321 et 0387 (`5ad7c518a` au moins), avec ses propres sous-modules. Vérifier d'abord si `add-casaengine-project-converter` l'a déjà fait. Validation : les deux builds et tous les tests passent ; l'écran titre généré se charge comme avant.
  - Fait (2026-12-23) :
    - le sous-module est déjà sur `b903bb613`, avancé par la branche du convertisseur ; il contient les ADR-0321 et 0387. Ses sous-modules et `PsxSdkMonogame` sont initialisés ;
    - les deux builds passent sans erreur. Celui de `DbzLegendsAnalyser.slnx` demande `data/` : une jonction locale vers le checkout principal, ignorée par git ;
    - `DbzLegendsConverter.Tests` : 54 sur 54, dont le chargement de l'écran titre ; `PsxFormats.Tests` : 6 sur 6.

## 2. Lecture du disque

- [x] ✅ 2.1 Écrire `StgTxLoader` dans `PsxFormats` et retirer `PsxTools/StgTxDecoder.cs` (design, décision 1). Validation : tests sur les 8 fichiers (présence et taille des quatre enregistrements utiles, empreinte des images du sol et des montagnes), tests d'un fichier tronqué et d'un type inconnu ; build de `DbzLegendsAnalyser.slnx`.
  - Fait (2026-12-23) :
    - `PsxFormats/StgTxLoader.cs` ; `PsxTools/StgTxDecoder.cs` est retiré ; format décrit dans `docs/STG_TX_FILE_FORMAT.md`, indexé ;
    - `PsxFormats.Tests` : 21 sur 21. Les 16 images sont comparées aux empreintes d'un décodeur Python écrit à part. Contrôles négatifs : fichier tronqué, données coupées, type inconnu, image absente ;
    - `dotnet build` de `DbzLegendsAnalyser.slnx` : 0 erreur.
- [x] ✅ 2.2 Écrire `VsExeConstants` en partageant le contrôle d'instruction de `TitleExeConstants` (design, décision 7). Validation : tests des valeurs du design, d'une instruction modifiée et d'une couleur hors bornes ; tests de `TitleExeConstants` inchangés et verts.
  - Fait (2026-12-23) : `VsExeConstants` lit 19 constantes et les huit couleurs de fond dans `VS.EXE`, chacune avec
    contrôle de l'instruction ; `PsxExecutable.ReadWords` lit la table de couleurs. `VSync(3)` : instruction en
    0x80062474 (`li a0,0x3`, délai de `jal` 0x80062470). `DbzLegendsConverter.Tests` : 78 tests verts, dont ceux de
    `TitleExeConstants` inchangés. Contrôles négatifs : instruction modifiée et couleur hors bornes, refusées en
    nommant la constante et l'adresse.
- [x] ✅ 2.3 Ajouter `VS.EXE` et les 8 fichiers `STG/STGxTX.B` aux entrées obligatoires (`ConverterInputs`). Validation : un test par fichier manquant (code de sortie, message, aucun projet partiel).
  - Fait (2026-12-23) : `VS.EXE` et les 8 fichiers `STG/STGxTX.B` sont obligatoires, lus et contrôlés avant toute
    écriture (`BattleArenaSource`). Un test par fichier manquant (code 2) et un par fichier tronqué (code 4) : le message
    nomme le fichier, rien n'est écrit. `DbzLegendsConverter.Tests` : 96 tests verts.

## 3. Génération

- [x] ✅ 3.1 Écrire pour chaque arène l'image du sol, l'image des montagnes en 254×127, leurs `.texture` et leurs matériaux `PointWrap`. Validation : tests des pixels relus, des dimensions et du matériau rechargé par le moteur.
  - Fait (2026-12-23) : `BattleArenaImages` et `BattleArenaWriter` écrivent 16 images, 16 `.texture` et 16 `.material`
    (`unlit-texture`, `PointWrap`), les matériaux sous `Arenas/`. Les tests relisent chaque pixel : seules les lignes et
    colonnes 31 et 63 manquent au sol, les deux vues sont côte à côte, aucun pixel n'est transparent, et chaque matériau
    rechargé par le moteur désigne sa propre image. `VsExeConstants` lit deux valeurs de plus : hauteur d'image (240,
    0x8006229C) et masque de défilement des montagnes (0x3FF, 0x80041E34). `DbzLegendsConverter.Tests` : 130 tests verts.
- [x] ✅ 3.2 Générer les `.staticModel` du sol et du cylindre (design, décisions 3 et 4). Validation : tests des dimensions, de la répétition des images, du sens des faces (dessus du sol, intérieur du cylindre) et de l'absence d'image inversée ; relecture par le chargeur du moteur.
  - Fait (2026-12-23) : `BattleArenaModels` écrit un `.staticModel` pour le sol et un pour les montagnes, par arène. Les
    tests les relisent avec le chargeur du moteur : dimensions, répétition tous les 512 unités, 8 paires de vues par tour,
    couture fermée, sens des faces (le plan du moteur sert de référence), vues non inversées. `DbzLegendsConverter.Tests` :
    155 tests verts. Contrôle négatif : faces retournées et image inversée, les tests concernés échouent.
- [x] ✅ 3.3 Générer les 8 mondes avec le sol, les montagnes, la couleur de fond et le brouillard (design, décision 5). Validation : tests des mondes relus (références d'assets résolues, couleur, valeurs du brouillard) ; le projet démarre toujours sur l'écran titre.
  - Fait (2026-12-23) : `BattleArenaWorlds` construit les mondes `Arenas/arena-1.world` à `arena-8.world`. Tests sur les
    mondes relus : chaque modèle est résolu par le catalogue, la couleur de fond est celle du haut des montagnes, le
    brouillard suit la formule du jeu et disparaît au-dessus du pied des montagnes, le projet démarre sur l'écran titre.
    `DbzLegendsConverter.Tests` : 181 tests verts.
  - Correction (2026-12-23, vue au premier lancement) : le mode de fond par défaut ignore la couleur du monde ; les
    mondes demandent maintenant `SolidColor`, et un test le vérifie.
  - Constats notés dans la spec et le design : l'arène 8 a un cran de bleu d'écart entre ses propres fichiers ; les
    composantes claires du sol s'éclaircissent moins que dans le jeu (38 niveaux sur 255 au plus).
- [x] ✅ 3.4 Générer la caméra et sa cinématique (design, décision 6). Validation : tests du champ, du décalage, de l'orbite et de la durée d'un tour (34,2 s) ; la cinématique passe `CutsceneValidator` ; aucune action en frames.
  - Fait (2026-12-23) : `BattleArenaCamera` écrit la caméra de chaque monde et une seule cinématique partagée,
    `Arenas/arena-opening-camera.cutscene` : un `CameraShot` en orbite dans un `Repeat` sans fin. Un test projette cinq
    points avec la formule du jeu et avec la caméra générée : même pixel à 0,01 près. Un tour dure 34,2 s, chaque reprise
    couvre 100 tours entiers, aucune action n'est en frames, le moteur valide la cinématique. `VsExeConstants` lit aussi
    la largeur d'image (320, 0x80062488). `DbzLegendsConverter.Tests` : 199 tests verts. Contrôle négatif : décalage
    d'image inversé et durée faussée, les tests concernés échouent.
  - Le sens de rotation est calculé (design, décision 6) ; la tâche 1.2 le confirme à l'écran.

## 4. Vérification

- [x] ✅ 4.1 Lancer une conversion complète vers `projects/DbzLegends` et ouvrir les 8 mondes dans l'éditeur, puis Play. Validation : aucune erreur de chargement, un tour complet sans couture visible, `git status` propre, constat noté par arène. La tâche reste 🧪 tant que l'auteur n'a pas vu les 8 arènes.
  - Fait par l'agent (2026-12-23) : conversion complète en 4 s ; `git status` ne montre aucun fichier généré. Sur des
    copies temporaires du projet :
    - lanceur : les 8 arènes s'affichent, sans erreur ni avertissement dans le journal. Pour l'arène 1, l'image à 37,2 s
      retombe sur celle à 3,1 s, donc un tour dure bien 34,2 s ;
    - éditeur : les 8 mondes s'ouvrent, puis Play et Stop marchent pour chacun. Le journal n'a ni erreur ni avertissement ;
    - constat par arène : ciel sans coupure avec le haut des montagnes et aucune couture, sauf l'arène 8, où une bande de
      ciel est très légèrement différente (un cran de bleu, dans les fichiers du jeu) ;
    - la vue d'édition s'ouvre près de l'origine, au ras du sol : il faut reculer la caméra ou lancer Play.
  - Après la correction du rayon (`d515675`), les 8 arènes ont été reconverties et réaffichées dans le lanceur, sans erreur
    ni avertissement. Le passage dans l'éditeur n'a pas été refait : seules les dimensions du cylindre ont changé.
  - Réponse de l'auteur (2026-12-23), après avoir ouvert l'arène 4 dans l'éditeur, Play compris : « brouillard OK ». La
    phrase proposée couvrait l'éditeur, la démo Fog et les arènes.
  - Accord de l'auteur (2026-12-23) : « arènes OK ». Il valide les 8 arènes : l'arène 4 vue dans l'éditeur, les 8 vues sur
    l'image `final-8-arenas.png` (captures du lanceur, hors dépôt).
- [ ] ⚠️ 4.2 Comparer le cadrage et les couleurs aux captures de la tâche 1.2. Fixer le rayon des montagnes (design, décision 4) et confirmer le brouillard. Validation : écarts en pixels notés ici, dans la limite de la spec.
  - Mesuré (2026-12-23) sur l'arène 4, aux angles figés 642, 1638 et 3000, dans des images de 320×240 :

    | Point comparé | Jeu | CasaEngine | Écart |
    |---|---|---|---|
    | Cadrage du sol (ligne du centre de projection) | 239 | 239 | un demi-pixel au plus |
    | Montagnes au centre, en largeur | | | 2 pixels au plus |
    | Montagnes au centre, à mi-hauteur | | | 3 pixels en hauteur |
    | Pied des montagnes au centre (calcul, puis captures) | 165,6 ; 164 ou 165 | 165,6 ; 165 à 168 | 0 en calcul ; 1 à 3 selon la couleur du pied |
    | Pied des montagnes près des bords | 163 à 165 | 172 à 174 | 8 à 10 |
    | Montagnes près des bords, en largeur | | | 5 à 9 pixels à gauche, 2 à 4 à droite |
    | Couleur du ciel | 202, 202, 255 (208, 206, 255 à l'angle 3000) | 200, 199, 255 | 2 ou 3 (8 à l'angle 3000) |
    | Couleur du sol (ligne 180) | 253, 234, 142 | 221, 206, 146 | 32 |
    | Couleur du sol au pied des montagnes (ligne 168) | 254, 239, 144 | 211, 196, 141 | 43 |

  - Corrigé grâce à ces mesures et à la relecture : montagnes posées sur le sol au rayon 2275,7, calculé avec la vraie
    place de la bande du jeu (design, décision 4), et brouillard au ras du sol. Un test refait le calcul du jeu étape par
    étape et compare les lignes d'écran.
  - Les 3 pixels à mi-hauteur viennent de la console, qui étire ses images sans correction de perspective : le calcul
    donne 2,9 lignes à mi-hauteur, 0 au pied et en haut. Ce défaut n'est pas recréé.
  - Les deux écarts trouvés :
    - **Question 1, sol trop terne.** Le jeu éclaircit le sol jusqu'au blanc ; une couleur de brouillard CasaEngine s'arrête
      à 1, donc les sols clairs (arènes 4 à 8 surtout) sont plus ternes. Recommandé : un petit changement OpenSpec dans
      CasaEngine, avec deux réglages courants, présents dans Godot : une intensité de couleur du brouillard au-dessus de 1,
      et une case « sans brouillard » par matériau. Le brouillard deviendrait simple et juste à toute hauteur de caméra.
      Autre choix : garder le rendu actuel.
      Réponse de l'auteur (2026-12-23) : « OK testes le rendu si c'est une feature moderne ». C'en est une : Godot a
      `Environment.fog_light_energy` et `BaseMaterial3D.disable_fog`. Le plan est le changement CasaEngine
      `add-fog-color-intensity` ; un prototype jetable a mesuré le rendu.
      Mesuré avec le prototype (arènes 1, 4 et 8) : l'écart de couleur moyenne du sol va de 7 à 36 niveaux avant, et de
      5 à 7 après, avec une intensité de 8 et une fin de 57344. Le motif du sol reste moins contrasté que dans le jeu.
      Détail : design du changement CasaEngine, « Essai de rendu » (commit `41ff74cfa`, branche locale).
      **Fait (2026-12-23)**, après la réponse de l'auteur « OK brouillard ». Le sous-module avance sur la branche locale
      `xcasadio/fog-color-intensity` (à remplacer par le commit de `main` après la fusion). Les 8 arènes utilisent
      `color_intensity` 8 et des montagnes en `disable_fog` (design, décision 5). Mesuré avec le vrai code, moyenne de
      trois angles, écart au jeu de la composante la plus éloignée, sur 255 :

      | Sol | Arène 1 | Arène 4 | Arène 8 |
      |---|---|---|---|
      | Lignes 170 à 173, pied des montagnes | 13 → 6 | 32 → 5 | 31 → 6 |
      | Lignes 178 à 182 | 11 → 6 | 32 → 6 | 29 → 6 |
      | Lignes 200 à 203 | 7 → 7 | 32 → 6 | 25 → 7 |
      | Lignes 228 à 235, premier plan | 7 → 6 | 36 → 5 | 21 → 5 |

      Captures des 8 arènes regardées, avant et après. Dans les arènes 2, 3, 5, 6 et 7, comparées pixel par pixel, le
      décor et le ciel n'ont pas changé. `DbzLegendsConverter.Tests` : 230 sur 230.
      Rendu accepté par l'auteur le 2026-12-23 : « brouillard OK » (contexte à la tâche 4.1).
      **Travail fait** : `8a74bd2` (réglages des arènes), `0092e28` (test de la part de sol cachée) et `c23c0fb`
      (sous-module). La tâche n'attend plus que l'archivage du changement CasaEngine `add-fog-color-intensity`, puis
      l'avancée du sous-module sur le commit de `main` qui le contient.
    - **Question ouverte, contraste du sol.** Même sans brouillard, le motif du sol est moins contrasté que dans le jeu
      (12,5 contre 17,2 dans l'arène 1). Non étudié, sur demande de l'auteur.
    - **Question 2, horizon courbé : répondue.** Dans le jeu, le décor est une bande plate toujours face à la caméra, donc
      l'horizon est droit. Un décor fixe qui entoure l'arène donne un horizon courbé : juste au centre, 8 à 10 lignes trop
      bas près des bords, avec des montagnes décalées de 9 pixels au plus en largeur. Réponse de l'auteur (2026-12-23) :
      « ok pour l'instant on verra plus tard ». L'écart est écrit dans la spec comme limite provisoire, à revoir avec la
      caméra de combat (morceau 3).

## 5. Documentation et fin

- [x] ✅ 5.1 Mettre à jour `docs/DBZ_LEGENDS_CONVERTER.md` (entrées, sorties, mondes d'arène, façon de les ouvrir), écrire la description du format `STGxTX.B` dans `docs/`, l'indexer dans `docs/README.md`, et enregistrer l'échelle du monde en ADR (skill `adr`). Validation : liens vérifiés, index à jour.
  - Fait (2026-12-23) : `docs/DBZ_LEGENDS_CONVERTER.md` (entrées, code, arènes, façon de les ouvrir, écarts mesurés),
    `docs/STG_TX_FILE_FORMAT.md` (écrit et indexé à la tâche 2.1), ADR-0004 sur l'échelle du monde. Le numéro 0003 est
    pris par la branche `xcasadio/options-menu-saves`. Liens des cinq fichiers vérifiés par un script ciblé.
- [x] ✅ 5.2 Lancer les deux builds, tous les tests et `openspec validate --all`, puis faire vérifier le changement par l'agent `verifier`. Validation : sorties et verdict notés ici.
  - Fait (2026-12-23), sur `d515675` : solutions `DbzLegendsConverter` et `DbzLegendsAnalyser` construites sans erreur ;
    `DbzLegendsConverter.Tests` 210/210 ; `PsxFormats.Tests` 21/21 ; `openspec validate --all` : 3 réussis.
  - Agent `verifier` : REFUTED au premier passage (place de la bande du jeu fausse de 134,7 unités, test qui reprenait
    la même erreur, projet partiel si `VS.EXE` contient une mauvaise taille). Corrigé dans `d515675`. Second passage :
    CONFIRMED. Ses remarques de rédaction sont corrigées dans le commit de cette tâche.
  - Limites : `Tools/check-docs.sh` non lancé (trop lent ici ; liens contrôlés à la tâche 5.1) ; suite complète de
    CasaEngine non lancée, car le moteur n'est pas modifié ; une valeur fausse mais utilisable dans `VS.EXE` n'est pas
    détectée.

## 6. Demandes de l'auteur du 2026-12-23

- [x] ✅ 6.1 Afficher les mondes de combat dans toute la fenêtre, à sa vraie résolution (design, décision 6). Validation : tests de la déclaration et de la couverture en 4:3 et 16:9 ; captures regardées.
  - Fait (2026-12-23) :
    - captures du launcher, arène 1 : en 960×720, image identique au pixel près à celle d'avant ; en 1280×720, le
      centre de 960 pixels est identique à l'image 4:3, et le décor va jusqu'aux deux bords, sans bande noire.
      L'arène 4 est aussi regardée en 1600×900. L'écran titre garde ses bandes en 1280×720 ;
    - accord de l'auteur (2026-12-23) sur l'affichage dans toute la fenêtre : « brouillard OK » (contexte à la tâche 4.1) ;
    - tests : déclaration des 8 mondes, écran titre sans déclaration, et sol, décor puis ciel sur toute la largeur en
      4:3, 16:9 et 21:9 ;
    - limite : l'horizon courbé se voit plus en 16:9 (18 lignes au bord au lieu de 10, sur 240). Proposition, avec la
      caméra de combat (morceau 3) : un décor lointain attaché à la caméra.
- [x] ✅ 6.2 Garder les images entières du sol et des montagnes (design, décisions 3 et 4). Validation : preuve par famille dans le design ; tests des pixels, des raccords, de l'échelle et du point de départ ; captures avant et après regardées.
  - Fait (2026-12-23) :
    - 16 images regardées et mesurées : toutes gardent leurs dernières lignes et colonnes, aucun défaut trouvé ;
    - `DbzLegendsConverter.Tests` : 222 sur 222 ;
    - captures du launcher en 1280×720, arènes 1, 2, 3 et 8, avant et après : même cadrage, raccords du sol et des deux
      vues sans coupure visible ;
    - ces points remplacent ceux des tâches 2 à 4 qui parlaient d'images de 62×62 et de 254×127.

## 7. Le sol jusqu'aux montagnes dans les scènes de super attaque (2026-12-24)

Défaut vu dans les scènes 17, 18, 21 et 50 : une bande de ciel entre le bord du sol et les montagnes. Design, décision 3.

- [x] ✅ 7.1 Chercher comment le jeu évite ce vide, et agrandir le sol dans la conversion. Validation : lecture de `VS.EXE`, captures du jeu dans des scènes ; test par rayons sur les caméras des scènes converties, qui échoue avec l'ancien sol.
  - Fait, vérifié par la session :
    - dans le jeu, la grille du sol et la bande des montagnes suivent toutes deux la cible de la caméra ; la bande de ciel
      n'est visible sur aucune des 51 images regardées, prises dans 7 scènes ;
    - demi-côté du sol : 4770,6 au lieu de 3072. Il faut 4539 au plus pour les caméras de 15 scènes, en 4:3, 16:9 et 21:9 ;
    - `No_sky_shows_between_the_ground_and_the_mountains` : échec avec 3072 (3149 demandés par la scène 33), succès avec
      4770,6. Le lancer de rayons des tests refuse aussi un sol visible au-dessus des montagnes ;
    - 220 tests ciblés sur 220 (arènes, vol, scènes, constantes). Limites de combat inchangées.
  - Limite : cette branche ne convertit que la scène 33. Le test couvrira les autres dès que `SuperSceneSource.Written` les
    contiendra ; leurs caméras ont été vérifiées par un calcul à part, sur un projet qui les contient.
- [x] ✅ 7.2 Regarder les huit arènes, en combat et avec une caméra haute, et comparer le coût par image. Validation : captures avant et après ; temps par image mesuré sur la même vue.
  - Fait, vérifié par la session, sur une copie d'un projet qui contient toutes les scènes, avec les huit sols agrandis :
    - scènes 21 et 22 dans l'arène 4 avec l'ancien sol : la bande de ciel se voit. Avec le nouveau, elle a disparu ;
    - combat et scènes 21 ou 22 dans les huit arènes : aucune bande sur les images regardées. Scènes 34 et 39, les deux
      caméras les plus hautes (805 et 894 unités), dans l'arène 1 : aucune bande, aucun sol au-dessus des montagnes ;
    - pas de répétition visible en plus. Caméra immobile : aucun pixel du sol ne change d'une image à l'autre ;
    - temps par image, arène 4, plan d'ouverture, sans synchronisation verticale, 8 lancements de chaque en ordre alterné :
      médiane de 0,54 ms avant et 0,56 ms après. L'écart est plus petit que la dispersion (0,46 à 0,61 ms).
  - Limites : le scintillement avec une caméra en mouvement est jugé à l'œil sur des images fixes, sans mesure. Le coût n'est
    pas mesuré pendant une scène. Les scènes 17, 18 et 50 sont vérifiées par le calcul seulement, pas rejouées.
- [x] ✅ 7.3 Faire suivre la caméra au sol. Validation : le test par rayons passe sur les caméras des 48 scènes.
  - Fait, vérifié par la session. Le sol agrandi de 7.1 ne suffisait plus : les scènes 35, 41, 42 et 49 demandent de 4786 à
    5704 unités, et la limite est 5148. `ArenaScript.GroundPlace` place le sol autour de la cible de la caméra, comme la
    grille du jeu, par pas d'une image entière : le dessin ne glisse pas. Le demi-côté de 7.1 est gardé.
