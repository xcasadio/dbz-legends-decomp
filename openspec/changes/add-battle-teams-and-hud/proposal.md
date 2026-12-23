# Proposal

## Règle moteur moderne

Toute décision suit cette règle : le jeu et les features s'implémentent comme dans un moteur de jeu moderne (Unity, Unreal, Godot). On ne recrée pas le fonctionnement de la PSX ; on n'ajoute au moteur aucune exception de feature qui ne soit pas « moderne » ; on ne contourne pas les features du moteur dans la DLL gameplay (décision de l'auteur du 2026-12-22).

Texte de l'auteur : « il faut implémenter le jeu et les features comme si on le faisait dans un moteur de jeu moderne (Unity, Unreal, Godot). On ne recrée pas le fonctionnement de la PSX, on ne rajoute pas au moteur d'exception de feature qui ne soit pas "moderne", et on ne contourne pas les features du moteur dans la DLL gameplay. »

Les durées sont en secondes. Le résultat est le même à 30, 60 et 144 images par seconde.

## Why

Le mode VS oppose deux équipes de trois. Il manque ce qui relie les combattants entre eux : les équipes, le changement de combattant, la jauge POWER BALANCE, la fin du combat et l'affichage. C'est la partie E du mandat de l'auteur du 2026-12-23 (faire tout le mode VS sans validation plan par plan).

## Faits vérifiés

Adresses de `VS.EXE`. « Ghidra » : décompilation relue en lecture seule le 2026-12-23. « Transcription » : code C# de la branche `xcasadio/remove-psxram-class`, qui n'est pas fusionnée ici. Un pas du jeu dure 1 / 19,942 s, soit 0,0501 s.

| Fait | Preuve | Niveau |
|---|---|---|
| Six combattants au plus, places 0 à 2 contre 6 à 8. Ils entrent tous ensemble. **Le mode VS n'a pas de réserve.** | 0x8005CBE0, 0x800511A8, 0x80026D98 ; transcription | CERTAIN |
| Santé 1600, ki 16000 pour tous. Positions : équipe 1 en x = 160, équipe 2 en x = −160, z = 0, ∓100, ±100 | 0x80083D72, 0x80083DBA ; octets du fichier | CERTAIN |
| Cibles de départ : chacun vise la place d'en face | 0x800596E4, 0x80059758 ; transcription | CERTAIN |
| L1/L2 : combattant suivant ou précédent. R1/R2 : cible suivante ou précédente. **C'est l'inverse pour le joueur 2.** | 0x80057064 ; Ghidra | CERTAIN |
| La cible appartient à chaque combattant. Contre l'IA, l'équipe 2 ne change de combattant actif que sur un K.-O. | 0x80055F94 ; Ghidra | CERTAIN |
| POWER BALANCE : de −30000 à +30000, apports de l'équipe 1 en plus, de l'équipe 2 en moins | 0x80055F94 ; Ghidra | CERTAIN |
| **Le multiplicateur va à l'équipe la moins nombreuse** : × 5/4 à 1 contre 3, × 2 à 2 contre 3, × 6/4 à 1 contre 2 | 0x80055FE4 à 0x80056274 ; Ghidra | CERTAIN |
| Jauge pleine : la super attaque part du combattant actif de l'équipe gagnante. Si une santé est à 0, le K.-O. passe d'abord. Après la scène, la jauge revient à 0. | 0x800563F8, 0x800565FC, 0x8005CF78 ; Ghidra | CERTAIN |
| **K.-O. : 64 pas, soit 3,21 s.** Tout le monde est suspendu et la jauge est gelée. | 0x8005A688, 0x80056C64 ; Ghidra | CERTAIN |
| Après un K.-O., le premier coéquipier restant devient actif. Ceux qui visaient le vaincu visent l'adversaire actif. | 0x8005A5B0, 0x8005769C ; Ghidra | CERTAIN |
| START lance le combat, puis met en pause. Pas de pause pendant l'ouverture ni pendant une super attaque. | 0x80056358, 0x80062B5C ; Ghidra | CERTAIN |
| Résultat rendu au menu : 3, 4 ou 5 selon le mode et le gagnant | 0x800578E0 ; transcription | CERTAIN |
| `FACE.B` : 38 têtes, 3 dessins de 48×48 chacune | fichier décodé et regardé | CERTAIN |
| `OV_CHR_A.B` : cadre de panneau, barres, « CONNECT », lettres de « HiCONNECT », chiffres, « PAUSE », cadre de la jauge « POWER BALANCE » | fichier décodé et regardé ; ordre des lettres à 0x80084220 | CERTAIN |
| Musique : séquence tirée de 8 à 15 | 0x8005D6EC ; `docs/BATTLE_SOUND_STUDY.md` de la branche des sons | CERTAIN |

**Trois corrections à `docs/CASAENGINE_BATTLE_STUDY.md`** :

- le K.-O. dure 64 pas et non 128. La valeur 128 ne sert que si le combat n'est pas lancé ;
- le multiplicateur n'aide pas l'équipe en surnombre, mais l'autre ;
- les boutons L et R du joueur 2 sont inversés.

## Points non prouvés

- **PROBABLE** : le deuxième dessin de `FACE.B` est celui du combattant touché, le troisième celui de l'attaque. Les bits 0x7F00 et 0x200FF choisissent le dessin (0x80055F94). Le second groupe contient les bits lus pour l'apport d'une attaque (0x8004E108).
- **PROBABLE** : la rampe de volume avance d'un cran par pas du jeu. Elle compte 16 crans au lancement et 40 au départ d'une super attaque (0x8005E1EC).
- **INCONNU** : la troisième valeur de départ (10000 sur 20000). Elle n'est ni convertie ni affichée.
- **INCONNU** : l'usage des dessins « OVER » et « CHAIN ». Ils ne sont pas utilisés.
- **Aucune annonce trouvée** : ni voix d'arbitre, ni texte de victoire, ni revanche dans le code lu de `VS.EXE`.

## Décisions prises sous le mandat

| N° | Décision | Raison |
|---|---|---|
| M1 | La longueur du K.-O., le multiplicateur et les boutons suivent le code relu, pas l'étude | Le code est la preuve |
| M2 | Les boutons L agissent sur l'équipe de gauche de l'écran, les boutons R sur celle de droite, pour les deux joueurs | Cela donne exactement l'inversion du joueur 2, avec une seule configuration de touches |
| M3 | Deux K.-O. à moins de 0,05 s sont simultanés et traités ensemble | Un pas du jeu. Sans ce délai, le résultat dépendrait de la cadence |
| M4 | Si les deux équipes tombent ensemble, celle que POWER BALANCE favorise gagne. À zéro exact, l'équipe 1 gagne | Le jeu donne la victoire à l'équipe 1, par l'ordre de lecture des places. La jauge est une règle visible ; il n'existe pas de résultat nul |
| M5 | Après une super attaque, les deux équipes repartent ensemble | Le jeu libère l'équipe 2 0,75 s plus tard, seulement à cause du compteur de la scène |
| M6 | La musique est tirée au hasard de 8 à 15 à chaque combat | C'est ce que le code veut faire. La 8 revient toujours faute de vraie source de hasard |
| M7 | Un panneau de fin montre l'équipe gagnante et propose « REMATCH » et « FIGHTER SELECT » | Le jeu quitte sans rien annoncer. Un jeu de combat moderne propose la revanche |
| M8 | La pause ouvre un petit menu : « RESUME », « REMATCH », « FIGHTER SELECT » | Le jeu n'affiche que « PAUSE ». Le dessin est gardé |
| M9 | Aucune voix d'annonce n'est ajoutée | Aucune n'est prouvée ; en choisir une serait inventer |
| M10 | Le meilleur enchaînement compte les équipes jouées par un humain, ou les deux si l'IA joue seule | Contre l'IA, le jeu compte aussi un seul adversaire, la place 6, ce qui ressemble à une erreur de borne |
| M11 | Les barres et les panneaux bougent en continu, avec les vitesses du jeu en secondes | Aucun effet du pas de la console |
| M12 | Sur un écran large, les panneaux restent collés aux bords et la jauge au centre | Usage courant ; le jeu est en 4:3 |

Aucune question ne reste pour l'auteur.

## What Changes

- **Convertisseur** : lecteurs de `FACE.B` et d'`OV_CHR_A.B` dans `PsxFormats`, images et sprites de l'affichage, données des règles, écrans et monde de combat.
- **Règles** : équipes, combattant actif, cible, POWER BALANCE, K.-O., victoire et départage, dans des classes sans affichage pilotées par un `GameplayMode`.
- **Déroulement** : ouverture, combat, pause, super attaque, fin, revanche ou retour.
- **Affichage** : panneaux, jauge centrale, compteur et meilleur enchaînement, pause et fin, en écrans `.uiscreen` liés aux données.
- **Musique** : tirage, volume selon la phase, retour après une super attaque.
- **Trois sortes de combat** : deux joueurs, un joueur contre l'IA, IA contre IA.

## Dépendances

### Autres parties du mode VS

| Partie | Ce que E attend | En attendant |
|---|---|---|
| `add-battle-flight` | combattant qui vole, caméra, passage de 4 s après START | règles testées sans monde |
| A `add-fighter-melee-combat` | santé, dégâts, enchaînement, montant de chaque apport, source d'ordres | événements simulés dans les tests |
| C `add-fighter-ai` | ordres des combattants sans joueur | combattants immobiles |
| D `add-battle-super-scenes` | scène, puis signal de fin | courte pause, puis jauge à zéro, sans dégâts |
| F `add-vs-character-select` | configuration du combat, retour au menu | configuration par défaut en données |
| `add-battle-sound-conversion` | musiques et bruitages convertis | combat muet |

La partie B n'est pas nécessaire. Ses attaques passent par les événements de A.

### CasaEngine

| Besoin | Changement | État |
|---|---|---|
| Schémas de données inscrits par le plugin | `add-plugin-data-schema-registration` | non archivé |
| Vol, caméra de groupe, sprites | ceux de `add-battle-flight` | non archivés |
| **Écran lié à un modèle de vue, à l'échelle de la fenêtre** | **`add-bound-screen-design-scale`, à créer** | **manque** |

**Le manque.** `fill_view`, `fonts` et l'échelle de `VirtualResolution.ScaleUI` ne servent qu'à `DataDrivenScreen` (`DataDrivenScreen.cs:1409-1448`). Un écran qui a un modèle de vue dérive de `XamlUIScreenBase`. Il reste donc à la taille d'un pixel d'écran. Le changement déplacerait cette mise à l'échelle dans la base commune. Équivalents : *Canvas Scaler* de Unity, *DPI Scaling* d'Unreal, *Content Scale* de Godot. Ces trois noms viennent de connaissances générales : le changement moteur devra citer les pages officielles.

La DLL du jeu ne recalcule pas cette échelle elle-même : ce serait un contournement.

## Capabilities

### New Capabilities

- `battle-teams` : composition des équipes, combattant actif, cible et remplacement.
- `power-balance` : jauge centrale, multiplicateurs et déclenchement de la super attaque.
- `battle-flow` : ouverture, combat, pause, K.-O., victoire, fin et musique.
- `battle-hud` : ce que l'écran montre pendant le combat.
- `battle-hud-conversion` : lecture et conversion des images et valeurs nécessaires.

### Modified Capabilities

Aucune.

## Impact

- `custom-tools/DbzLegendsAnalyser/PsxFormats` : deux lecteurs. L'analyseur les utilise à la place de son propre décodage.
- `custom-tools/DbzLegendsConverter` : constantes, écriture des images, données, écrans et monde.
- `custom-tools/DbzLegendsGame` : règles, `GameplayMode` et modèles de vue.
- `docs/` : étude corrigée, documentation du convertisseur, une ADR.

### Hors périmètre

- Coups, garde, dégâts et enchaînements (A), boules d'énergie et effets (B), décisions de l'IA (C), scènes de super attaque et leurs dégâts (D).
- Choix du mode, des combattants et de l'arène, menus (F).
- Réserves et équipes de plus de trois, qui appartiennent au mode histoire.
- Jeu en réseau, statistiques, relecture d'un combat.
