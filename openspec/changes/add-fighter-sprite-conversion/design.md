# Design

## Context

Le convertisseur écrit déjà l'écran titre et les arènes avec le code de CasaEngine (`CasaEngine.EditorServices`). Ce changement ajoute les personnages.

Les API moteur ont été lues dans `ce-battle-plans` et `ce-directional`, où les deux changements moteur sont en cours. Leur forme finale est à recontrôler (tâche 1.3).

### Format d'une archive AT

Le premier mot donne la position d'une table de 16 entrées. Une valeur supérieure ou égale à 0x80000000 est une adresse dans `VS.EXE` ; sinon, c'est une position dans le fichier. Preuve : `ActivateFighterInSlot`, 0x8002749C à 0x80027520, 0x80027450 et 0x8002762C.

| Entrée | Contenu | Utilisée ici |
|---|---|---|
| 0 à 4 | Images LZSS, 4 bits par pixel, une table par vue | Oui |
| 5 | Groupes : position, taille, palette, rotation, échelle | Oui |
| 6 | Durées, une ligne par rythme | Oui |
| 7 à 11 | Séquences, une table par vue | Oui |
| 12 | Segments de coup (0x80101D8C) | Non, morceau 4 |
| 13 | Table commune 0x801019D8, rôle PROBABLE | Non |
| 14 | Flux d'animation | Contrôle de l'attente seulement |
| 15 | Palette de 32 couleurs | Les 16 premières |

Une séquence est un nombre d'images sur un octet, puis trois octets par image : groupe, image, segment de coup. Tous les groupes utilisés ont une seule partie, sans rotation, à l'échelle 1.

### Valeurs du jeu

| Donnée | Valeur | Adresse | Niveau |
|---|---|---|---|
| Échelle d'un sprite | (0x1000 + 0x249) / 0x1000 = 1,1428 unité par pixel | 0x800478CC | CERTAIN |
| Vue selon l'angle | 0, 1, 1, 2, 2, 3, 3, 4, 4, puis miroirs 3, 3, 2, 2, 1, 1, puis 0 | 0x80082E24, lue par 0x80045AF0 | CERTAIN |
| Attente au sol | Séquence 0, ligne 3 : 2 images de 4 pas | 0x80102078 | CERTAIN |
| Attente en l'air | Séquence 1, ligne 1 : 4 images de 2 pas | 0x80102078, test 0x801020A0 | CERTAIN |
| Cadence | 59,826 / 3 = 19,942 pas par seconde | 0x80062474 | CERTAIN pour la cadence visée, PROBABLE pour la cadence réelle |
| Ombre, image | 32×32, u = 8, v = 168 | Groupe 0x8007F7B8 | CERTAIN |
| Ombre, échelle | 0x1800 / 0x1000 = 1,5, donc 48 unités | `DrawFighterShadow` 0x80047A24 | CERTAIN |
| Ombre, inclinaison | 0xB9C = 261,2°, fixe à l'écran | `DrawFighterShadow` | CERTAIN |
| Ombre, couleur | Noir à 50 % | 0x8006224C à 0x80062278 | CERTAIN |

Une durée `d` tient l'image `d + 1` pas. L'image au sol dure donc 4 / 19,942 = 0,2006 s, celle en l'air 0,1003 s. Les deux boucles durent 0,4012 s.

## Goals / Non-Goals

**Goals:**

- Voir les 36 fichiers de personnages, animés, sous 8 angles.
- Garder les pixels et les 5 vues d'origine (décision de l'auteur, étude §8).
- Fixer l'échelle et l'orientation que les morceaux suivants gardent.

**Non-Goals:**

- Recopier l'affichage PSX : tri des polygones, envoi des images en mémoire vidéo, interpréteur de flux.
- Les éléments hors périmètre de la proposition.

## Decisions

### 1. Un lecteur `FighterArchiveLoader` dans `PsxFormats`

Il reçoit les octets d'une archive et l'image de `VS.EXE`, car certaines entrées y pointent. Il rend les séquences des 5 vues, les groupes, les durées, la palette et, à la demande, une image décodée. Il réutilise `LzssDecompressor` et `PsxImageDecoder`.

Le nombre de séquences n'est écrit nulle part dans le fichier. Le lecteur le déduit de la place occupée par les tables, et les tests le comparent à cette liste :

| Séquences | Fichiers |
|---|---|
| 26 | BT |
| 27 | SVN |
| 28 | GHN, GT, KL, NP, SIX, TRC, TRF, DB, GES, GW, TRA |
| 29 | ETN, GHC, GSM, FB, GD, JR |
| 30 | BU, CL, SB, GKS, VT |
| 31 | GKN, PC, S3, VGS, NIN, RC, TWN, VG, VGI |
| 32 | FZ |
| 35 | GX, SS |

