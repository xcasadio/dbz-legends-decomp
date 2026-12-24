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
- [x] ✅ 2.5 Comparer l'IA au relevé de la tâche 1.2, avec les profils décalés comme dans le jeu. Validation : tableau « situation, jeu, IA » noté ici ; tout écart hors tolérance est expliqué ou corrigé.
  - Fait : pour chaque choix relevé, `FighterAiRules` tire 300 fois dans la même situation, avec le profil que le jeu a lu. Le tableau donne « nombre dans le jeu / nombre attendu de l'IA ». Somme des écarts réduits au carré : 117 pour 95 cases.

  | Situation | Choix | Jeu / IA |
  |---|---|---|
  | Libre, proche | 486 | coup 205 / 201 ; rien 85 / 81 ; bas 39 / 40 ; retrait 35 / 40 ; haut 33 / 39 ; garde 37 / 34 ; tir 29 / 32 ; reculer 23 / 19 |
  | Libre, moyen | 278 | avancer 84 / 80 ; rien 64 / 67 ; tir 35 / 35 ; bas 25 / 26 ; haut 21 / 25 ; retrait 26 / 25 ; garde 23 / 20 |
  | Libre, moyen, ki bas | 18 | recul 14 / 15 ; charge 2 / 2 ; rien 2 / 1 |
  | Libre, moyen, autre hauteur | 92 | avancer 57 / 56 ; rien 21 / 21 ; tir 9 / 10 ; charge 5 / 6 |
  | Libre, loin | 357 | avancer 199 / 223 ; rien 102 / 96 ; tir 56 / 37 |
  | Libre, loin, ki bas | 63 | charge 53 / 54 ; avancer 4 / 6 ; rien 5 / 3 ; tir 1 / 1 |
  | Libre, très loin | 174 | avancer 107 / 106 ; rien 51 / 51 ; tir 16 / 17 |
  | Libre, très loin, ki bas | 50 | charge 42 / 42 ; avancer 3 / 5 ; rien 5 / 3 ; tir 0 / 1 |
  | En déplacement, proche | 98 | coup 48 / 55 ; rien 16 / 11 ; tir 11 / 7 ; retrait 7 / 7 ; bas 5 / 6 ; haut 5 / 6 ; garde 4 / 3 ; reculer 2 / 2 |
  | En déplacement, proche, autre hauteur | 15 | rien 14 / 13 ; tir 1 / 2 |
  | En déplacement, moyen | 64 | rien 32 / 33 ; garde 10 / 10 ; tir 16 / 9 ; haut 1 / 4 ; bas 2 / 4 ; retrait 3 / 4 |
  | En déplacement, moyen, autre hauteur | 36 | rien 30 / 32 ; tir 6 / 4 |
  | En déplacement, loin | 496 | rien 441 / 426 ; tir 44 / 55 ; avancer 11 / 16 |
  | En déplacement, très loin | 33 | rien 30 / 30 ; tir 3 / 3 |
  | En garde, proche | 57 | coup 18 / 22 ; rien 26 / 19 ; retrait 3 / 4 ; bas 2 / 4 ; haut 2 / 4 ; tir 3 / 3 ; reculer 3 / 2 |
  | En garde, moyen | 55 | rien 32 / 29 ; avancer 11 / 12 ; tir 4 / 5 ; bas 1 / 3 ; retrait 5 / 3 ; haut 2 / 3 |
  | Réserve pleine, loin | 34 | avancer 20 / 22 ; rien 10 / 8 ; tir 1 / 4 ; charge 3 / 0 |
  | Réserve pleine, très loin | 19 | avancer 14 / 11 ; rien 3 / 6 ; tir 1 / 2 ; charge 1 / 0 |
  | Projeté | 162 | rien 135 / 138 ; esquive 27 / 24 |
  | Pris dans une rafale | 100 | rien 84 / 84 ; esquive 16 / 16 |
  | Coup léger qui touche | 236 | rien 147 / 138 ; rafale horaire 36 / 33 ; rafale antihoraire 19 / 33 ; rafale avant 34 / 32 |
  | Coup léger qui touche, en alerte | 20 | rafale avant 7 / 7 ; rafale horaire 8 / 7 ; rafale antihoraire 5 / 7 |
  | Projection qui touche | 56 | poursuite 44 / 40 ; rien 12 / 16 |
  | Rafale qui touche | 99 | bas 28 / 28 ; rien 29 / 26 ; haut 18 / 19 ; retrait 24 / 16 ; rafale avant 0 / 3 ; rafale horaire 0 / 3 ; rafale antihoraire 0 / 3 |

  - Les situations de moins de 15 choix (51 en tout) ne sont pas dans le tableau. « Rien » compte aussi un ordre qui répète l'action en cours et, à moins de 48 unités, une avance vers un adversaire déjà rejoint : le jeu ne montre pas la différence.
  - « Libre, loin » : 56 tirs pour 37 attendus. Contrôle sur trois combats indépendants, avec cette seule question fixée d'avance : 16 tirs pour 17,8 attendus. L'écart est attribué au hasard. Sur ces trois combats, la somme est de 67 pour 73 cases.
  - « Rafale qui touche » : la table d'alerte prévoit une autre rafale, que le jeu refuse (0x8004BD3C n'accepte que les trois lourds). L'IA la demande aussi ; les règles de A doivent la refuser.
  - Délais : un tir part au bon pas dans 209 cas sur 216. Après une projection, la suite vient en moyenne à 0,33 s dans le jeu. Ce chiffre est coupé par la fin de l'attaque, donc il ne se compare pas à la moyenne du tirage.
  - Non comparés au relevé : le contre, l'aura et le choix de la cible. Ils ne sont vérifiés que par les tests de 2.1 à 2.4.

