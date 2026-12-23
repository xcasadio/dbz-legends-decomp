# Tasks

## Règle moteur moderne

Toute décision suit cette règle : le jeu et les features s'implémentent comme dans un moteur de jeu moderne (Unity, Unreal, Godot). On ne recrée pas le fonctionnement de la PSX ; on n'ajoute au moteur aucune exception de feature qui ne soit pas « moderne » ; on ne contourne pas les features du moteur dans la DLL gameplay (décision de l'auteur du 2026-12-22).

Chaque tâche cochée correspond à un commit qui inclut la mise à jour de ce fichier. L'icône donne le statut : ⏳ Todo, 🚧 In progress, 🧪 Needs testing, ✅ Done (case cochée), ⚠️ Blocked (question écrite sous la tâche, arrêt).

**Plan approuvé par l'auteur le 2026-12-23**, avec les options recommandées pour les quatre questions de `proposal.md`. Branche : `xcasadio/fighter-sprite-plan`, avec `xcasadio/battle-study` fusionnée au commit `3109d98`.

Commandes, reprises de `add-battle-arena-conversion` :

- `dotnet build custom-tools/DbzLegendsConverter/DbzLegendsConverter.slnx`
- `dotnet build custom-tools/DbzLegendsAnalyser/DbzLegendsAnalyser.slnx`
- `dotnet test` sur `DbzLegendsConverter.Tests` et `PsxFormats.Tests`

## 1. Preuves et socle

- [x] ✅ 1.1 Relire dans Ghidra, en lecture seule, les fonctions et les tables citées par la spec et le design. Chercher aussi un lecteur de l'entrée 13 (0x801019D8). Validation : un tableau « adresse, attendu, trouvé » sous cette tâche. Un écart passe la tâche en ⚠️. Elle demande un serveur ReVa actif et ne bloque pas les tâches 2.
  - Fait (2026-12-23), avec ReVa sur `/VS.EXE`, en lecture seule. Aucun écart :

    | Adresse | Attendu | Trouvé dans Ghidra |
    |---|---|---|
    | 0x8002749C à 0x80027520 | Table de 16 entrées, adresse ou position | `ActivateFighterInSlot` 0x80027340 : entrées 0, 5, 6, 7 et 12, comparées à 0x80000000 |
    | 0x80027450, 0x8002762C | Entrées 15 (palette) et 14 (flux) | Lectures à +0x3C (32 couleurs, une ligne) et +0x38 (flux 0) |
    | 0x8008330E | Table des noms de fichiers | `LoadFighterArchiveForSlot` 0x80026D08 : base + 18 × numéro ; numéros 1 à 38, 36 noms distincts ; l'entrée 0 n'est pas un nom |
    | 0x800478CC | Échelle + 0x249 | `DrawFighterSprite` 0x800477EC passe 0x249 en x et en y |
    | 0x80045AF0, 0x80082E24 | Vue selon l'angle | (caméra + personnage) modulo 4096, divisé par 256 ; table 0, 1, 1, 2, 2, 3, 3, 4, 4, 0x83, 0x83, 0x82, 0x82, 0x81, 0x81, 0 |
    | 0x80055C6C | Vue et miroir | Images à l'entrée `vue`, séquences à l'entrée `7 + vue` ; le bit 0x80 devient un demi-tour autour de l'axe vertical |
    | 0x80102078, 0x801020A0 | Attente | Séquence 0, ligne 3, images 0 et 1 ; si la hauteur n'est pas nulle, 0x801020C4 : séquence 1, ligne 1, images 0 à 3 |
    | 0x800554E8, 0x8005574C | Une durée `d` tient `d + 1` pas | `AnimStreamOp_SelectSpriteFrame` et `AnimStreamOp_AdvanceSpriteFrame` : l'image change quand le compteur passe sous 0 |
    | 0x80052DB4 | Origine 128, coordonnées d'image bord inclus | `DrawSpriteGroup` : position − 0x80, dernière coordonnée = première + taille − 1 |
    | 0x80047A24, 0x8007F7B8 | Ombre | `DrawFighterShadow` : hauteur 0, inclinaison 0xB9C, 0x800 + 0x1000, palette 32000 ; groupe de 32×32 en (8, 168) |
    | 0x8006224C à 0x80062278 | Ombre noire à 50 % | `main` : couleur 0 à zéro, couleurs 1 à 255 à 0x8000, chargées en (0, 500), soit la palette 32000 |
    | 0x80062474 | `VSync(3)` | `main` 0x80062134 |
    | 0x80101D8C | Entrée 12, segments de coup | Même adresse dans les 36 archives ; 9 pointeurs |

  - Entrée 13 (0x801019D8, la même dans les 36 archives) : aucun lecteur trouvé. Ghidra n'a aucune référence. Un balayage
    du code ne trouve ni construction de cette adresse, ni lecture à +0x34 depuis la table d'un personnage. Les dix autres
    lectures à +0x34 du programme sont dans des fonctions d'effets, de son et de bibliothèque. Son rôle reste PROBABLE.
- [x] ✅ 1.2 Dans une session PCSX-Redux, quand l'émulateur est libre, capturer un combattant immobile, au sol et en l'air, sous plusieurs angles. Relever la taille à l'écran, les pieds, l'ombre et la durée d'une boucle. Garder les captures hors de git. Validation : valeurs notées ici. Peut se faire pendant la session prévue avant le morceau 3 ; ne bloque que la tâche 4.2.
  - Fait (2026-12-23), PCSX-Redux sans fenêtre, sur une copie d'une sauvegarde en plein combat (Goku, `GKN.B`). Le
    personnage et la caméra sont maintenus en place ; les valeurs sont les coordonnées que le jeu envoie à l'affichage :

    | Mesure | Attendu (design) | Relevé |
    |---|---|---|
    | Taille, image de 64×64, caméra à 585 | 64×64 pixels (1 pour 1) | 64×64, inclinaison 22,5° comme 8,8° |
    | Taille à 1568 | 23,9 pixels | 24×23 |
    | Pieds au sol, point du sol à la ligne 239 | 3 lignes sous le point, dont 2 affichées | bord bas à 242, soit 3 lignes |
    | Ombre, caméra à 585 | 42 × 6,4 pixels | 43 × 6, identique à 22,5° et 8,8° |
    | Ombre en l'air | reste au sol | oui |
    | Vue | table 0x80082E24 | 15 secteurs sur 16 relevés, aucun écart ; le 16e est la vue de dos, vue à l'angle 0 |
    | Boucle au sol, 2 images | 0,4012 s | 24 images d'écran, soit 0,4012 s ; 12 par image |
    | Boucle en l'air, 4 images | 0,4012 s | 24 images d'écran, soit 0,4012 s ; 6 par image |

  - La cadence réelle est donc la cadence visée dans une scène calme. Le combat chargé n'est pas mesuré.
  - 24 captures, aux 8 angles exacts : au sol, en l'air, et au sol à 8,8°. À l'écran : de dos à 0°, tourné vers la droite
    dans les vues dessinées, vers la gauche dans les miroirs. Elles sont hors de git, dans
    `%TEMP%/fighter-7689d9ce/emu`, pour la tâche 4.2.
- [ ] ⚠️ 1.3 Avancer le sous-module `custom-tools/CasaEngineMonogame` jusqu'à un commit qui contient les trois changements moteur, puis recontrôler leurs formats contre le design (décisions 3 à 7). Validation : les deux builds et tous les tests passent ; l'écran titre et les arènes se chargent comme avant.
  - Bloquée par `add-billboard-animated-sprites`, `add-directional-sprite-animations` et `add-sprite-depth-offset`, non archivés. L'auteur a accordé le troisième le 2026-12-23.

## 2. Lecture du disque

- [x] ✅ 2.1 Écrire `FighterArchiveLoader` dans `PsxFormats` et décrire le format dans `docs/AT_FILE_FORMAT.md`, indexé dans `docs/README.md` (design, décision 1). Validation : tests sur les 36 fichiers (nombre de séquences, mêmes images dans les 5 vues, empreintes des images d'attente comparées à un décodeur écrit à part) ; tests d'un fichier tronqué et d'une image hors taille ; build de `DbzLegendsAnalyser.slnx`.
  - Fait (2026-12-23) : `PsxFormats/FighterArchiveLoader.cs`, format dans `docs/AT_FILE_FORMAT.md`, indexé.
    - `PsxFormats.Tests` : 67 sur 67. Les 1066 séquences ont les mêmes images dans les 5 vues. Les images d'attente des
      36 fichiers ont la même empreinte que celles d'un décodeur Python écrit à part.
    - Images hors taille : 13 dans `BU.B` et 4 dans `DB.B`, toutes dans la séquence 7, refusées une par une ; toutes les
      autres images de ces deux fichiers et de `GKN.B` se décodent.
    - Contrôles négatifs : fichier tronqué, position hors du fichier, adresse hors de `VS.EXE`.
    - Build de `DbzLegendsAnalyser.slnx` : 0 erreur.
- [x] ✅ 2.2 Compléter `VsExeConstants` : échelle, ombre, table des vues, table des noms de fichiers, flux d'attente (design, décision 10). Validation : tests des valeurs du design, d'une instruction modifiée et d'un flux modifié.
  - Fait (2026-12-23) : `VsExeConstants` lit et contrôle l'échelle, l'ombre (groupe, échelle, palette, couleur), les 16
    secteurs de vue, les 38 noms de fichiers et le flux d'attente, comparé octet par octet. `SpriteGroupPart` lit un groupe
    de sprite pour les archives et pour l'ombre ; `EffectPictureLoader` donne l'image qui contient l'ombre.
    - Tests ciblés de `DbzLegendsConverter.Tests` : 78 sur 78 (valeurs du design ; 7 modifications de `VS.EXE` refusées
      en nommant la valeur et l'adresse, dont deux dans le flux). `PsxFormats.Tests` : 70 sur 70.
- [x] ✅ 2.3 Ajouter les 36 archives et `CHR_DATA/EFF_AUTO.B` aux entrées obligatoires (`ConverterInputs`), et lire l'image de l'ombre. Validation : tests d'un fichier manquant dans chaque dossier et d'un fichier tronqué (code de sortie, message, rien d'écrit) ; empreinte de l'image de l'ombre.
  - Fait (2026-12-23) : `CHR_DATA/EFF_AUTO.B` est dans la liste fixe ; les 36 archives sont celles que `VS.EXE` nomme,
    donc aucun nom n'est recopié. `FighterSource` lit tout avant la première écriture et refuse une attente dont les
    durées ne remplissent pas la boucle du jeu (8 pas).
    - Tests ciblés : 106 sur 106. Un fichier manquant (code 2) et un fichier tronqué (code 4) pour `AT1`, `AT2` et
      `CHR_DATA` : le message nomme le fichier, rien n'est écrit. L'image de l'ombre a l'empreinte du décodeur à part.

## 3. Génération

- [x] ✅ 3.1 Écrire pour chaque fichier la planche, sa texture et ses sprites (design, décisions 2 et 9). Validation : tests des pixels relus, des origines, de la séparation entre images, et de l'absence de doublon.
  - Fait (2026-12-23) : `FighterSheet` et `FighterWriter` écrivent `Fighters/<code>/` : 36 planches de 15 images, soit 540
    images, et 900 sprites. En l'air, une même image monte et descend : elle donne plusieurs sprites, avec des origines
    différentes, sur les mêmes pixels. Les noms portent les numéros de l'archive (`gkn-view0-image2-group1`), donc ils ne
    changeront pas quand le morceau 4 ajoutera des séquences.
    - Tests ciblés : 73 sur 73. Chaque pixel est relu dans la planche et comparé à l'archive ; images séparées, toutes
      différentes, transparentes autour ; références résolues par le catalogue.
- [x] ✅ 3.2 Écrire les 360 `.anim2d` (design, décision 3). Validation : tests des durées en secondes, de la boucle et du repère final, relus par le chargeur du moteur.
  - Fait (2026-12-23) : 360 `.anim2d` en boucle, avec un repère final qui répète la dernière image. Tests ciblés : 109 sur
    109. Le lecteur d'animations du moteur les joue pendant deux boucles : chaque image vient au bon moment, 0,2006 s au
    sol et 0,1003 s en l'air, à 0,0001 s près.
- [ ] 🧪 3.3 Écrire les 72 `.directionalAnim2d` (design, décision 4). Validation : test des 8 directions contre la table 0x80082E24 ; un test place la caméra à 16 angles et compare la vue choisie par le moteur à celle du jeu.
  - Écrits (2026-12-23), en attente de l'archivage des changements moteur. 360 jeux et non 72 : la branche commune porte
    dix animations par combattant, et chacune reçoit le sien (décidé sous le mandat d'autonomie, à confirmer à l'essai).
    Aux 16 angles, le moteur choisit la vue de la table 0x80082E24.
- [ ] 🧪 3.4 Écrire l'ombre partagée et les 36 mondes d'aperçu, avec le décalage de profondeur (design, décisions 5 à 8). Validation : tests des mondes relus (références résolues, échelle, mode d'orientation, décalage, ombre au sol) ; un test calcule que les pixels sous l'origine passent devant le sol sur un tour de caméra ; la cinématique passe `CutsceneValidator` ; le projet démarre sur l'écran titre.
  - Écrits (2026-12-23), en attente de l'archivage des changements moteur et de l'œil de l'auteur : l'ombre, les 36 mondes
    d'aperçu, et un duel, `Fighters/fighter-duel.world`, pour l'essai de l'auteur : `gkn` et `ghn` face à face dans
    l'arène 4, animés au repos (design, décisions 7 et 8 ; décidé sous le mandat d'autonomie, à confirmer à l'essai).
  - Le décalage de profondeur du plan ne suffisait pas : la visée des pieds est plus rasante que l'inclinaison de la
    caméra. Il est calculé sur l'angle de visée du combattant le plus éloigné. Avec un décalage nul, le test échoue.
  - Commit commun avec 3.3 : les mondes et leurs tests s'appuient sur les jeux directionnels.
- [x] ✅ 3.5 Garder les images entières, dernière ligne et dernière colonne comprises (décision de l'auteur, « OK audit », 2026-12-23 ; design, décision 2). Validation : compte refait sur toutes les images converties ; pixels regardés ; tests de la taille, des pixels et des bords, avec un contrôle négatif.
  - Fait (2026-12-23) : 79 des 900 sprites ont des pixels dans la dernière ligne et 4 dans la dernière colonne, soit 33
    images différentes sur 540. Tous appartiennent au dessin : aucune image n'est coupée. Origines inchangées.
    - `DbzLegendsConverter.Tests` : 383 sur 383.

## 4. Vérification

- [ ] ⚠️ 4.1 Lancer une conversion complète et ouvrir d'abord le monde de `gkn`, puis les 35 autres, dans l'éditeur, puis Play. Validation : aucune erreur de chargement, un tour complet sans clignotement ni pied coupé, temps de conversion et de chargement notés, `git status` propre. La tâche reste 🧪 tant que l'auteur n'a pas vu les personnages.
  - Bloquée par la tâche 3.4.
- [ ] ⚠️ 4.2 Comparer la taille, les vues, les durées et l'ombre aux captures de la tâche 1.2. Validation : écarts notés ici, dans la limite de la spec.
  - Bloquée par les tâches 1.2 et 4.1.

## 5. Documentation et fin

- [ ] ⚠️ 5.1 Mettre à jour `docs/DBZ_LEGENDS_CONVERTER.md` (entrées, sorties, mondes d'aperçu) et enregistrer la décision 11 du design en ADR (skill `adr`). Validation : liens vérifiés, index à jour.
  - Fait en partie (2026-12-23) : ADR-0005, indexé ; `docs/DBZ_LEGENDS_CONVERTER.md` décrit les entrées, les planches, les
    sprites et les animations d'attente. Liens vérifiés.
  - Bloquée par les tâches 3.3 et 3.4 : restent les jeux directionnels, l'ombre et les mondes d'aperçu.
- [ ] ⚠️ 5.2 Lancer les deux builds, tous les tests et `openspec validate --all`, puis faire vérifier le changement par l'agent `verifier`. Validation : sorties et verdict notés ici.
  - Bloquée par la tâche 4.1.
