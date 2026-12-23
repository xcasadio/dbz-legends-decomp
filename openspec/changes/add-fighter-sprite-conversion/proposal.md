# Proposal

**Approuvée par l'auteur le 2026-12-23** (« OK pour 1 à 10 »), avec l'option recommandée pour chacune des quatre questions : les deux animations d'attente seulement, un monde d'aperçu par fichier, l'ombre en disque posé au sol, et le changement moteur `add-sprite-depth-offset`.

## Règle moteur moderne

Toute décision suit cette règle : le jeu et les features s'implémentent comme dans un moteur de jeu moderne (Unity, Unreal, Godot). On ne recrée pas le fonctionnement de la PSX ; on n'ajoute au moteur aucune exception de feature qui ne soit pas « moderne » ; on ne contourne pas les features du moteur dans la DLL gameplay (décision de l'auteur du 2026-12-22).

## Why

C'est le deuxième morceau du combat (`docs/CASAENGINE_BATTLE_STUDY.md`, §7). À la fin, l'auteur peut voir un personnage au choix, animé, sous tous les angles, dans une arène.

Toutes les règles du combat s'appuient ensuite sur ces sprites. Ce changement fixe donc leur taille, leur orientation et leur place par rapport au sol.

### Faits vérifiés

Ghidra (ReVa) ne répondait pas pendant la rédaction. Les faits viennent des octets des 36 archives et des instructions de `data/VS.EXE`. Les noms de fonctions viennent de l'étude ; la tâche 1.1 les recontrôle.

- **Fichiers** : 36 archives, `AT1/*.B` (19) et `AT2/*.B` (17), pour 38 numéros de personnage (table 0x8008330E). `VG.B` et `VGI.B` servent deux fois.
- **Vues** : 5 images dessinées par pose, de dos (0) à de face (4). Trois autres angles sont des miroirs (table 0x80082E24).
- **Séquences** : 26 à 35 par fichier, 1066 au total. Le compte exact manquait à l'étude.
- **Durées** : les mêmes dans les 5 vues. L'écart signalé par l'étude pour `BU.B` concerne les segments de coup, pas les durées.
- **Attente** : une animation au sol (2 images) et une en l'air (4 images). Le flux qui les lance est le même pour tous les personnages (0x80102078).
- **Entrée 12 des archives** : segments de coup. Elle servira au morceau 4.
- **Couleurs 16 à 31 de la palette** : copie semi-transparente des 16 premières, pour les images rémanentes. Inutile ici.

Les valeurs et les adresses sont dans le design.

### Points non prouvés

- **Entrée 13 des archives** : la structure est lue, le rôle est PROBABLE (conditions de choix d'état). Aucune lecture trouvée dans `VS.EXE`. Sans effet sur les images.
- **Noms des personnages** : le dépôt n'a pas de table prouvée. Seul `GKN` = Goku est établi. Le convertisseur garde les codes de fichier.
- **Noms des séquences**, hors attente : INCONNUS.
- **Cadence réelle** : les durées utilisent la cadence visée, 19,942 pas par seconde. La cadence en combat chargé n'est pas mesurée.
- **Pieds cachés par le sol** : déduit par le calcul, pas encore vu à l'écran (tâche 1.2).

## What Changes

- **Un lecteur d'archives AT** dans `PsxFormats`, contrôlé sur les 1066 séquences.
- **Pour chacun des 36 fichiers** : une planche d'images, ses sprites, et deux animations d'attente (sol et air) sous 8 angles, en secondes.
- **Une ombre ronde** au sol, à partir de `CHR_DATA/EFF_AUTO.B`.
- **36 mondes d'aperçu**, un par fichier : le personnage au sol et en l'air dans l'arène 1, avec une caméra qui tourne autour.
- **De nouvelles constantes** lues et contrôlées dans `VS.EXE`.
- **Le sous-module CasaEngineMonogame avance** jusqu'à une version qui contient les trois changements moteur ci-dessous.
- **La documentation** décrit le format AT et les nouvelles sorties.

### Dépendances dans CasaEngineMonogame

| Changement | Apport | État au 2026-12-23 |
|---|---|---|
| `add-billboard-animated-sprites` | Sprite animé face à la caméra, avec test de profondeur | En cours |
| `add-directional-sprite-animations` | Choix de l'animation et du miroir selon l'angle | En cours |
| `add-sprite-depth-offset` | Décalage de profondeur propre à un sprite | Accordé par l'auteur le 2026-12-23, en cours |

Les tâches concernées restent ⚠️ tant que ces changements ne sont pas archivés.

### Hors périmètre

- Commandes, déplacements et caméra de combat (morceau 3).
- Coups, segments de coup et flux d'animation (morceau 4).
- Aura, images rémanentes et teintes (morceau 7).
- Les autres séquences, sauf décision contraire (question 1).
- L'ombre qui suit un personnage en mouvement (morceau 3).

## Capabilities

### New Capabilities

- `fighter-sprite-conversion` : conversion des 36 archives de personnages en sprites animés vus sous 8 angles, avec ombre et mondes d'aperçu.

### Modified Capabilities

Aucune.

## Impact

- **Code** : `custom-tools/DbzLegendsAnalyser/PsxFormats/`, `custom-tools/DbzLegendsConverter/`, et leurs tests.
- **Entrées du convertisseur** : les 36 archives AT et `CHR_DATA/EFF_AUTO.B` deviennent obligatoires.
- **Changement de ce dépôt** : s'appuie sur `add-battle-arena-conversion` et modifie les mêmes fichiers (`Program.cs`, `ConverterInputs.cs`, `ProjectWriter.cs`, `VsExeConstants.cs`). Les exécuter l'un après l'autre.
- **Volume** : environ 900 images, 360 `.anim2d` et 72 `.directionalAnim2d`.
- **Git** : aucune ressource du jeu n'est commitée. Le projet généré reste ignoré.

## Questions pour l'auteur

Réponse du 2026-12-23 : la recommandation est retenue pour les quatre questions.

1. **Quelles animations convertir maintenant ?** Recommandation : les deux animations d'attente seulement. Le lecteur est quand même contrôlé sur toutes les séquences. L'autre choix est de tout convertir, soit environ 10 000 images, avec des numéros au lieu de noms : il faudrait renommer ces assets au morceau 4, quand leur rôle sera connu.
2. **Comment choisir le personnage à regarder ?** Recommandation : un monde d'aperçu par fichier, à ouvrir dans l'éditeur puis Play, comme pour les arènes. L'autre choix est un écran de sélection provisoire, à retirer au morceau 11.
3. **Quelle ombre ?** Recommandation : un disque de 48 unités posé à plat sur le sol. Dans le jeu, l'ombre garde la même forme aplatie à l'écran quelle que soit la caméra. Vu à 22,5°, le disque paraîtra donc 2,5 fois plus haut que dans le jeu (18,4 au lieu de 7,3 unités). L'autre choix est d'écraser le disque pour l'angle d'aperçu : il serait faux dès que la caméra change.
4. **D'accord pour le changement moteur `add-sprite-depth-offset` ?** Recommandation : oui. Sans lui, le sol cache les pieds, jusqu'à 8 pixels à l'attente et 26 dans les autres séquences. C'est une fonction courante (« Pixel Depth Offset » dans Unreal). Le design montre par le calcul pourquoi le `depth_bias` existant ne suffit pas (décision 6).