- [x] ✅ 2.6 Prendre les contrats de A (`Battle/Contracts`), supprimer les copies de `FighterAction`, `FighterCondition` et `FighterStatus`, et écrire `FighterAiOrders`, qui implémente `IFighterOrderSource`. Validation : tests des ordres, dont `Dizzy`, `Escape` et `CallAssist`.
  - Fait : un étourdi suit la règle « touché » du jeu (même drapeau 0x4000 que l'épuisement) et n'esquive pas ; l'échappée et l'appel se terminent seuls ; l'IA n'appelle jamais de coéquipier, comme dans le jeu, où l'appel se lit sur la manette (0x8004C3E0). E tient à jour `IsActive` et `IsOpponentPlayer`, absents de `FighterView`.

## 3. Banc d'essai

- [x] ✅ 3.1 Écrire le banc simple IA contre IA, sans affichage, dans `DbzLegendsConverter.Tests`, qui lit les vrais profils (design, décision 13). Validation : les 38 personnages dans les trois difficultés, sans exception ni ordre inconnu ; durée de la série notée ici, sous une minute.
  - Fait : `SimpleBattle.cs` et `FighterAiBattleTests.cs`. Vérifié par la session : les 38 personnages dans les trois difficultés, à un, deux ou trois contre autant ; chaque combat finit, sans exception ni ordre inconnu ; toutes les actions et réactions sont vues. Neuf tests en 2,1 s. Un contre faux injecté dans l'IA est détecté.
- [x] ✅ 3.2 Écrire l'ADR en anglais « Fighter AI is a state machine driven by data profiles » (ADR-0011) et compléter le §4.9 de `docs/CASAENGINE_BATTLE_STUDY.md`. Validation : index des ADR à jour ; liens valides.
  - Fait : ADR-0011 écrite et inscrite dans l'index ; §4.9 de l'étude complété, avec le sens des tables et l'arbre de comportement inutilisable.

- [x] ✅ 3.3 Corriger les pauses de l'IA au contact : une avance choisie devant la cible était prise pour un refus et coûtait 2 s. Validation : test à 30, 60 et 144 images par seconde ; délai comparé au jeu.
  - Vérifié par la session. Dans le jeu, le combattant entre dans l'état 2 et en sort dans le même pas : `ApplyFighterCommandState` 0x8004A638 pose l'état et le bit « nouvelle entrée » (+0x22C), puis le script de l'état 2 (0x80102100) trouve la distance restante sous un pas (0x80102194) et remet l'état 0 (0x8010206C). Les compteurs repartent au pas suivant. Vu aussi par points d'arrêt : 6 avances au contact sur 6.
  - Délai jusqu'au choix suivant, sans coup reçu : jeu, 0,20 à 0,45 s, médiane 0,35 s (33 cas ; 2 autres coupés par une super attaque) ; nous, médiane 2,33 s avant (3 cas), 0,38 s après (19 cas).
  - Pauses à moins de 27 unités, tirs simulés, 12 combats de 100 s : plus de 2 s, 6 avant et 0 après ; la plus longue, 3,12 s puis 1,23 s. Dans le jeu (11 combats) : médiane 0,20 s, neuf sur dix sous 0,40 s.
  - Sans tirs, il reste 14 pauses de plus de 2 s : ce sont les tirs refusés (4.2).
  - Joueur immobile : un combat de plus de 600 s n'est pas un défaut. Dans le jeu (Normal, personnages 1, 2, 3 contre 4, 5, 6, aucune touche), un seul combattant est hors de combat après 598 s, à 573 s. Un seul combat relevé.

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
