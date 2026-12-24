# Design

## Context

Le convertisseur produit déjà l'écran titre. Il écrit ses assets avec le code de CasaEngine (`CasaEngine.EditorServices`), sans format recopié. Ce changement ajoute les 8 arènes.

Les API moteur citées ont été lues dans CasaEngineMonogame à `5ad7c518a`, qui est `origin/main` au 2026-12-23. Le sous-module de ce dépôt est sur `b903bb613` depuis la tâche 1.3 ; il contient ces API.

### Valeurs du jeu

| Donnée | Valeur | Adresse |
|---|---|---|
| Centre de projection | x = 160, y = 239 | 0x800621E8, 0x800621EC |
| Distance de projection | 512 | 0x800621F0 |
| Hauteur de la cible | 0x160 = 352 | 0x800278F8 |
| Inclinaison | 0x100 = 22,5° | 0x8002790C |
| Distance | 0x620 = 1568 | 0x8002791C |
| Rotation par pas | 6/4096 de tour | 0x80027958 |
| Case du sol | 256 unités, 32×32 pixels | 0x80041610 à 0x80041668 |
| Panneaux de montagnes | 8 × 128, z = 2520, échelle 7 × 7 × 1 | 0x80041AA8 |
| Défilement | 2 bandes par tour | 0x80041D80 à 0x80041E3C |

Couleurs de fond (R, V, B), lues à 0x80082C30, données ici pour les tests. La console affiche 5 bits par composante : le convertisseur garde donc ces 5 bits et les étend comme ceux des images (160 devient 164). Le fond a alors exactement la couleur du haut des montagnes.

| Arène | Couleur | Arène | Couleur |
|---|---|---|---|
| 1 | 160, 208, 248 | 5 | 168, 208, 248 |
| 2 | 112, 200, 128 | 6 | 152, 224, 240 |
| 3 | 32, 40, 24 | 7 | 176, 184, 248 |
| 4 | 192, 192, 248 | 8 | 192, 160, 240 |

## Goals / Non-Goals

**Goals:**

- Voir les 8 arènes dans CasaEngine, au cadrage du jeu.
- Lire chaque valeur dans le disque, avec contrôle.
- Poser une échelle du monde que les morceaux suivants gardent.

**Non-Goals:**

- Recopier l'affichage PSX : grille qui suit la caméra, bande qui défile, tri des polygones.
- Les éléments hors périmètre de la proposition.

## Decisions

### 1. Un nouveau lecteur `StgTxLoader` dans `PsxFormats`

Il rend la liste des enregistrements décompressés et, à la demande, l'image du sol et celle des montagnes en RGBA, avec `LzssDecompressor` et `PsxImageDecoder.DecodeToRgba`. `StgTxDecoder` est retiré : son en-tête ne correspond pas aux fichiers, et rien ne l'utilise.

Format, d'après le chargeur 0x80061BD8 : un nombre d'enregistrements sur 32 bits, puis 7 mots de 32 bits par enregistrement :

| Mot | Contenu |
|---|---|
| 0 | Type : 0 = compressé en LZSS, 1 = brut |
| 1 | Position des données depuis le début du fichier |
| 2, 3 | Position x, y en mémoire vidéo |
| 4, 5 | Largeur (en mots de 16 bits) et hauteur |
| 6 | Indicateur de palette |

- Sol : 16×64 mots, 4 bits par pixel, donc 64×64 pixels.
- Montagnes : 64×256 mots, 8 bits par pixel, donc 128×256 pixels, soit deux vues l'une sous l'autre.

Une image inutilisée dont la taille ne correspond pas n'arrête pas la conversion : la taille n'est contrôlée que pour les images demandées.

Alternative écartée : corriger `StgTxDecoder` sur place. L'ADR-0001 place les lecteurs partagés dans `PsxFormats`, sans MonoGame.

Règle moderne : simple lecture de fichier, à la conversion. Rien de PSX n'arrive dans le jeu.

### 2. Une unité du jeu vaut une unité CasaEngine

Aucun facteur d'échelle. L'axe Y du jeu pointe vers le bas : le convertisseur change son signe. Il change aussi celui de Z : dans le jeu Z s'éloigne, dans CasaEngine il vient vers l'observateur. Changer ces deux signes est une simple rotation, donc rien n'est inversé comme dans un miroir.

Pourquoi : les tailles des personnages, les vitesses et les portées des morceaux suivants se liront sans conversion.

