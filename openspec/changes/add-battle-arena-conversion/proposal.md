# Proposal

## Règle moteur moderne

Toute décision suit cette règle : le jeu et les features s'implémentent comme dans un moteur de jeu moderne (Unity, Unreal, Godot). On ne recrée pas le fonctionnement de la PSX ; on n'ajoute au moteur aucune exception de feature qui ne soit pas « moderne » ; on ne contourne pas les features du moteur dans la DLL gameplay (décision de l'auteur du 2026-12-22).

## Why

Le combat de DRAGON BALL Z LEGENDS (`VS.EXE`) doit être refait dans CasaEngine. L'étude `docs/CASAENGINE_BATTLE_STUDY.md` le découpe en onze morceaux. L'auteur a choisi de commencer par l'arène seule (décision du 2026-12-23).

L'arène prouve toute la chaîne : lire le disque, convertir, puis afficher un monde 3D. Elle fixe aussi l'échelle du monde et la caméra, dont tous les morceaux suivants dépendent.

### Faits vérifiés

Ghidra (ReVa) ne répondait pas pendant la rédaction. Les adresses ci-dessous ont été relues dans les instructions de `data/VS.EXE`. Les noms de fonctions viennent de l'étude ; la tâche 1.1 les recontrôle dans Ghidra.

- Il y a 8 arènes, `STG/STG1TX.B` à `STG/STG8TX.B` : noms dans la table 0x80082BA0, couleurs de fond dans la table 0x80082C30.
- Le format des fichiers est celui que lit le chargeur 0x80061BD8. Un décodage de contrôle des 8 fichiers donne un sol et des montagnes corrects.
- `PsxTools/StgTxDecoder.cs` suppose un autre en-tête : il ne lit pas ces fichiers correctement. Aucun autre fichier de l'analyseur ne l'utilise.
- Le sol, les montagnes, la lumière et la caméra d'ouverture sont décrits, avec leurs adresses, dans les specs de ce changement.
- Le convertisseur sait déjà écrire un projet, des images, des mondes et des cinématiques (`custom-tools/DbzLegendsConverter/DbzLegendsConverter/`).

### Points non prouvés

- L'arène que le jeu choisit au lancement est INCONNUE. Ce changement n'en dépend pas : il convertit les 8.
- Le sens de rotation de la caméra à l'écran est à vérifier (tâche 1.2).
- Dans `STG3TX.B`, `STG4TX.B` et `STG6TX.B`, au moins une image autre que le sol et les montagnes n'a pas la taille annoncée. Cause INCONNUE, sans effet ici.

## What Changes

- **Un lecteur `StgTxLoader`** dans `PsxFormats`, qui suit le format lu par le jeu. L'ancien `StgTxDecoder`, faux et inutilisé, est retiré.
- **Une table de constantes `VsExeConstants`**, sur le modèle de `TitleExeConstants` : chaque valeur est lue dans `VS.EXE`, après contrôle de l'instruction attendue.
- **Huit mondes 3D**, un par arène, avec :
  - le sol, un maillage dont la texture se répète ;
  - les montagnes, un cylindre fixe autour de l'arène ;
  - la couleur du ciel ;
  - l'éclaircissement du sol au loin, par le brouillard du monde ;
  - une caméra qui tourne autour du centre, en degrés par seconde.
- **Le sous-module CasaEngineMonogame avance** jusqu'à une version de `main` qui contient l'orbite de caméra (ADR-0387) et le brouillard (ADR-0321).
- **La documentation du convertisseur** décrit les nouvelles entrées et sorties.

### Hors périmètre

- Les nuages mobiles (morceau 3) : ils ne sont pas dessinés à la hauteur de la caméra d'ouverture.
- Les objets cassables `STGxMD.B` : aucun appel connu dans `VS.EXE`.
- Les combattants, leurs ombres, l'affichage, les sons.
- Le mouvement de caméra après START et la caméra de combat (morceau 3).
- La grande arène du mode 1 (après le morceau 6, décision du 2026-12-23).
- Le choix de l'arène en jeu.

## Capabilities

### New Capabilities

- `battle-arena-conversion` : conversion des 8 arènes de combat en mondes 3D CasaEngine, avec leur caméra d'ouverture.

### Modified Capabilities

Aucune. La capacité `casaengine-project-converter` est encore dans un changement ouvert ; ce changement s'y ajoute sans modifier ses exigences.

## Impact

- **Code** : `custom-tools/DbzLegendsAnalyser/PsxFormats/`, `custom-tools/DbzLegendsAnalyser/PsxTools/StgTxDecoder.cs` (retiré), `custom-tools/DbzLegendsConverter/`, et leurs tests.
- **Entrées du convertisseur** : `VS.EXE` et les 8 fichiers `STG/STGxTX.B` deviennent obligatoires.
- **Changement de ce dépôt** : s'appuie sur `add-casaengine-project-converter`, encore ouvert. Ses tâches faites suffisent. Les deux changements touchent `Program.cs`, `ConverterInputs.cs`, `ProjectWriter.cs` et le sous-module : ne pas les exécuter en même temps.
- **CasaEngine** : le changement `add-fog-color-intensity` (branche locale `xcasadio/fog-color-intensity`), ajouté le 2026-12-23 pour l'éclaircissement du sol. Le reste est déjà sur `origin/main` (`5ad7c518a`).
- **Git** : aucune ressource du jeu n'est commitée. Le projet généré reste ignoré.

## Questions pour l'auteur

**Réponse de l'auteur (2026-12-23) : plan approuvé, avec les options recommandées pour les deux questions.**

1. **Comment rendre l'éclaircissement au loin ?** Dans le jeu, le sol gagne de la lumière avec la distance, jusqu'au double. Recommandation : le brouillard du moteur, avec une couleur calculée depuis le sol. Le rendu est très proche en moyenne, mais les pixels lointains perdent un peu de contraste. L'autre choix est de ne rien faire : le lointain serait plus sombre que l'original.
2. **Comment regarder les 8 arènes ?** Recommandation : ouvrir chaque monde dans l'éditeur et appuyer sur Play. Le projet continue de démarrer sur l'écran titre, sans option provisoire à retirer plus tard.

La question 5 de l'étude (arène choisie par le joueur ou au hasard) reste ouverte. Elle ne concerne pas ce changement ; il faudra la trancher pour les morceaux 6 et 11.