Une image dont la taille ne correspond pas n'est refusée que si elle est demandée. C'est le cas de 17 images de la séquence 7 de `BU.B` et `DB.B`, qu'aucun flux décodé ne lance.

Alternative écartée : un lecteur dans le convertisseur. L'ADR-0001 place les lecteurs partagés dans `PsxFormats`.

Règle moderne : simple lecture de fichier, à la conversion.

### 2. Une planche par personnage, avec les images entières

- Une seule texture par fichier, avec 30 images au plus. Un pixel transparent les sépare.
- Une image affichée deux fois n'est écrite qu'une fois.
- Un sprite montre l'image entière (décision de l'auteur, « OK audit », 2026-12-23). La console n'en affichait pas la dernière ligne ni la dernière colonne, alors qu'elles appartiennent au dessin (preuve ci-dessous).
- L'origine du sprite est le point du sol sous le personnage : (128 − x, 128 − y), avec x et y lus dans le groupe.
- Garder ces pixels ne décale rien : l'origine se compte depuis le coin en haut à gauche, et l'échelle reste d'un pixel pour un pixel.

Preuve, relevée le 2026-12-23 sur les images que le convertisseur lit pour l'attente :

| | Total | Pixels dans la dernière ligne | Pixels dans la dernière colonne |
|---|---|---|---|
| Sprites d'attente (le compte de l'audit) | 900 | 79 | 4 |
| Images d'attente différentes | 540 | 29 | 4 |

- Les 33 bords ont été regardés un par un, agrandis. La dernière ligne est la pointe d'un pied ou d'une queue, souvent son contour foncé. La dernière colonne est le bout de la cape de `BU.B` (images 0 et 1 des vues 0 et 4). Aucun défaut : ni morceau d'un dessin voisin, ni trait parasite.
- La décision vaut donc pour toute la famille, et la conversion n'a besoin d'aucun critère.
- Un test garde cette preuve pour les images à venir. Il refuse, sur ces deux bords, un petit morceau séparé du dessin, ou plus d'un pixel sans voisin vers l'intérieur. Contrôle négatif : une ligne blanche comme celle sous le copyright de l'écran titre, et un morceau de dessin voisin, sont trouvés sur chaque bord.

Règle moderne : une planche de sprites est l'organisation habituelle d'un moteur 2D.

### 3. Des durées en secondes

Chaque `.anim2d` a une piste d'images à paliers et le mode `Loop`. Le moteur prend la durée au dernier repère : le convertisseur ajoute donc un repère final, qui répète la dernière image. Aucune donnée n'est comptée en images de la console.

Le déplacement et la caméra restent fluides, à la fréquence de l'écran. Seul le dessin change par paliers, comme l'auteur l'a demandé.

Règle moderne : une animation de sprite datée en secondes.

### 4. Huit directions par animation

L'avant d'une entité CasaEngine est −Z. L'angle 0 du moteur place la caméra devant le personnage, et 90° à sa gauche.

| Angle moteur | Vue du jeu | Miroir |
|---|---|---|
| 0° | 4 (face) | – |
| 45° | 3 | Oui |
| 90° | 2 (profil) | Oui |
| 135° | 1 | Oui |
| 180° | 0 (dos) | – |
| 225° | 1 | – |
| 270° | 2 | – |
| 315° | 3 | – |

- Les images regardent vers la droite. Preuve : le sens des segments de coup, comparé à la table 0x80082E24.
- Le moteur choisit la direction la plus proche. Cela donne les mêmes secteurs de 45° que le jeu.
- La direction 0° est écrite en premier : le moteur s'en sert pour la logique. Les coups du morceau 4 ne dépendront donc pas de la caméra.
- Écart accepté : le jeu mesure l'angle depuis la direction du regard, le moteur depuis la position de la caméra (décision de l'auteur dans `add-directional-sprite-animations`). Les deux sont égaux au centre de l'image.

Règle moderne : le jeu d'animations directionnel du moteur fait le choix, sans code de jeu.

### 5. Un sprite parallèle à l'écran

Le jeu dessine le personnage parallèle à l'écran (0x800477EC, puis 0x80052DB4). Le composant utilise donc `FaceCamera`, avec l'échelle 1,1428.

Alternative écartée : `FaceCameraUpright`, qui garde le sprite vertical. Vu à 22,5°, le personnage perdrait 8 % de hauteur par rapport au jeu.

