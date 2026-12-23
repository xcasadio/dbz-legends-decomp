# Tasks

## Règle moteur moderne

Toute décision suit cette règle : le jeu et les features s'implémentent comme dans un moteur de jeu moderne (Unity, Unreal, Godot). On ne recrée pas le fonctionnement de la PSX ; on n'ajoute au moteur aucune exception de feature qui ne soit pas « moderne » ; on ne contourne pas les features du moteur dans la DLL gameplay (décision de l'auteur du 2026-12-22).

Chaque tâche cochée correspond à un commit qui inclut la mise à jour de ce fichier. L'icône donne le statut : ⏳ Todo, 🚧 In progress, 🧪 Needs testing, ✅ Done (case cochée), ⚠️ Blocked (raison écrite sous la tâche, arrêt).

**Plan approuvé par le coordinateur le 2026-12-23, avec toutes ses décisions.** Les groupes 1 à 3 n'attendent aucune autre partie. Les groupes 4 et 5 attendent. ADR réservée : 0011.

Commandes (`DBZ_LEGENDS_DATA` désigne le dossier `data` du dépôt principal) :

- `dotnet build custom-tools/DbzLegendsConverter/DbzLegendsConverter.slnx -m:4`
- `dotnet test` ciblé sur `DbzLegendsConverter.Tests` et `DbzLegendsGame.Tests`

## 1. Données

- [x] ✅ 1.1 Lire les tables de l'IA dans `VS.EXE` (design, « Tables » et décision 3), dans un fichier à part, `FighterAiConstants.cs`. Contrôler les instructions qui portent les seuils, et les limites de chaque valeur. Validation : tests des variantes 0 et 5 de chaque table, du personnage 1 dans les trois difficultés, et d'une instruction modifiée.
  - Fait : `FighterAiConstants.cs`, 28 constantes, la suite d'instructions du calcul d'indice, les neuf tables, le profil d'alerte et les 114 profils. Le pas de 38 est une constante, `ProfilesPerDifficulty`.
- [x] ✅ 1.2 Relever dans PCSX-Redux, sous le verrou `%TEMP%/pcsx-redux.lock` et sans point de sauvegarde, les décisions de l'IA en démonstration : situation, profil et ordre choisi. Validation : effectifs par situation notés ici ; profil lu par le jeu (+0x22D) confirmé en Normal et en Super.
  - Fait : huit combats à trois contre trois, tous menés par l'IA, relevés pas à pas (100 s chacun ; quatre en Normal, deux en Super, deux en Potara). Équipes, mode 2 et difficulté sont écrits en mémoire avant la création du combat, dans l'émulateur seulement. En tout, 66 231 pas de combattant et 3 149 choix ; les effectifs par situation sont dans le tableau de 2.5.
  - Profil lu par le jeu : difficulté × 37 + personnage − 1 pour les 48 combattants relevés (24 en Normal, 12 en Super, 12 en Potara). Le personnage 1 a le profil 37 en Super. Niveau : CERTAIN.
- [x] ✅ 1.3 Ajouter les trois schémas à `BattleData`, écrire les documents en secondes, et les brancher dans le convertisseur (design, décision 2). Validation : relecture des documents par la DLL du jeu ; conversion complète sans erreur ; deux conversions donnent les mêmes fichiers.
  - Fait : trois documents dans `Battle/`. Le contre de l'adversaire actif est une donnée, `ActiveFighterCounters`. Conversion complète réussie ; deux conversions donnent les mêmes trois fichiers.

## 2. Décisions

- [x] ✅ 2.1 Écrire les choix en fonctions pures : distance, ki bas, garde, aura, continuer, suite, esquive, contre (design, décisions 1, 5, 8 et 11). Validation : tests statistiques de niveau 1 (design, décision 12) pour les six variantes et le profil d'alerte.
  - Fait : `FighterAiRules.cs`. L'algorithme du jeu est réécrit dans les tests (`OriginalFighterAi.cs`) et lit les octets de `VS.EXE` : 40 000 tirages de chaque côté, pour les six variantes et le profil d'alerte. Écart au plus : quatre écarts types plus un point.
- [x] ✅ 2.2 Écrire `FighterAi` : états, minuteries et intervalle de réflexion (design, décisions 1 et 4). Validation : tests de niveau 2 à 30, 60 et 144 images par seconde ; même graine, mêmes décisions.
  - Fait : `FighterAi.cs`, huit états sur la machine à états du moteur. Parts et délais égaux à 30, 60 et 144 images par seconde sur dix minutes ; même graine, mêmes décisions.
- [x] ✅ 2.3 Ajouter la mémoire, l'alerte et le bonus contre les habitudes d'un joueur (design, décision 7). Validation : tests des trois répétitions, des durées et chances par difficulté, et de l'arrêt du compte à rebours.
  - Fait : `FighterAiMemory.cs`, dans le même commit que 2.2, car les deux se touchent dans la même classe. Six défauts injectés dans l'IA : les six sont détectés par les tests.
- [x] ✅ 2.4 Écrire `FighterAiTargeting` : cible de départ, cible vaincue, riposte de 3 s (spec, « Choix de la cible »). Validation : tests avec des équipes de 1 à 3 combattants.
  - Fait : `FighterAiTargeting.cs`. Les adversaires sont désignés par leur rang ; E applique la cible proposée.
- [ ] ⏳ 2.5 Comparer l'IA au relevé de la tâche 1.2, avec les profils décalés comme dans le jeu. Validation : tableau « situation, jeu, IA » noté ici ; tout écart hors tolérance est expliqué ou corrigé.

- [x] ✅ 2.6 Prendre les contrats de A (`Battle/Contracts`), supprimer les copies de `FighterAction`, `FighterCondition` et `FighterStatus`, et écrire `FighterAiOrders`, qui implémente `IFighterOrderSource`. Validation : tests des ordres, dont `Dizzy`, `Escape` et `CallAssist`.
  - Fait : un étourdi suit la règle « touché » du jeu (même drapeau 0x4000 que l'épuisement) et n'esquive pas ; l'échappée et l'appel se terminent seuls ; l'IA n'appelle jamais de coéquipier, comme dans le jeu, où l'appel se lit sur la manette (0x8004C3E0). E tient à jour `IsActive` et `IsOpponentPlayer`, absents de `FighterView`.

## 3. Banc d'essai

- [ ] ⏳ 3.1 Écrire le banc simple IA contre IA, sans affichage, dans `DbzLegendsGame.Tests` (design, décision 13). Validation : les 38 personnages dans les trois difficultés, sans exception ni ordre inconnu ; durée de la série notée ici, sous une minute.
- [ ] ⏳ 3.2 Écrire l'ADR en anglais « Fighter AI is a state machine driven by data profiles » (ADR-0011) et compléter le §4.9 de `docs/CASAENGINE_BATTLE_STUDY.md`. Validation : index des ADR à jour ; liens valides.

## 4. Intégration

- [ ] ⚠️ 4.1 Brancher l'IA sur les ordres du combattant : déplacements, garde, coups, projections, ruées, poursuite, contre. Validation : tests avec les vraies règles de combat ; un ordre refusé ne bloque pas l'IA.
  - Bloquée par `add-battle-flight` (groupe 5) et `add-fighter-melee-combat`.
- [ ] ⚠️ 4.2 Brancher la charge et le départ du tir. Validation : durée de charge conforme au profil.
  - Bloquée par `add-fighter-ki-attacks`.
- [ ] ⚠️ 4.3 Brancher les équipes : combattants dirigés, cibles, KO, combat suspendu, changement de combattant actif par le joueur. Validation : tests à un joueur, à deux joueurs et en démonstration.
  - Bloquée par `add-battle-teams-and-hud`.
- [ ] ⚠️ 4.4 Prendre la difficulté dans la configuration du combat. Validation : test des trois valeurs de `game.difficulty`.
  - Bloquée par `add-vs-character-select` et `add-options-menu-and-saves`.

## 5. Combat complet

- [ ] ⚠️ 5.1 Remplacer le banc simple par le combat réel sans affichage, et supprimer le banc simple. Validation : la série couvre les 38 personnages et les trois difficultés ; un échec affiche sa graine et ses équipes.
  - Bloquée par 4.1, 4.2 et 4.3.
- [ ] ⚠️ 5.2 Regarder un combat à trois contre trois dans le lanceur : l'IA approche, attaque, garde, recule pour charger, change de cible. Validation : captures hors de git, aucune erreur dans les journaux.
  - Bloquée par 5.1 et 4.4.
- [ ] ⚠️ 5.3 Essai de l'auteur, en Normal, Super et Potara. À juger : les profils rangés par 38 et le contre de l'adversaire actif (design, décisions 3 et 6). Validation : avis de l'auteur noté ici.
  - Bloquée par 5.2.
