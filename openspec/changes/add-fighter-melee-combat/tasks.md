# Tasks

## Règle moteur moderne

Toute décision suit cette règle : le jeu et les features s'implémentent comme dans un moteur de jeu moderne (Unity, Unreal, Godot). On ne recrée pas le fonctionnement de la PSX ; on n'ajoute au moteur aucune exception de feature qui ne soit pas « moderne » ; on ne contourne pas les features du moteur dans la DLL gameplay (décision de l'auteur du 2026-12-22).

Chaque tâche cochée correspond à un commit qui inclut la mise à jour de ce fichier. L'icône donne le statut : ⏳ Todo, 🚧 In progress, 🧪 Needs testing, ✅ Done (case cochée), ⚠️ Blocked (raison écrite sous la tâche).

**Aucun code avant l'accord du coordinateur.** Les groupes 1 à 4 n'attendent ni le moteur ni une autre partie. La tâche 2.1 passe en premier : B, C, D et E l'attendent.

Commandes :

- `dotnet build custom-tools/DbzLegendsConverter/DbzLegendsConverter.slnx -m:4`
- `dotnet build custom-tools/DbzLegendsAnalyser/DbzLegendsAnalyser.slnx -m:4`
- `dotnet test` ciblé sur `DbzLegendsGame.Tests`, `DbzLegendsConverter.Tests` et `PsxFormats.Tests`, avec `DBZ_LEGENDS_DATA`
- `python custom-tools/scripts/fighter_melee_tables.py --check`

## 1. Preuves restantes

- [ ] ⏳ 1.1 Mesurer dans PCSX-Redux ce qui n'est que lu : garde, contre du joueur, échappée, choc contre le bord, projection vers le bas depuis le haut. Validation : tableau « attendu, mesuré » ajouté à `docs/FIGHTER_MELEE_COMBAT.md`. Un écart passe la tâche en ⚠️.
- [ ] ⏳ 1.2 Trouver la banque de voix de chaque personnage et le contenu des bruitages 1 à 22, dans `VS.EXE` et l'émulateur. Validation : adresses et tableau des 38 personnages dans le document de référence. Sans preuve, la voix reste INCONNUE et absente.

## 2. Contrats et règles, sans affichage

- [ ] ⏳ 2.1 Écrire les contrats : ordres, situation, événements, santé, demande et résultat d'un coup, source vide (design, décisions 5 à 7). Validation : build ; tests de la santé, du K.-O. unique et de la source vide ; ADR des contrats.
- [ ] ⏳ 2.2 Écrire les types de données d'attaque et leurs schémas (design, décision 2). Validation : tests de lecture et d'écriture, et de refus d'une valeur invalide.
- [ ] ⏳ 2.3 Écrire les coups légers et les trois lourds : phases, recalage, fenêtre de coup, coût (design, décisions 3 et 4). Validation : tests contre les mesures du personnage 1, à 30, 60 et 144 mises à jour par seconde.
- [ ] ⏳ 2.4 Écrire la règle de touche et les réactions : garde, projection, décor, relevé, aura éteinte, coups simultanés (design, décision 5). Validation : un test par scénario des specs.
- [ ] ⏳ 2.5 Écrire les rafales et l'échappée. Validation : 50 coups, coût, apport et déplacement de la cible, aux trois cadences.
- [ ] ⏳ 2.6 Écrire la poursuite, les chaînes, le compteur et l'étourdissement. Validation : tests de la chaîne mesurée, du plafond de 99 et de la remise à zéro.
- [ ] ⏳ 2.7 Écrire le contre et la règle de chance. Validation : tests des trois ripostes, de la fenêtre de 0,25 s et du bonus par difficulté.
- [ ] ⏳ 2.8 Réunir vol, ki, corps à corps et santé dans un combattant, avec la suspension et l'attaque d'assistance. Validation : un combat scripté donne la même liste d'événements aux trois cadences ; les tests du vol passent toujours.

## 3. Conversion des attaques

- [ ] ⏳ 3.1 Lire les flux et les segments de coup dans `PsxFormats`. Validation : les 20 opérations décodées sur les 36 archives ; mêmes flux et mêmes durées que le script Python.
- [ ] ⏳ 3.2 Écrire les données d'attaque communes et celles des 38 personnages. Validation : égalité avec `docs/FIGHTER_MELEE_TABLES.md` et avec les mesures ; échec clair sur un flux modifié.
- [ ] ⏳ 3.3 Convertir les séquences 8, 9, 13 et 17 à 25, avec leurs événements. Validation : durées, nombre d'images et d'événements ; conversion complète ; volume et temps notés ici.

## 4. Sons

- [ ] ⏳ 4.1 Lire les banques VAB et les échantillons VAG dans `PsxFormats`. Validation : tests des en-têtes et du décodage, comparés à un décodeur écrit à part.
- [ ] ⏳ 4.2 Écrire les bruitages du corps à corps en `.wav` et en assets de son. Validation : les 12 bruitages de la spec existent, avec une durée non nulle ; écoute par l'auteur.
- [ ] ⚠️ 4.3 Écrire les voix des 38 personnages. Validation : numéros 0, 1, 3, 4 et 5 présents pour chaque banque prouvée.
  - Bloquée par la tâche 1.2.

## 5. Dans le monde

- [ ] ⚠️ 5.1 Brancher les règles sur les combattants : déplacement, balayage de forme, animations, événements. Validation : tests avec le vrai contrôleur ; scénarios des specs dans un monde.
  - Bloquée par `add-battle-flight` 5.1, `add-character-flying-movement` et les trois changements de sprites du moteur.
- [ ] ⚠️ 5.2 Écrire la source d'ordres de la manette : lourds, demi-tours, suites, garde, contre, échappée, appel. Validation : un test par ligne du tableau des ordres, pour les deux côtés du regard.
  - Bloquée par `add-battle-flight` 5.2, `add-input-sequence-recognition` et `add-runtime-input-rebinding`.
- [ ] ⚠️ 5.3 Jouer les sons à partir des événements. Validation : un son par événement, à toute cadence.
  - Bloquée par les tâches 4.2 et 5.1.

## 6. Essai

- [ ] ⚠️ 6.1 Ajouter un monde d'essai, à deux joueurs ou contre un adversaire immobile. Validation : conversion complète, lancement, captures hors de git.
  - Bloquée par les tâches 5.1 à 5.3 et `add-target-group-camera`.
- [ ] ⚠️ 6.2 Comparer avec le jeu : coup léger, trois lourds, trois rafales, chaîne complète. Validation : tableau des écarts ici ; essai par l'auteur.
  - Bloquée par la tâche 6.1.