Règle moderne : mode de sprite courant, fourni par le moteur.

### 6. Les pieds devant le sol : `add-sprite-depth-offset`

**Le problème.** Le bas du dessin descend sous le point du sol : c'est normal pour un sprite vu d'en haut. Avec un test de profondeur, ces pixels sont sous le sol, qui les cache. La console n'a pas de test de profondeur.

| Animations | Pixels sous l'origine, au plus | En unités |
|---|---|---|
| Attente au sol, `GKN.B` | 2 | 2,3 |
| Attente au sol, tous (`NP.B`, vue 2) | 8 | 9,1 |
| Toutes les séquences (`GW.B`) | 26 | 29,7 |

**Le besoin moteur.** Une propriété de `AnimatedSpriteComponent` et de `StaticSpriteComponent`, en unités du monde, 0 par défaut. Elle rapproche le sprite de la caméra pour le test de profondeur seulement. L'image à l'écran et la position de l'entité ne changent pas. Le moteur fait déjà ce calcul en interne pour séparer les parties d'un sprite (`SpriteDepthStep`).

Écart à combler, avec une caméra à la distance D et un plan proche de 16 :

| Pixels sous l'origine | Inclinaison | D = 585 | D = 1568 | D = 3000 |
|---|---|---|---|---|
| 8 | 22,5° | 21,3 unités | 21,8 | 21,9 |
| 8 | 8,8° | 53,6 | 56,9 | 57,9 |
| 26 | 22,5° | 63,9 | 68,6 | 70,1 |
| 26 | 8,8° | 144,5 | 171,0 | 180,4 |

En unités du monde, l'écart dépend peu de la distance. Une seule valeur par personnage suffit donc pour une inclinaison donnée. Elle ne dépasse jamais hauteur / tan(inclinaison).

**Pourquoi `depth_bias` ne suffit pas.** Le moteur a déjà un `depth_bias` et un `slope_scale_depth_bias`, sur les matériaux (`docs/engine/material-depth-bias.md`). On pourrait s'en servir pour reculer le sol. Le calcul écarte les deux termes, avec un plan proche de 16 et un plan lointain de 8192.

*Terme constant.* Il s'ajoute à la profondeur enregistrée, qui n'est pas proportionnelle à la distance. La valeur nécessaire change donc beaucoup avec la distance :

| Cas, à 22,5° | D = 585 | D = 1568 | D = 3000 |
|---|---|---|---|
| 8 pixels | 0,00103 | 0,000144 | 0,0000393 |
| 26 pixels | 0,00336 | 0,000468 | 0,000128 |

Une valeur réglée pour D = 585 recule trop le sol lointain :

| Réglage | Recul à 585 | à 1568 | à 2281 | à 3730 |
|---|---|---|---|---|
| 8 pixels | 23 unités | 176 | 393 | 1182 |
| 26 pixels | 82 | 768 | 2090 | 13 369 |

Le sol ne cacherait plus ce qui est derrière lui ou dessous, comme le bas des montagnes, à 2281 unités du centre. De plus, l'unité de ce terme change selon la carte graphique et la plateforme : la documentation mesure environ 2 sur DesktopGL et 0,5 sur WindowsDX.

*Terme de pente.* Une valeur `k` recule le sol de `k` lignes d'écran. Il faut donc autant de lignes que les pieds en occupent sous l'origine :

| Cas | Écran | D = 585 | D = 1568 | D = 3000 |
|---|---|---|---|---|
| 8 pixels | 240 lignes | 8,0 | 3,0 | 1,6 |
| 8 pixels | 1080 lignes | 36,0 | 13,4 | 7,0 |
| 26 pixels | 1080 lignes | 117,0 | 43,7 | 22,8 |

La bonne valeur dépend de la distance et de la taille de la fenêtre. Aucune valeur fixe ne convient.

*Dans les deux cas*, le réglage est sur le sol et non sur le personnage. Il change le sol pour tous les autres objets, et il faudrait le répéter sur chaque surface. Les deux termes sont donc écartés.

**Valeur écrite par ce changement** (corrigée le 2026-12-23, avec le moteur livré). Pour chaque combattant d'un monde : hauteur sous l'origine × 1,1428 / sin(a), plus 1 unité pour passer devant l'ombre. `a` est le plus petit angle sous lequel la caméra voit le sol sous un combattant. Ce n'est pas l'inclinaison de la caméra : le centre de la vue est tout en bas de l'image, donc le regard vers les pieds est plus rasant (8,8° au lieu de 16,9° pour le duel). La première version prenait tan(22,5°) et aurait coupé les pieds. Le calcul est dans `FighterWorldWriter.DepthOffset` ; le vol le refera pour sa caméra mobile.

