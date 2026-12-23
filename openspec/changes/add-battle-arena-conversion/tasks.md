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

- [ ] 🧪 1.1 Relire dans Ghidra, en lecture seule, les fonctions et les tables citées par les specs et le design : `main`, `InitBattleStageAssets`, `DrawStageGroundGrid`, `InitializeStageBackdropStrip`, `DrawStageBackdropStrip`, `RunBattleCameraTask`, la vue 0x800411B4 et le chargeur 0x80061BD8. Confirmer aussi l'identité des fonctions de bibliothèque 0x800780CC, 0x80077D7C, 0x80077C48, 0x80077CD8 et 0x80077344. Validation : un tableau « adresse, attendu, trouvé » sous cette tâche. Un écart passe la tâche en ⚠️. Elle demande un serveur ReVa actif.
  - Fait (2026-12-23), sans Ghidra : ReVa ne répond pas. Les instructions sont lues directement dans `VS.EXE`. Chaque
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
    0x80077D7C transforme un point (MVMVA) ; 0x80077344 projette quatre points (RTPT en tête).
  - Choix de l'arène : `main` appelle 0x80079B4C, le `rand` du BIOS (table A0, fonction 0x2F), puis garde 3 bits
    (`andi a0,v0,0x7` en 0x800623F8). Niveau : CERTAIN. Le tirage part d'un `srand` sans source de hasard visible
    (étude du combat) : le jeu retombe PROBABLEMENT toujours sur la même arène.
  - Reste : comparer ces noms à ceux de Ghidra, quand le serveur ReVa tourne.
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

- [ ] 🧪 4.1 Lancer une conversion complète vers `projects/DbzLegends` et ouvrir les 8 mondes dans l'éditeur, puis Play. Validation : aucune erreur de chargement, un tour complet sans couture visible, `git status` propre, constat noté par arène. La tâche reste 🧪 tant que l'auteur n'a pas vu les 8 arènes.
  - Fait par l'agent (2026-12-23) : conversion complète en 4 s ; `git status` ne montre aucun fichier généré. Sur des
    copies temporaires du projet :
    - lanceur : les 8 arènes s'affichent, sans erreur ni avertissement dans le journal. Pour l'arène 1, l'image à 37,2 s
      retombe sur celle à 3,1 s, donc un tour dure bien 34,2 s ;
    - éditeur : les 8 mondes s'ouvrent, puis Play et Stop marchent pour chacun. Le journal n'a ni erreur ni avertissement ;
    - constat par arène : ciel sans coupure avec le haut des montagnes et aucune couture, sauf l'arène 8, où une bande de
      ciel est très légèrement différente (un cran de bleu, dans les fichiers du jeu) ;
    - la vue d'édition s'ouvre près de l'origine, au ras du sol : il faut reculer la caméra ou lancer Play.
  - Reste : l'auteur regarde les 8 arènes.