### 3. Le sol est un seul maillage

Un `.staticModel` carré, à la hauteur 0, avec des coordonnées d'image qui se répètent tous les 528,5 unités (64 pixels de 256 / 31 unités). Le matériau est `UnlitTexture`, avec l'échantillonneur `PointWrap` (`MaterialBase.cs:411`). Le demi-côté est 4770,6, soit deux fois la distance des montagnes (2385,3).

**Demi-côté, revu le 2026-12-24.** Il valait 3072 (0xC00), l'étendue de la grille du jeu. Dans les scènes de super attaque, une bande de ciel se voyait alors entre le bord du sol et le pied des montagnes.

- **Dans le jeu (prouvé par lecture et capture).** La grille (0x80041724) et la bande des montagnes (0x80041D20) sont toutes deux placées autour du point que la caméra regarde (0x1F8000B4 et 0x1F8000BC). La grille s'étend sur 5888 unités, de −3072 − r à 2816 − r autour de ce point, r allant de 0 à 511, et la bande est à 2520, son pied 28 unités sous le sol. Le sol suit donc la caméra partout. Aucune limite de caméra n'intervient. Dans PCSX-Redux, sept scènes jouées dans un combat donnent 379 images : la bande de ciel n'apparaît sur aucune des 51 images regardées, et le calcul sur les valeurs de caméra des 379 images laisse au moins 346 unités de sol caché derrière les montagnes. Du côté de +x ou de +z, une caméra très haute pourrait encore montrer une bande mince (inconnu : jamais vu, scènes restantes non jouées dans le jeu).
- **Ici.** Les montagnes suivent la caméra. Avec les 48 scènes, les caméras vont jusqu'à 6238 unités du centre : un sol fixe devrait dépasser la limite ci-dessous (5704 pour la scène 35). Le sol suit donc la cible de la caméra, par pas d'une image entière (revu le 2026-12-24, tâche 7.3).
- **Valeur.** Choisie d'abord pour un sol fixe, et gardée. Calcul par rayons sur les caméras de 15 scènes, en 4:3, 16:9 et 21:9 : il faut 4539 unités au plus (scène 22). À partir de 5148, la plus haute caméra possible d'un combat verrait le sol au-dessus des montagnes, qui n'ont que 868 de haut. 4770,6 est entre les deux.
- **Sans effet sur le combat.** Les limites de l'arène sont des volumes à part (`BattleArenaLimits`), et l'image garde sa taille et son point de départ.
- **Répétition et scintillement.** Le sol vu au loin est toujours arrêté par les montagnes, à la même distance de la caméra qu'avant : l'image n'est pas plus réduite.