Alternative écartée : relever l'image. Le personnage flotterait au-dessus de son ombre et ne serait plus au cadrage du jeu.

Règle moderne : fonction générique et courante, sans rien de propre à DBZ Legends.

### 7. L'ombre est un disque posé sur le sol

- Sprite statique horizontal, dans le mode `World`, de 48 unités de côté, noir à 50 %, à la hauteur 0.
- Le même petit décalage de profondeur évite qu'elle se mélange avec le sol. Il est de 1 unité, plus faible que celui du personnage.
- L'image vient de `CHR_DATA/EFF_AUTO.B`, données LZSS à la position 0xA0. Elle est partagée par tous les personnages. C'est bien un disque, contrôlé par décodage.
- Réglages : mélange `AlphaBlend`, translucide.
- Écart accepté, question 3 : le jeu garde un aplatissement fixe à l'écran, de 7,3 unités de haut. Il correspond à un disque au sol vu à 8,8°.

Règle moderne : ombre en disque au sol, solution courante pour des sprites. L'inclinaison fixe de la console n'est pas reprise.

### 8. Un monde d'aperçu par fichier, et un duel

- Le décor réutilise les modèles de l'arène 1, sans les copier.
- Le personnage au sol est à x = −60. Le même, en l'air, est à x = +60 et à 100 unités de haut. Chacun a son ombre.
- La caméra reprend le champ de l'arène et tourne à 10,516° par seconde, avec une cinématique partagée. Elle est à 585 unités, inclinée de 22,5° : un pixel de sprite y vaut un pixel d'une image de 240 lignes. Elle vise un point 80 unités sous le sol, parce que le centre de la vue est en bas de l'image. Elle part devant le personnage.
- Les positions et la distance sont des choix d'aperçu, pas des valeurs du jeu.
- **Le duel** (`Fighters/fighter-duel.world`, demandé par le coordinateur, sous le mandat de l'auteur du 2026-12-23) : `GKN` et `GHN` dans l'arène 4, celui qui a été mesuré dans l'émulateur. Les places, (160, 0, 0) et (−160, 0, 0), et le cadrage sont ceux du jeu au début d'un combat : distance 1024, inclinaison 16,9°, cible 120 unités sous le sol, joueur à gauche. Tout est lu dans `VS.EXE` par `BattleFlightConstants`. Seule la rotation continue de la caméra est un choix, pour montrer tous les angles.
- Aucun déplacement ici : il appartient à `add-battle-flight`.
- Le projet continue de démarrer sur l'écran titre.

Règle moderne : des mondes ordinaires, sans code de jeu.

### 9. Des noms tirés des fichiers

Les assets vont dans `Fighters/<code>/`, avec le code du fichier en minuscules : `gkn`, `vg`, `bu`. Les animations s'appellent `idle-ground` et `idle-air`. Aucun nom de personnage n'est inventé. Les 38 numéros du jeu seront reliés aux fichiers au morceau 6.

### 10. Constantes contrôlées

`VsExeConstants` reçoit l'échelle, les valeurs de l'ombre, la table des vues et celle des noms de fichiers. Les instructions attendues sont contrôlées, comme pour les arènes. Le convertisseur contrôle aussi le début du flux 0 : si l'attente n'utilise pas les séquences et les rythmes attendus, il s'arrête.

### 11. Un ADR

L'orientation, l'échelle et le choix « sprites directionnels et ombre au sol » engagent tous les morceaux suivants. La tâche 5.1 les enregistre dans un ADR.

## Risks / Trade-offs

- **Les trois changements moteur sont livrés mais pas archivés** (`e0cd0e080`) → les tâches qui en dépendent restent 🧪.
- **Le sprite passe devant un objet plus proche que son décalage** : dans le duel, 16 unités pour `GKN` et 46 pour `GHN` ; 45 au plus dans les aperçus → sans effet ici ; à revoir au morceau 3.
- **Clignotement à la limite entre deux angles** → contrôle visuel sur un tour complet (tâche 4.1).
- **Temps de chargement** → mesuré dans la tâche 4.1.
- **Durées fondées sur la cadence visée** → une seule constante à changer après la mesure prévue avant le morceau 3.
- **Ghidra n'a pas été consulté** → tâche 1.1.

## Migration Plan

Rien à migrer. Le projet généré se recrée par une conversion.

## Open Questions

Voir « Questions pour l'auteur » dans `proposal.md`.