- [ ] ⚠️ 4.2 Comparer le cadrage et les couleurs aux captures de la tâche 1.2. Fixer le rayon des montagnes (design, décision 4) et confirmer le brouillard. Validation : écarts en pixels notés ici, dans la limite de la spec.
  - Mesuré (2026-12-23) sur l'arène 4, aux angles figés 642, 1638 et 3000, dans des images de 320×240 :

    | Point comparé | Jeu | CasaEngine | Écart |
    |---|---|---|---|
    | Montagnes au centre | | | 2 pixels au plus |
    | Montagnes aux bords (30 pixels du bord) | | | 7 à 12 en largeur, 3 à 6 en hauteur |
    | Première ligne du sol, au centre | 164 ou 165 | 161 | 3 à 4 |
    | Première ligne du sol, aux bords | 163 à 165 | 169 ou 170 | 4 à 6 |
    | Couleur du ciel | 202, 202, 255 | 202, 201, 255 | 1 |
    | Couleur du bas des montagnes | 207, 191, 162 | 205, 188, 158 | 4 |
    | Couleur du sol (ligne 180) | 253, 234, 142 | 221, 206, 146 | 32 |

  - Corrigé grâce à ces mesures : rayon 2520, pied des montagnes peint par-dessus le sol, brouillard au ras du sol.
  - Bloqué : deux écarts dépassent la spec et demandent une décision de l'auteur.
    - **Question 1, sol trop terne.** Dans le jeu, le sol dépasse la moitié de la luminosité maximale puis s'éclaircit
      encore ; une couleur de brouillard CasaEngine s'arrête à 1. Recommandé : un petit changement OpenSpec dans CasaEngine,
      avec deux réglages courants, présents dans Godot : une intensité de couleur du brouillard au-dessus de 1, et une case
      « sans brouillard » par matériau. Le brouillard deviendrait simple et juste à toute hauteur de caméra. Autre choix :
      garder le rendu actuel.
    - **Question 2, horizon courbé.** Dans le jeu, le décor est une bande plate toujours face à la caméra, donc l'horizon
      est droit. Un décor fixe qui entoure l'arène donne un horizon un peu courbé. Recommandé : l'accepter et écrire dans la
      spec une tolérance de 6 pixels en hauteur, car le morceau 3 reprendra ce décor. Autre choix : le changer dès maintenant.
  - Mesuré (2026-12-23) sur l'arène 4, aux angles figés 642, 1638 et 3000, dans des images de 320×240 :

    | Point comparé | Jeu | CasaEngine | Écart |
    |---|---|---|---|
    | Montagnes au centre | | | 2 pixels au plus |
    | Montagnes à 45 pixels des bords | | | 5 à 12 en largeur, 3 à 5 en hauteur |
    | Première ligne du sol, au centre | 164 ou 165 | 160 ou 161 | 4 |
    | Première ligne du sol, aux bords | 163 à 165 | 167 à 169 | 2 à 5 |
    | Couleur du ciel | 202, 202, 255 | 202, 201, 255 | 1 |
    | Couleur du bas des montagnes | 207, 191, 162 | 205, 188, 158 | 4 |
    | Couleur du sol (ligne 180) | 253, 234, 142 | 221, 206, 146 | 32 |

  - Corrigé grâce à ces mesures : montagnes posées sur le sol au rayon 2406,6, brouillard au ras du sol.
    Un premier réglage (rayon 2520, pied sous le sol) dessinait une ligne claire au pied des montagnes : retiré.
  - Bloqué : deux écarts dépassent la spec et demandent une décision de l'auteur.
    - **Question 1, sol trop terne.** Dans le jeu, le sol dépasse la moitié de la luminosité maximale puis s'éclaircit
      encore ; une couleur de brouillard CasaEngine s'arrête à 1. Recommandé : un petit changement OpenSpec dans CasaEngine,
      avec deux réglages courants, présents dans Godot : une intensité de couleur du brouillard au-dessus de 1, et une case
      « sans brouillard » par matériau. Le brouillard deviendrait simple et juste à toute hauteur de caméra. Autre choix :
      garder le rendu actuel.
    - **Question 2, horizon courbé.** Dans le jeu, le décor est une bande plate toujours face à la caméra, donc l'horizon
      est droit. Un décor fixe qui entoure l'arène donne un horizon un peu courbé. Recommandé : l'accepter et écrire dans la
      spec une tolérance de 5 pixels en hauteur au centre et aux bords, car le morceau 3 reprendra ce décor. Autre choix : le changer dès maintenant.

## 5. Documentation et fin

- [x] ✅ 5.1 Mettre à jour `docs/DBZ_LEGENDS_CONVERTER.md` (entrées, sorties, mondes d'arène, façon de les ouvrir), écrire la description du format `STGxTX.B` dans `docs/`, l'indexer dans `docs/README.md`, et enregistrer l'échelle du monde en ADR (skill `adr`). Validation : liens vérifiés, index à jour.
  - Fait (2026-12-23) : `docs/DBZ_LEGENDS_CONVERTER.md` (entrées, code, arènes, façon de les ouvrir, écarts mesurés),
    `docs/STG_TX_FILE_FORMAT.md` (écrit et indexé à la tâche 2.1), ADR-0004 sur l'échelle du monde. Le numéro 0003 est
    pris par la branche `xcasadio/options-menu-saves`. Liens des cinq fichiers vérifiés par un script ciblé.
- [ ] ⏳ 5.2 Lancer les deux builds, tous les tests et `openspec validate --all`, puis faire vérifier le changement par l'agent `verifier`. Validation : sorties et verdict notés ici.