**Images entières (décision de l'auteur, 2026-12-23 : « OK audit »).** Une case va du pixel 0 au pixel 31 bord inclus : la console n'affiche donc jamais les lignes et colonnes 31 et 63 du sol, ni la ligne et la colonne 127 d'une vue des montagnes. La première version les retirait. Elles sont maintenant gardées, car elles appartiennent au dessin. Preuve, sur les 8 arènes regardées à l'écran et mesurées (écart moyen entre deux lignes voisines, sur 255) :

| Famille | Avec la ligne gardée | Ligne retirée | Ligne étrangère à sa place (contrôle) |
|---|---|---|---|
| Sol, lignes et colonnes 31 et 63 | 4,8 | 6,7 | 11,7 |
| Montagnes, colonne 127 vers la vue suivante | 2,2 | 3,4 | 15,6 |

La ligne 127 des montagnes n'a pas de suivante. Son écart avec la ligne 126 est de 7,3, contre 12,0 entre les lignes juste au-dessus : elle prolonge aussi le dessin. Aucune des 16 images ne montre un trait parasite ou un morceau d'un autre dessin ; il n'y a donc ni exception ni critère automatique.

- Sol : la taille d'un pixel ne change pas (31 pixels pour 256 unités), ni le point de départ, au centre de l'arène. L'image entière couvre donc 528,5 unités au lieu de 512.
- Montagnes : voir la décision 4.

Alternative écartée : un sol fixe assez grand. Il suffisait aux 15 premières scènes, pas aux 48.

### 4. Les montagnes sont un cylindre fixe

Un second `.staticModel`, sans fond ni couvercle, visible de l'intérieur. Le convertisseur place les deux vues côte à côte dans une image de 256×128, répétée 8 fois. À l'angle 0 de la caméra, la première vue commence au centre de l'écran et va vers la droite (panneau 4, x = 0).

- **Place, fixée le 2026-12-23 avec les captures de la tâche 4.2 : rayon 2275,7 unités, de la hauteur 0 à 870,4.**
  - Dans le jeu, la bande est dessinée à 2520 unités (0x80041AC8) d'un point placé 134,7 unités avant le centre : (0, 0, 1568 − T.z), avec T la translation de la vue (0x80041F08 à 0x80041F3C ; 0x80077D7C ajoute cette translation). Elle est donc à 2385,3 unités du centre, de −28 à 868, et son pied est peint par-dessus le sol.
  - Le convertisseur la rapproche de l'œil de la caméra d'ouverture de 2,9 %, jusqu'à ce que son pied touche le sol. Au centre de l'image, le pied et le haut sont sur les mêmes lignes que dans le jeu, et rien ne passe sous le sol.
  - Les pixels restent carrés, à 2 % près (6,98 unités de large, 6,85 de haut).
  - Les images sont entières (décision 3). En hauteur, rien ne bouge : la ligne 127 s'ajoute sous le sol, qui la cache. En largeur, le tour doit se fermer : chaque vue garde son point de départ, tous les 22,5°, et montre 128 pixels au lieu de 127. Un pixel est donc 0,8 % plus étroit, et rien ne se déplace de plus d'un pixel.
- **Écarts assumés.** La console étire ses images sans correction de perspective : au milieu de la hauteur, le décor est jusqu'à 3 pixels plus haut dans le jeu. Ce défaut de la PSX n'est pas recréé. L'horizon courbé est une limite provisoire : l'auteur l'accepte pour l'instant (2026-12-23, « ok pour l'instant on verra plus tard »). Elle est à revoir avec la caméra de combat (morceau 3), et ce n'est pas un choix définitif.
- **Écarté : pied à −28**, peint par-dessus le sol par la couche `Background` du moteur. Le brouillard sature sous la hauteur 0 et dessinait une ligne claire au pied des montagnes.

Les morceaux suivants devront reprendre ce décor : le combat s'étend bien au-delà de 2275 unités. Un moteur moderne offre plusieurs réponses, comme un décor lointain attaché à la caméra. Ce choix appartient au morceau 3.

### 5. L'éclaircissement passe par le brouillard du monde

Le jeu calcule `c × (1 + d / 8192)`, au plus `2c`. Le brouillard linéaire calcule `c + (F − c) × q`, où `q` est la quantité de brouillard. Les deux sont égaux avec `F = k × c` et `q = d / 8192 / (k − 1)`.

- **Réglages** (réponse de l'auteur du 2026-12-23, « OK brouillard ») : `color` est la couleur moyenne du sol, `color_intensity` vaut 8, `start` 0, `end` 8192 et `max_opacity` 1/7. Au-delà de 8192 unités, le brouillard s'arrête au double de la couleur, comme le jeu.
- **Pourquoi 8.** Plus l'intensité est forte, moins le brouillard cache le sol : `q` ne dépasse pas 1/7, donc le motif garde au moins six septièmes de son contraste. Le prototype a mesuré cette valeur (design du changement CasaEngine `add-fog-color-intensity`, « Essai de rendu »). Il finissait à 57344 = 7 × 8192 : même pente, mais sans le plafond du jeu.
- **Montagnes.** Leur teinte est posée une fois à 0x80, la valeur neutre, et le haut de leur image a la couleur du ciel. Leur matériau porte donc `disable_fog`.
- Le ciel est la couleur de fond du monde, qui n'est pas un objet dessiné : il reste intact.
- Le réglage ne dépend plus de la hauteur de la caméra. L'ancienne solution, un brouillard au ras du sol, était juste pour la caméra d'ouverture seulement, et sa couleur bornée à 1 rendait les sols clairs trop ternes (jusqu'à 43 niveaux sur 255 dans l'arène 4).
- **Limite.** Un objet ajouté plus tard, comme un combattant, recevrait ce brouillard couleur du sol : son matériau devra porter `disable_fog`, sauf si le jeu l'éclaircit aussi.
- **Question ouverte.** Même sans brouillard, le motif du sol est moins contrasté que dans le jeu (12,5 contre 17,2 dans l'arène 1). La cause n'est pas étudiée ici.
- Quelques pixels de nuage touchent le haut de l'image dans les arènes 6 et 7. Dans l'arène 8, le bleu du fond (30 sur 31) diffère d'un cran de celui du haut de l'image (31). Ces deux points viennent des fichiers du jeu : ils sont gardés.
- Le jeu utilise la profondeur, le moteur la distance réelle : l'écart est faible sous cet angle de vue.

Alternative écartée : un nouveau réglage du moteur qui multiplie la lumière. Ce serait une exception pour un seul jeu.

### 6. La caméra est une caméra 3D pilotée par une cinématique

- `PerspectiveCameraComponent` : champ vertical `2 × atan(120 / 512)`, soit 0,4606 radian (26,4°).
- `picture_offset` : (0 ; 0,4958). Le centre de projection du jeu est à la ligne 239 et non 120 : (239 − 120) / 240.
- Plan lointain au-delà de 5000, pour voir le côté opposé du décor.
- Une cinématique de démarrage du monde (`StartupCutsceneAssetId`) contient un `CameraShot` : `focus` à la position (0, 352, 0), `eye` relatif au focus, avec une orbite de rayon 1448,6 et de hauteur 600,0. Vitesse : +10,516° par seconde.

**Sens de rotation, calculé.** La vue du jeu (0x800411B4) est `RotMatrix(inclinaison, angle, 0)` (0x800780CC), puis un recul de 1568. En l'inversant, la caméra est à `1448,6 × (sin a, −cos a)` en (x, z) du jeu, soit `(sin a, cos a)` dans CasaEngine. C'est la formule de l'orbite du moteur, avec le même signe. La tâche 1.2 l'a confirmé à l'écran.

Rayon et hauteur viennent de 1568 × cos 22,5° et 1568 × sin 22,5°. La vitesse vient de 6 / 4096 × 360 × 19,942.

L'orbite demande une durée (`seconds`). Elle vaut un nombre entier de tours, 100, soit près d'une heure, dans un `Repeat` sans fin (`count` 0). La reprise se fait au même angle : elle ne se voit pas.

Alternative écartée : `OrbitCameraComponent`. Il ne tourne pas seul ; il faudrait du code de jeu pour le faire avancer.

**Toute la fenêtre (demande de l'auteur, 2026-12-23).** Chaque monde d'arène déclare `"virtual_resolution": { "mode": "Window" }` (`World.UsesWindowResolution`, ADR-0087 et ADR-0300 du moteur). Il n'hérite donc plus du 320×240 en facteur entier du projet, que les menus gardent. La caméra a un champ vertical : la hauteur de l'image ne change pas, et une fenêtre plus large montre plus de décor. Le décor fait le tour complet, donc il couvre toute largeur. En contrepartie, l'horizon courbé (décision 4) se voit plus : au bord, le pied du décor descend de 10 lignes en 4:3 et de 18 lignes en 16:9 (calcul, en lignes de 240). Depuis le 2026-12-24, le bloc porte aussi `"scale_ui": true` (ADR-0429 du moteur) : sans lui, les écrans du combat seraient dessinés à l'échelle 1.

### 7. Constantes contrôlées

`VsExeConstants` reprend le modèle de `TitleExeConstants` : nom, adresse, moitié haute de l'instruction, texte désassemblé. La partie commune aux deux tables est partagée, pas copiée. La table des couleurs est lue comme des données ; chaque composante doit tenir entre 0 et 255.

### 8. Pas de nouvel ADR

Aucune de ces décisions n'ajoute une architecture ou un format. Le lecteur suit l'ADR-0001. L'échelle du monde (décision 2) engage les morceaux suivants : la tâche 5.1 l'enregistre en ADR.

## Risks / Trade-offs

- **Avancer le sous-module peut casser l'écran titre** → la tâche 1.3 est seule dans son commit et rejoue tous les tests du convertisseur.
- **Conflit avec `add-casaengine-project-converter`**, qui attend aussi une version récente du moteur → exécuter les deux changements l'un après l'autre.
- **Le brouillard est une approximation** (il ajoute la lumière de la couleur moyenne, le jeu multiplie chaque pixel) → question 1 de la proposition, puis comparaison visuelle.
- **La vitesse de rotation suppose la cadence visée** → mesure dans l'émulateur (tâche 1.2).
- **Bords de pixels visibles sur les montagnes** (répétition verticale de l'image) → test des coordonnées et contrôle visuel.

## Migration Plan

Rien à migrer. Le projet généré se recrée par une conversion. Pour revenir en arrière, il suffit d'annuler les commits.

## Open Questions

Voir « Questions pour l'auteur » dans `proposal.md`.
