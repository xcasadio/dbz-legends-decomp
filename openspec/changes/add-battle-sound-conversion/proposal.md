# Proposal

## Règle moteur moderne

Toute décision suit cette règle : le jeu et les features s'implémentent comme dans un moteur de jeu moderne (Unity, Unreal, Godot). On ne recrée pas le fonctionnement de la PSX ; on n'ajoute au moteur aucune exception de feature qui ne soit pas « moderne » ; on ne contourne pas les features du moteur dans la DLL gameplay (décision de l'auteur du 2026-12-22).

Les durées sont en secondes, jamais en nombre d'images.

## Why

Le combat de DRAGON BALL Z LEGENDS (`VS.EXE`) doit être refait dans CasaEngine. Ses sons sont dans des banques PSX que le moteur ne lit pas, et n'a pas à lire. Les convertir maintenant ne dépend d'aucun autre morceau du combat : les bruitages, les voix et la musique seront prêts quand les coups et les scènes en auront besoin.

L'étude complète est dans `docs/BATTLE_SOUND_STUDY.md`.

### Faits vérifiés

- Cinq fichiers de `SOUND/` contiennent tous les sons : `ABTL.B`, `ATB.B`, `CHSE.B`, `CR.B`, `BGM.B`. Le format est prouvé à l'octet. Un décodage de contrôle de 499 échantillons donne 2 points saturés sur environ 10,2 millions.
- Il y a 2168 sons : 22 bruitages communs, 203 voix de coups, 281 sons de super attaque, 1643 répliques et 19 séquences musicales. Ils donnent 2013 fichiers audio différents.
- La fréquence de lecture se calcule avec la formule du jeu (0x800683D8), à partir de la banque et de la note jouée.
- La musique de combat est une séquence de `BGM.B`, tirée parmi les numéros 8 à 15 (0x8005D6EC). Les quatre états sauvegardés examinés ont la 8.
- Les bruitages et les voix ne sont ni placés dans l'espace, ni atténués par la distance.
- Le dépôt n'a pas de lecteur utilisable de ces formats.
- L'éditeur de CasaEngine fait déjà écouter un `.sound` avec ses boutons Play et Stop.

### Points non prouvés

- Le tirage de la musique donne PROBABLEMENT toujours la 8. Ce changement convertit les 19 séquences et n'en dépend pas.
- Le rendu de la musique n'a pas encore été comparé à une capture du jeu (tâche 4.3).
- Le rôle de la plupart des sons est INCONNU ou incomplet : ils gardent leur numéro.

## What Changes

- **Trois lecteurs dans `PsxFormats`** : banques VAB, échantillons ADPCM, séquences SEQ.
- **Les valeurs du jeu lues dans `VS.EXE`** (notes, hauteurs, volumes, positions des séquences), après contrôle de l'instruction attendue, comme pour les arènes.
- **Les bruitages et les voix en `.wav`**, à la fréquence du jeu, avec leur enveloppe de volume.
- **La musique en `.wav` stéréo**, rendue une fois pour toutes à la conversion.
- **Un asset `.sound` par son**, avec son volume, sa boucle et son bus. Il s'écoute dans l'éditeur par un double-clic.
- **La documentation du convertisseur** décrit les nouvelles entrées et sorties.

### Hors périmètre

- Relier les sons aux coups, aux animations et aux scènes. L'étude décrit seulement comment le jeu les choisit.
- Lire des banques ou des séquences PSX dans le moteur ou pendant le jeu.
- Choisir et enchaîner la musique en jeu.
- Les bruitages des menus (`CURSOR.B`) et les pistes audio du disque.
- Un outil d'écoute particulier : l'éditeur suffit.

## Capabilities

### New Capabilities

- `battle-sound-conversion` : conversion des banques de sons et des séquences musicales du combat en assets audio CasaEngine.

### Modified Capabilities

Aucune.

## Impact

- **Code** : `custom-tools/DbzLegendsAnalyser/PsxFormats/`, `custom-tools/DbzLegendsConverter/`, et leurs tests.
- **Entrées du convertisseur** : les cinq fichiers de `SOUND/` deviennent obligatoires.
- **Taille du projet généré** : environ 335 Mo de plus, dont 190 Mo de musique et 135 Mo de répliques. Ces fichiers restent ignorés par Git.
- **Changements de ce dépôt** : `add-casaengine-project-converter`, `add-battle-arena-conversion` et `add-fighter-sprite-conversion` touchent aussi `Program.cs`, `ConverterInputs.cs` ou `ProjectWriter.cs`. Ne pas les exécuter en même temps que celui-ci.
- **CasaEngine** : la version du sous-module (`b903bb613`) suffit pour tout convertir. Une seule limite demeure, sur les bruitages en boucle (question 1). Le changement moteur correspondant n'existe pas encore.

## Questions pour l'auteur

**Réponse de l'auteur (2026-12-23) : plan approuvé, avec les options recommandées pour les trois questions.** Le début de boucle des sons courts est ajouté au moteur dans un changement à part, `add-resident-sound-loop-start` (CasaEngineMonogame). Ce changement-ci ne l'attend pas.

1. **Bruitages en boucle.** 40 fichiers bouclent ; 29 d'entre eux doivent reprendre après leur attaque, pas au début. Le moteur sait le faire pour une musique, pas pour un bruitage.
   - **Recommandation** : ajouter au moteur le début de boucle des sons courts, dans un changement CasaEngine à part (nom proposé : `add-resident-sound-loop-start`). C'est une fonction courante : Godot l'offre pour ses `.wav`. Le convertisseur écrit la bonne valeur dès maintenant ; le son s'écoute déjà, mais sa boucle repart du début en attendant.
   - Autre choix : deux fichiers par son, une attaque et une boucle. Le code du combat devrait alors les enchaîner lui-même.
2. **Répliques.** Faut-il convertir les 1643 répliques, ou seulement celles du combat ?
   - **Recommandation** : toutes. Elles pèsent 135 Mo hors de Git. Pour n'en garder qu'une partie, il faudrait d'abord lire les scripts des scènes (morceau 10).
3. **Réverbération de la musique.** Le jeu en ajoute à la musique seule.
   - **Recommandation** : l'inclure dans le fichier rendu, pour garder le son d'origine. L'autre choix est une musique sèche, avec un effet de réverbération réglable dans le moteur.
4. **Aigus des bruitages et des voix.** **Réponse de l'auteur (2026-12-23) : garder les fichiers clairs. La baisse des aigus est un effet du matériel de la console.** (ajoutée le 2026-12-23, après la mesure de la tâche 4.3 ; non bloquante). La console étouffe les aigus des sons enregistrés à 11 kHz : 3 dB de moins à 2500 Hz, 10 dB à 4750 Hz. Les fichiers convertis sont donc plus clairs que le jeu. La musique n'est presque pas touchée (1,6 dB au plus).
   - **Recommandation** : garder les fichiers clairs. Ce sont les enregistrements d'origine, sans la perte de la console.
   - Autre choix : appliquer la même baisse des aigus à la conversion, pour retrouver le son étouffé du jeu.
