# Proposal

**Statut : plan écrit le 2026-12-23, à relire par le coordinateur. Aucun code n'est écrit avant son accord.**

## Règle moteur moderne

Toute décision suit cette règle : le jeu et les features s'implémentent comme dans un moteur de jeu moderne (Unity, Unreal, Godot). On ne recrée pas le fonctionnement de la PSX ; on n'ajoute au moteur aucune exception de feature qui ne soit pas « moderne » ; on ne contourne pas les features du moteur dans la DLL gameplay (décision de l'auteur du 2026-12-22).

Les mots de l'auteur : « il faut implémenter le jeu et les features comme si on le faisait dans un moteur de jeu moderne (Unity, Unreal, Godot). On ne recrée pas le fonctionnement de la PSX, on ne rajoute pas au moteur d'exception de feature qui ne soit pas "moderne", et on ne contourne pas les features du moteur dans la DLL gameplay. »

Les durées sont en secondes. Aucun délai ne vient seulement de l'ordre d'exécution ou de la cadence de la console. Le résultat est le même à 30, 60 et 144 images par seconde.

Mandat de l'auteur du 2026-12-23 : « continue de maniere autonome pour faire completement le mode VS. C'est a dire le combat complet avec tous les personnages, les combinaison et les attaque lorsque la jauge est pleine et l'ia. Il faudra aussi le menu de selection des personnages ».

## Why

C'est la partie C du mode VS. En combat, jusqu'à six combattants se battent en même temps, et un joueur n'en dirige qu'un. Tous les autres, coéquipiers compris, sont dirigés par le jeu. Sans IA, il n'y a ni adversaire ni combat à trois contre trois.

L'IA sert aussi d'outil : un combat IA contre IA sans affichage fait passer tous les personnages dans toutes les règles du combat.

### Faits prouvés

Lus dans `VS.EXE` (code transcrit, instructions brutes et octets des tables). Un pas du jeu dure 0,05015 s.

- **Mêmes ordres que la manette.** `SelectAiFighterCommand` 0x80023890 rend les mêmes numéros que la lecture de la manette. L'IA n'a aucun pouvoir en plus.
- **Qui est dirigé** (0x80049F54) : à un joueur, tout sauf le combattant actif du joueur ; à deux joueurs, tout sauf les deux combattants actifs ; en démonstration, les six.
- **Un profil par personnage et par difficulté.** La table 0x800807A4 a 114 entrées, soit 3 difficultés × 38 personnages. Un profil choisit une variante, de 0 (la plus forte) à 5, dans neuf tables. Le sens de toutes leurs colonnes est établi (design, « Tables »).
- **La difficulté** change trois choses : le profil, la chance de passer en alerte (30, 40, 50 %) et sa durée, et le bonus d'esquive contre les attaques répétées par le joueur.
- **Un défaut du jeu.** Le code avance de 37 entrées par difficulté alors que la table est rangée par 38. En Super, chaque personnage reçoit le profil du précédent ; en Potara, celui d'avant encore. Prouvé par le calcul (0x80059504) ; l'intention est PROBABLE et très nette : avec 38, huit profils sur 37 sont identiques d'une difficulté à l'autre, avec 37 aucun.
- **L'IA ne change jamais de combattant actif.** Il ne change qu'après un KO.

### Points non prouvés

- **Fréquences en combat réel** : calculées d'après le code, pas encore relevées dans l'émulateur (tâche 1.2).
- **Noms des attaques** 0x23 à 0x28 : donnés par `add-fighter-melee-combat`.
- **Profil faible** (0x80080A5C) : il ne s'active que par une combinaison secrète de l'écran titre. Laissé de côté.

## Décisions prises sous le mandat

Chaque choix est expliqué dans le design, au numéro indiqué.

1. **Machine à états et règles de choix en C#, profils en données** (1). C'est lisible, testable, et le moteur fournit la machine à états.
2. **Profils rangés par 38** (3). Chaque personnage retrouve le caractère prévu pour lui. Le défaut du jeu n'est pas repris. À juger à l'essai en Super et en Potara.
3. **Réflexion toutes les 0,05 s, indépendante de l'affichage** (4). Une chance n'a de sens qu'avec une fréquence.
4. **Délai d'enchaînement tiré une fois** (5), au lieu d'un tirage répété à chaque pas.
5. **Mêmes règles pour toutes les IA** (6). Dans le jeu, un combattant actif dirigé par l'IA ne contre jamais et n'enchaîne jamais après une poursuite, parce que le code interroge une manette vide. C'est un accident, il n'est pas repris.
6. **L'IA apprend les habitudes de tout joueur humain** (7). Le jeu ne vise que l'équipe A.
7. **Pas d'esquive vers le bas** (8). Le jeu la prévoit, mais son test de hauteur est inversé et elle n'arrive jamais.
8. **Difficulté** (9) lue dans la configuration du combat, elle-même remplie depuis le réglage `game.difficulty`.

Aucune question ne reste pour l'auteur.

## What Changes

- **Conversion** des tables de l'IA de `VS.EXE` en documents `.typeddata` : profils, réglages communs, profil d'alerte.
- **Décision** : une classe de la DLL du jeu, sans affichage, qui reçoit la situation du combat et rend une intention.
- **Mémoire** : l'IA repère une attaque répétée et passe en alerte.
- **Choix de la cible** pour les combattants dirigés par le jeu.
- **Tests statistiques** à graine fixe, comparés aux tables du jeu.
- **Combat IA contre IA sans affichage**, pour les 38 personnages et les trois difficultés.

### Dépendances dans ce dépôt

| Changement | Ce que l'IA en attend |
|---|---|
| `add-battle-flight` | Vol, esquive, ki, aura, épuisement |
| `add-fighter-melee-combat` (A) | Ordres de combat, état et réaction des combattants, enchaînements, contre |
| `add-fighter-ki-attacks` (B) | Charge et départ du tir |
| `add-battle-teams-and-hud` (E) | Équipes, combattant actif, cibles, KO, début et fin du combat |
| `add-vs-character-select` (F) | Mode, personnages, difficulté |
| `add-options-menu-and-saves` | Réglage `game.difficulty` |

Les contrats attendus sont dans le design (décision 10). Les tâches concernées restent ⚠️ jusque-là.

### Dépendances dans CasaEngineMonogame

Aucune ne bloque. La machine à états du moteur (`FiniteStateMachine`) suffit.

**Manque signalé, sans plan** : l'arbre de comportement du moteur (`CasaEngine/Framework/AI/Algorithms/BehaviourTree/`) est inutilisable. Il lève une exception au premier nœud, ne reçoit pas le temps écoulé et ne met jamais ses nœuds à jour. Unreal (Behavior Tree) et Unity (Behavior) en offrent un avec éditeur et suivi en direct. Le réparer serait un changement moteur général ; ce combat n'en a pas besoin.

### Hors périmètre

- L'exécution des ordres, les dégâts et le sauvetage par un coéquipier (A et E).
- Le changement de combattant actif (E).
- Les combinaisons secrètes de l'écran titre et leur profil faible.

## Capabilities

### New Capabilities

- `fighter-ai` : décisions, profils et cibles des combattants dirigés par le jeu.

### Modified Capabilities

Aucune.

## Impact

- **Code** : `custom-tools/DbzLegendsGame/DbzLegendsGame/Battle/`, `custom-tools/DbzLegendsConverter/`, et leurs tests.
- **Fichiers partagés avec les parties voisines** : `BattleData.cs`, `Program.cs`, `ProjectWriter.cs`. Les ajouts y tiennent en quelques lignes.
- **Git** : aucune ressource du jeu n'est commitée. Les tests qui lisent `VS.EXE` passent par `DBZ_LEGENDS_DATA`.
