# Proposal

**Statut : plan écrit et approuvé le 2026-12-23 par le coordinateur, sous le mandat de l'auteur. Les décisions M1 à M9 sont acceptées ; M2 (passer la scène avec START) reste à confirmer par l'auteur à l'essai.**

## Règle moteur moderne

Toute décision suit cette règle : le jeu et les features s'implémentent comme dans un moteur de jeu moderne (Unity, Unreal, Godot). On ne recrée pas le fonctionnement de la PSX ; on n'ajoute au moteur aucune exception de feature qui ne soit pas « moderne » ; on ne contourne pas les features du moteur dans la DLL gameplay (décision de l'auteur du 2026-12-22).

Les mots de l'auteur : « il faut implémenter le jeu et les features comme si on le faisait dans un moteur de jeu moderne (Unity, Unreal, Godot). On ne recrée pas le fonctionnement de la PSX, on ne rajoute pas au moteur d'exception de feature qui ne soit pas "moderne", et on ne contourne pas les features du moteur dans la DLL gameplay. »

Les durées sont en secondes. Le résultat est le même à 30, 60 et 144 images par seconde.

## Mandat

L'auteur, le 2026-12-23 : « continue de maniere autonome pour faire completement le mode VS. C'est a dire le combat complet avec tous les personnages, les combinaison et les attaque lorsque la jauge est pleine et l'ia. Il faudra aussi le menu de selection des personnages ».

Ce changement est la partie D du mandat : l'attaque jouée quand POWER BALANCE est pleine.

## Why

Une jauge pleine déclenche une cinématique 3D, propre à l'attaquant, qui enlève une grande part de la santé de la cible. Sans elle, le mode VS n'est pas complet.

Le jeu décrit chaque scène par un programme de commandes, joué par un interpréteur. Un moteur moderne joue des cinématiques faites de pistes. Le convertisseur doit donc traduire ces programmes.

## Faits vérifiés

« Transcription » : code C# de la branche `xcasadio/remove-psxram-class`, lu sans fusion. « Fichiers » : comptage par script sur les vrais fichiers. Un pas de combat dure 1 / 19,942 s, mesure de `add-battle-flight`.

| Fait | Preuve | Niveau |
|---|---|---|
| La scène part de l'actif de l'équipe gagnante, contre sa cible. Les coéquipiers présents y participent : six rôles au plus. | 0x800563F8, 0x8005CF78, 0x80034EAC ; transcription | CERTAIN |
| Les rôles 0 à 2 sont toujours l'équipe de l'attaquant, 3 à 5 celle de la cible, quel que soit le côté | tri de `RenderBattleScene3D` 0x800358B8 ; transcription | CERTAIN |
| Les 38 numéros de personnage, 1 à 38, ont chacun une à trois scènes, jouées à tour de rôle | table 0x80082164 | CERTAIN |
| Les 50 fichiers de `CH_BIN1` et `CH_BIN2`, sans `CH_NO`, servent au mode VS | tables 0x80082164 et 0x80081A50 | CERTAIN |
| Ces 50 fichiers utilisent 46 commandes sur 51. Les 64 fichiers se décodent sans erreur, soit 49127 commandes. | fichiers | CERTAIN |
| Dégâts de 300 à 700 points selon la scène, sur 1600, enlevés à la seule cible à la fin | table 0x80082264, 0x80036A64 | CERTAIN |
| Ensuite, le ki de tous les combattants vivants revient à 16000 et chacun est replacé | 0x80036A64, table 0x800822D0 | CERTAIN |
| Chaque scène a une musique parmi les séquences 0 à 7 | table 0x8008222C ; `docs/BATTLE_SOUND_STUDY.md` de la branche des sons | CERTAIN |
| 42 scènes sur 50 ont des répliques ; toutes ont des bruitages propres | fichiers | CERTAIN |
| Le jeu ne permet ni de passer la scène, ni de la mettre en pause | aucune lecture de manette dans la scène ; 0x80062B5C | CERTAIN |

Les 13 fichiers `IN_*` de `CH_BIN3` ne sont pas des super attaques. Ils montrent l'entrée ou la sortie d'un combattant.

### Points non prouvés

- **Durée des scènes** : INCONNUE. Le nombre de pas viendra de l'évaluation des programmes ; la cadence pendant une scène reste à mesurer.
- **Décor pendant la scène** : INCONNU. Les combattants sont placés à 20000 unités de l'arène. Ce qui reste visible du sol et des montagnes est à relever.
- **Champs +0x162** des combattants (valeurs 0x1A, 0x1E et 0x24 selon la scène) : INCONNUS.
- **Effets 0 à 15** appelés par 26 scènes : images connues, rôle de chacun INCONNU.

## Décisions prises sous le mandat

| N° | Décision | Raison |
|---|---|---|
| M1 | Le convertisseur joue chaque programme une fois et enregistre des pistes en secondes. Aucun interpréteur dans le jeu ni dans le moteur | Une cinématique moderne est faite de pistes. Le départ de la scène est toujours le même, donc le résultat aussi |
| M2 | START passe la scène, après une demi-seconde. Les règles s'appliquent alors tout de suite | Le jeu ne le permet pas. Une scène revient plusieurs fois par combat et ne demande aucune action ; la passer est courant aujourd'hui. Le résultat ne change pas |
| M3 | La scène joue avec des figurants, pas avec les combattants du combat | C'est l'usage des cinématiques modernes. Rien n'est à défaire si la scène est passée |
| M4 | Le tour de rôle des scènes est tenu par numéro de personnage, commun aux deux équipes, et repart à zéro à chaque combat | C'est la règle du jeu (0x80035030). Seul le retour à zéro est un choix : le jeu garde l'état tant que `VS.EXE` reste chargé |
| M5 | Un seul tirage au sort, fixé à la conversion, pour les 13 scènes qui en utilisent | Les écarts ne portent que sur des détails visuels, et l'image reste comparable au jeu |
| M6 | Les attentes du disque et du chargement des voix disparaissent | Contraintes de la console |
| M7 | Une image manquante, un effet absent ou une scène non convertie n'arrête pas le combat : fondu au noir, règles appliquées, avertissement dans le journal | Le combat doit rester jouable pendant le chantier |
| M8 | Les scènes `IN_*` restent hors périmètre | Ce sont des entrées et sorties, donc le domaine de la partie E. Le même convertisseur pourra les lire plus tard |
| M9 | Les 5 points de dégâts en plus quand le personnage 2 joue la scène 1 sont gardés | C'est une règle du jeu, prouvée (0x80036A64) |

## What Changes

- **Lecture** : `ChBinLoader` passe dans `PsxFormats` et lit les fichiers en entier. Un lecteur des commandes s'y ajoute.
- **Conversion** : 50 scènes en assets ordinaires : cinématique, mouvement de caméra, effets à maillages, images et modèles.
- **Règles** dans `DbzLegendsGame` : choix de la scène, dégâts, ki, replacement.
- **Mise en scène** : fondus, figurants, musique, passage par START.
- **Un monde d'essai** où l'on choisit l'attaquant, la cible, les coéquipiers et la scène.
- **Contrôle** : une vérification automatique des 50 scènes et des planches de comparaison avec le jeu.

La première scène complète est `CH_01`, celle des personnages 0 et 1. Les autres suivent par groupes.

### Dépendances dans CasaEngineMonogame

Quatre manques certains et un à confirmer. Aucun de ces changements n'existe encore. Chacun est décrit dans le design (décision 5).

| Changement proposé | Apport | Nécessaire pour |
|---|---|---|
| `add-cutscene-sprite-animations` | jouer et teinter un sprite animé depuis une cinématique | `CH_01` et toutes les autres |
| `add-cutscene-transform-tracks` | piste de position, rotation et échelle pour une entité | `CH_01` et toutes les autres |
| `add-effect-mesh-uv-tracks` | déplacer la texture d'un maillage d'effet dans le temps | `CH_01` et toutes les autres |
| `add-cutscene-sound-fades` | baisser ou arrêter un son lancé par une cinématique | 36 scènes, pas `CH_01` |
| `add-effect-mesh-vertex-tracks` | forme et couleurs animées par sommet | à confirmer par la tâche 2.4 |

Déjà en cours et utilisés : `add-billboard-animated-sprites`, `add-directional-sprite-animations`, `add-sprite-depth-offset`.

### Dépendances dans ce dépôt

| Changement | Ce que D reçoit | En attendant |
|---|---|---|
| `add-fighter-sprite-conversion` | planches des 36 archives | terminé pour les planches |
| `add-fighter-melee-combat` (A) | santé, séquences d'images hors vol | santé de test ; image de repos |
| `add-fighter-ki-attacks` (B) | effets d'`EFF_AUTO.B` | effet sauté, avec un avertissement |
| `add-battle-teams-and-hud` (E) | demande de scène, équipes | monde d'essai |
| `add-battle-sound-conversion` | bruitages, répliques, musiques | scène muette |

### Hors périmètre

- Entrées et sorties `IN_*` (M8).
- Déclenchement, jauge, K.-O. et musique du combat (E).
- Les effets eux-mêmes (B) et la lecture des archives de combattants (A).
- Les scènes des autres modes et `CH_NO`.

## Capabilities

### New Capabilities

- `super-scene-conversion` : traduction des scènes du jeu en assets CasaEngine.
- `battle-super-scenes` : choix, déroulement et effet d'une super attaque en combat.

### Modified Capabilities

Aucune.

## Impact

- **Code** : `custom-tools/DbzLegendsAnalyser/PsxFormats/` et `PsxTools/`, `custom-tools/DbzLegendsConverter/`, `custom-tools/DbzLegendsGame/`, et leurs tests.
- **Fichiers partagés avec A, B, E et les sons** : `Program.cs`, `ConverterInputs.cs`, `ProjectWriter.cs`, `VsExeConstants.cs`. Les conflits seront à régler à la fusion.
- **Entrées du convertisseur** : `CH_BIN1` et `CH_BIN2` deviennent obligatoires.
- **Git** : aucune ressource du jeu, aucune capture. Le projet généré reste ignoré.

## Questions pour l'auteur

Aucune question bloquante. M2, passer la scène avec START, est le choix le plus visible : il est à confirmer à l'essai final.
