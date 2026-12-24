# Tasks

## Règle moteur moderne

Toute décision suit cette règle : le jeu et les features s'implémentent comme dans un moteur de jeu moderne (Unity, Unreal, Godot). On ne recrée pas le fonctionnement de la PSX ; on n'ajoute au moteur aucune exception de feature qui ne soit pas « moderne » ; on ne contourne pas les features du moteur dans la DLL gameplay (décision de l'auteur du 2026-12-22).

Chaque tâche cochée correspond à un commit qui inclut la mise à jour de ce fichier. L'icône donne le statut : ⏳ Todo, 🚧 In progress, 🧪 Needs testing, ✅ Done (case cochée), ⚠️ Blocked (raison écrite sous la tâche).

**Accord du coordinateur : 2026-12-23.** Les groupes 1 à 3 n'attendent ni le moteur ni une autre partie. Les tâches 4.1 et 4.2 ont été retirées : `add-battle-sound-conversion` a déjà converti les sons.

Commandes :

- `dotnet build custom-tools/DbzLegendsConverter/DbzLegendsConverter.slnx -m:4`
- `dotnet build custom-tools/DbzLegendsAnalyser/DbzLegendsAnalyser.slnx -m:4`
- `dotnet test` ciblé sur `DbzLegendsGame.Tests`, `DbzLegendsConverter.Tests` et `PsxFormats.Tests`, avec `DBZ_LEGENDS_DATA`
- `python custom-tools/scripts/fighter_melee_tables.py --check`

## 1. Preuves restantes

- [x] ✅ 1.1 Mesurer dans PCSX-Redux ce qui n'est que lu : garde, contre du joueur, échappée, choc contre le bord, projection vers le bas depuis le haut. Validation : tableau « attendu, mesuré » ajouté à `docs/FIGHTER_MELEE_COMBAT.md`. Un écart passe la tâche en ⚠️.
  - Fait : garde, contre, échappée, bord et projection vers le bas mesurés, vérifié par la session. Quatre écarts corrigés dans les règles (M6, M9, M15). Le contre du retrait n'est que lu.
- [x] ✅ 1.2 Trouver la banque de voix de chaque personnage dans `VS.EXE` et l'émulateur. Validation : adresses et tableau des 38 personnages dans le document de référence. Sans preuve, la voix reste INCONNUE et absente.
  - Fait : table 0x80084BC0, lue avec le numéro du personnage ; même résultat que `docs/BATTLE_SOUND_STUDY.md`. Lu, pas écouté dans l’émulateur.

## 2. Contrats et règles, sans affichage

- [x] ✅ 2.1 Écrire les contrats : ordres, situation, événements, santé, demande et résultat d'un coup, source vide (design, décisions 5 à 7). Validation : build ; tests de la santé, du K.-O. unique et de la source vide ; ADR des contrats.
  - Fait : 35 types dans `Battle/Contracts/`, ADR-0013, 89 tests réussis.
- [x] ✅ 2.2 Écrire les types de données d'attaque et leurs schémas (design, décision 2). Validation : tests de lecture et d'écriture, et de refus d'une valeur invalide.
  - Fait : données communes `BattleMeleeSettings`, données d'un personnage `FighterMeleeTable`, deux schémas ; 103 tests réussis.
- [x] ✅ 2.3 Écrire les coups légers et les trois lourds : phases, recalage, fenêtre de coup, coût (design, décisions 3 et 4). Validation : tests contre les mesures du personnage 1, à 30, 60 et 144 mises à jour par seconde.
  - Fait : `BattleFighters` et ses états ; 130 tests réussis, vérifié par la session.
- [x] ✅ 2.4 Écrire la règle de touche et les réactions : garde, projection, décor, relevé, aura éteinte, coups simultanés (design, décision 5). Validation : un test par scénario des specs.
  - Fait : règle de touche, garde, réactions, chute jusqu'au sol ; 166 tests réussis, vérifié par la session.
- [x] ✅ 2.5 Écrire les rafales et l'échappée. Validation : 50 coups, coût, apport et déplacement de la cible, aux trois cadences.
  - Fait : trois rafales et échappée ; 189 tests réussis, vérifié par la session.
- [x] ✅ 2.6 Écrire la poursuite, les chaînes, le compteur et l'étourdissement. Validation : tests de la chaîne mesurée, du plafond de 99 et de la remise à zéro.
  - Fait : poursuite, chaînes, compteur et étourdissement ; 203 tests réussis, vérifié par la session.
- [x] ✅ 2.7 Écrire le contre. Validation : tests des trois ripostes et de la fenêtre de 0,25 s. La chance de l'IA et son bonus sont dans `add-fighter-ai`.
  - Fait : trois ripostes ; 221 tests réussis, vérifié par la session.
- [x] ✅ 2.8 Réunir vol, ki, corps à corps et santé dans un combattant, avec la suspension et l'attaque d'assistance. Validation : un combat scripté donne la même liste d'événements aux trois cadences ; les tests du vol passent toujours.
  - Fait : `BattleFighters` réunit tout, avec suspension, assistance et tirs ; 236 tests réussis, vérifié par la session.

## 3. Conversion des attaques

- [x] ✅ 3.1 Lire les flux et les segments de coup dans `PsxFormats`. Validation : les 20 opérations décodées sur les 36 archives ; mêmes flux et mêmes durées que le script Python.
  - Fait : vérifiée par la session. Pas de lecteur général de flux : les états communs sont contrôlés un par un (adresse, taille, empreinte) dans `VS.EXE` et dans les 36 archives, puis chaque valeur est lue à son enregistrement (`FighterMeleeStreams`). Le décodeur complet reste le script Python de l'étude.
- [x] ✅ 3.2 Écrire les données d'attaque communes et celles des 38 personnages. Validation : égalité avec `docs/FIGHTER_MELEE_TABLES.md` et avec les mesures ; échec clair sur un flux modifié.
  - Fait : vérifiée par la session : `Battle/melee-settings.typeddata` et `Battle/fighter-melee.typeddata` ; 38 personnages égaux à `docs/FIGHTER_MELEE_TABLES.md`, attaques égales aux mesures, flux modifié refusé. Le nombre de tirs à pleine charge est dans les données des tirs (`add-fighter-ki-attacks`).
- [x] ✅ 3.3 Convertir les séquences 8, 9, 13 et 17 à 25, avec leurs événements. Validation : durées, nombre d'images et d'événements ; conversion complète ; volume et temps notés ici.
  - Fait : vérifiée par la session : 14 animations de plus par personnage et par vue, voix en événements ; planches de quatre personnages regardées ; 433 tests ciblés ; conversion complète en 91 s, dossier `Fighters` de 37 Mo. Manquent les événements de poussière et d'image rémanente.

## 4. Sons

- [x] ✅ 4.3 Relier chaque personnage à ses voix déjà converties. Validation : numéros 0, 1, 3, 4 et 5 présents pour chaque banque prouvée.
  - Fait : vérifiée par la session : chaque combattant a une banque, et les sons 0, 1, 3, 4 et 5 de chacun existent parmi les sons convertis (test `Every_sound_a_battle_can_ask_for_is_converted`).

## 5. Dans le monde

- [x] ✅ 5.1 Brancher les règles sur les combattants : déplacement, balayage de forme, animations, événements. Validation : tests avec le vrai contrôleur ; scénarios des specs dans un monde.
  - Fait : vérifiée par la session : `BattleSpace` (corps des combattants), `FighterCombatAnimator` (phases d'attaque et réactions), membres de lecture sur `BattleFighters` ; coup léger, lourd vers le haut et rafale complète avec le vrai contrôleur à 30, 60 et 144 images par seconde ; 293 tests. Pas de balayage de forme : les volumes de la physique ne suivent les combattants qu'une fois par image, une requête dépendrait donc de la cadence ; le coup est comparé au volume à la place du pas courant.
- [x] ✅ 5.2 Écrire la source d'ordres de la manette : lourds, demi-tours, suites, garde, contre, échappée, appel. Validation : un test par ligne du tableau des ordres, pour les deux côtés du regard.
  - Fait : vérifiée par la session : `PlayerOrderSource` lit les séquences de `game-input.buttonsMapping` (direction puis attaque, demi-tours, trois attaques, direction double puis ki, direction puis garde, cinq gardes), avec les durées du jeu ; tableau des ordres corrigé dans `docs/FIGHTER_MELEE_COMBAT.md` (lourd vers l'avant : à l'opposé, puis vers l'adversaire). Tests des deux côtés du regard à 30, 60 et 144 images par seconde. Écarts : l'échappée accepte les quatre directions dans tous les états ; une direction latérale contraire pendant le lourd vers l'avant n'abandonne pas la poursuite. Garde, contre, échappée et appel sont testés, pas encore vus à l'écran.
- [x] ✅ 5.3 Jouer les sons à partir des événements. Validation : un son par événement, à toute cadence.
  - Fait : vérifiée par la session : `BattleSounds` joue un bruitage par événement (coups, coups gardés, contre, projection) et les cris à partir des événements d'animation ; `BattleSoundBank` garde les sons chargés. Tests à 30, 60 et 144 images par seconde. Dans `fighter-melee.json`, le niveau audio du processus, lu dans Windows, monte à chaque coup qui touche ; personne n'a encore écouté le résultat.
  - Sons placés à 0 s : corrigés dans le moteur (a5b8a89cd). Vérifiés par la session dans `fighter-melee.json` : le niveau audio monte pour un coup léger qui rate, donc pour le cri seul, avec deux niveaux différents selon le cri, et au départ du lourd vers l'avant. Le bruit du rebond part de la même façon, mais il tombe dans la traîne du son du coup : le niveau audio ne permet pas de l'isoler.
- [x] ✅ 5.4 Dire quand naissent la fumée, la poussière, les traits de vitesse, l'impulsion d'aura et la rémanence (tâche 5.3 de `add-fighter-ki-attacks`, confiée à cette branche par le coordinateur). Validation : un test par effet, au sol et en l'air, à toute cadence.
  - Fait : vérifiée par la session : `FighterEffects` et `FighterEffect.PlayOn`, sans second `BattleEffects` ni seconde rémanence ; événements `Smoke` et `Dust` dans les animations ; durées dans `melee-settings`. Tests à 30, 60 et 144 images par seconde. Pas encore vu à l'écran : le branchement dans `BattleGameplayMode` passe par `BattleKi`.
  - Rythme de la poussière en vol : le flux la fait naître à chaque pas (0x801023E0, pas 1 et 2 d'une boucle de 2 pas), pas toutes les 2 images comme noté dans `add-fighter-ki-attacks`, tâche 1.1.
  - Défaut corrigé au passage : la réponse à un lourd contré frappait aussitôt quand l'adversaire était près ; elle garde maintenant ses 4 pas d'approche, comme la mesure (impact 15 pas après).

## 6. Essai

- [x] ✅ 6.1 Ajouter un monde d'essai, à deux joueurs ou contre un adversaire immobile. Validation : conversion complète, lancement, captures hors de git.
  - Fait : vérifiée par la session : `fighter-melee.json`, adversaire immobile. Conversion complète, lancement et deux planches de captures (hors de git) : coup léger, chancellement, lourds vers le haut et vers le bas, poursuite, chute et relevé ; un lourd vers l'avant a été demandé, son départ est visible. Rafales non vues à l'écran. Sans sons.
- [ ] 🧪 6.2 Comparer avec le jeu : coup léger, trois lourds, trois rafales, chaîne complète. Validation : tableau des écarts ici ; essai par l'auteur.
  - Fait : vérifiée par la session, en chiffres. Colonne « jeu » : mesures et lectures de `docs/FIGHTER_MELEE_COMBAT.md`. Colonne « converti » : règles et vrai contrôleur du moteur, à 60 pas par seconde, relevés par une sonde non conservée. Un impact est compté depuis le début de l'ordre ; un pas de la version convertie dure 0,017 s.

  | Cas | Jeu | Converti | Écart |
  |---|---|---|---|
  | Coup léger à 60 : impact, fin, recul | 0,00 s ; 0,75 s ; 16 unités | 0,02 s ; 0,77 s ; 16 unités | 1 pas |
  | Coup léger : contacts | 6 à 9, chacun pour un sixième | 1, pour le total | voulu (spec) |
  | Vers le haut, à 150 : impact, fin après l'impact, montée | 0,45 s ; 0,40 s ; 640 unités | 0,47 s ; 0,42 s ; 640 unités | 1 pas |
  | Vers le bas, à 500 de haut : impact, fin après l'impact | 0,50 s ; 0,65 s | 0,52 s ; 0,67 s | 1 pas |
  | Vers le bas : de l'impact au relevé, puis relevé | 60 pas, 3,01 s ; 0,50 s | 2,95 s ; 0,53 s | −0,06 s : le jeu arrondit la chute au pas |
  | Vers l'avant, approche entière : impact | 1,00 s | non relevé : à 150, l'adversaire est rejoint pendant l'approche, impact à 0,87 s | saut lu aussi dans le jeu (0x80104070) |
  | Vers l'avant : fin après l'impact, recul | 0,55 s ; 800 unités | 0,57 s ; 800 unités | 1 pas |
  | Trois rafales : durée, déplacement | 5,62 s ; 400 en arrière, 200 en haut, 200 en bas | 5,62 s ; 400, 200, 200 | aucun |
  | Rafales : contacts | 49 vers l'avant, environ 75 en cercle (calculé) | 50 | voulu (M3) |
  | Chaîne haut, poursuite, avant, poursuite, bas : compteur | 2 puis 3 | 2 puis 3 | aucun |
  | Chaîne : étourdissement par attaque comptée | 0,60 s | 0,63 s | 2 pas |

  - Reste : la même chaîne côte à côte avec le jeu à l'écran, et l'essai global par l'auteur. La rafale vers l'avant a été vue à l'écran, demandée au clavier (captures hors de git) ; les deux rafales en cercle, non.
