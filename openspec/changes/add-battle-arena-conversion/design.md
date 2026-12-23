# Design

## Context

Le convertisseur produit déjà l'écran titre. Il écrit ses assets avec le code de CasaEngine (`CasaEngine.EditorServices`), sans format recopié. Ce changement ajoute les 8 arènes.

Les API moteur citées ont été lues dans CasaEngineMonogame à `5ad7c518a`, qui est `origin/main` au 2026-12-23. Le sous-module de ce dépôt est épinglé sur `a9ee85c17`, plus ancien : il n'a ni le brouillard ni `CameraShot`.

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

Couleurs de fond (R, V, B), lues à 0x80082C30, données ici pour les tests :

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

Aucun facteur d'échelle. L'axe Y du jeu pointe vers le bas : le convertisseur change son signe. Le sens de Z et de la rotation est fixé par la tâche 1.2, puis noté ici.

Pourquoi : les tailles des personnages, les vitesses et les portées des morceaux suivants se liront sans conversion.

### 3. Le sol est un seul maillage

Un `.staticModel` carré, à la hauteur 0, avec des coordonnées d'image qui se répètent tous les 512 unités. Le matériau est `UnlitTexture`, avec l'échantillonneur `PointWrap` (`MaterialBase.cs:411`). Le demi-côté est 3072 (0xC00), l'étendue de la grille du jeu : il dépasse le rayon des montagnes.

Alternative écartée : une grille qui suit la caméra, comme le jeu. C'était une contrainte de la console.

### 4. Les montagnes sont un cylindre fixe

Un second `.staticModel`, sans fond ni couvercle, visible de l'intérieur. Le convertisseur place les deux vues côte à côte dans une image de 256×128, répétée 8 fois.

- **Rayon : 2281,7 unités.** Dans le jeu, un tour fait défiler 2 × 7168 = 14336 unités ; divisé par 2π, cela donne ce rayon. Les pixels gardent leur forme carrée, 7 unités de côté.
- **Alternative : 2520 unités**, la distance du jeu. Les pixels seraient étirés de 10 % en largeur.
- Écart accepté : vues depuis la caméra d'ouverture, les montagnes sont environ 6 % plus proches que dans le jeu (3730 unités au lieu de 3969 au centre de l'image). La comparaison de la tâche 4.2 tranche ; le rayon est une seule constante du générateur.

Les morceaux suivants devront reprendre ce décor : le combat s'étend bien au-delà de 2281 unités. Un moteur moderne offre plusieurs réponses, comme un décor lointain attaché à la caméra. Ce choix appartient au morceau 3.

### 5. L'éclaircissement passe par le brouillard du monde

Le jeu calcule `c × (1 + d / 8192)`. Le brouillard linéaire calcule `c + (F − c) × d / 8192` avec un début à 0 et une fin à 8192. Les deux sont égaux quand `F = 2c`. Le convertisseur prend donc pour `F` le double de la couleur moyenne du sol, borné à 1 par composante.

- Le brouillard touche aussi les montagnes. Le jeu aussi leur donne la lumière du sol lointain.
- Le ciel est la couleur de fond du monde, qui n'est pas un objet dessiné : il reste intact.
- Écart accepté : les détails lointains perdent un peu de contraste.
- Le jeu utilise la profondeur, le moteur la distance réelle : l'écart est faible sous cet angle de vue.

Alternative écartée : un nouveau réglage du moteur qui multiplie la lumière. Ce serait une exception pour un seul jeu.

### 6. La caméra est une caméra 3D pilotée par une cinématique

- `PerspectiveCameraComponent` : champ vertical `2 × atan(120 / 512)`, soit 0,4606 radian (26,4°).
- `picture_offset` : (0 ; 0,4958). Le centre de projection du jeu est à la ligne 239 et non 120 : (239 − 120) / 240.
- Plan lointain au-delà de 5000, pour voir le côté opposé du décor.
- Une cinématique de démarrage du monde (`StartupCutsceneAssetId`) contient un `CameraShot` : `focus` à la position (0, 352, 0), `eye` relatif au focus, avec une orbite de rayon 1448,6 et de hauteur 600,0. Vitesse : 10,516° par seconde, avec le signe trouvé par la tâche 1.2.

Rayon et hauteur viennent de 1568 × cos 22,5° et 1568 × sin 22,5°. La vitesse vient de 6 / 4096 × 360 × 19,942.

L'orbite demande une durée (`seconds`). Elle vaut un nombre entier de tours, 100, soit près d'une heure, dans un `Repeat` sans fin (`count` 0). La reprise se fait au même angle : elle ne se voit pas.

Alternative écartée : `OrbitCameraComponent`. Il ne tourne pas seul ; il faudrait du code de jeu pour le faire avancer.

### 7. Constantes contrôlées

`VsExeConstants` reprend le modèle de `TitleExeConstants` : nom, adresse, moitié haute de l'instruction, texte désassemblé. La partie commune aux deux tables est partagée, pas copiée. La table des couleurs est lue comme des données ; chaque composante doit tenir entre 0 et 255.

### 8. Pas de nouvel ADR

Aucune de ces décisions n'ajoute une architecture ou un format. Le lecteur suit l'ADR-0001. L'échelle du monde (décision 2) engage les morceaux suivants : la tâche 5.1 l'enregistre en ADR.

## Risks / Trade-offs

- **Avancer le sous-module peut casser l'écran titre** → la tâche 1.3 est seule dans son commit et rejoue tous les tests du convertisseur.
- **Conflit avec `add-casaengine-project-converter`**, qui attend aussi une version récente du moteur → exécuter les deux changements l'un après l'autre.
- **Le brouillard est une approximation** → question 1 de la proposition, puis comparaison visuelle.
- **La vitesse de rotation suppose la cadence visée** → mesure dans la session d'émulateur (tâche 1.2).
- **Bords de pixels visibles sur les montagnes** (répétition verticale de l'image) → test des coordonnées et contrôle visuel.

## Migration Plan

Rien à migrer. Le projet généré se recrée par une conversion. Pour revenir en arrière, il suffit d'annuler les commits.

## Open Questions

Voir « Questions pour l'auteur » dans `proposal.md`.
