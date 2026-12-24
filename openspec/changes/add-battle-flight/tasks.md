# Tasks

## Règle moteur moderne

Toute décision suit cette règle : le jeu et les features s'implémentent comme dans un moteur de jeu moderne (Unity, Unreal, Godot). On ne recrée pas le fonctionnement de la PSX ; on n'ajoute au moteur aucune exception de feature qui ne soit pas « moderne » ; on ne contourne pas les features du moteur dans la DLL gameplay (décision de l'auteur du 2026-12-22).

Chaque tâche cochée correspond à un commit qui inclut la mise à jour de ce fichier. L'icône donne le statut : ⏳ Todo, 🚧 In progress, 🧪 Needs testing, ✅ Done (case cochée), ⚠️ Blocked (question écrite sous la tâche, arrêt).

**Plan approuvé par l'auteur le 2026-12-23 (« OK vol, menu et sons »), option A pour les 7 questions.** Les tâches 1.1, 1.2, 2.1 à 2.3 et 3.1 à 3.3 n'attendent pas le moteur. ADR réservées : 0007 et 0008.

Commandes :

- `dotnet build custom-tools/DbzLegendsConverter/DbzLegendsConverter.slnx`
- `dotnet build custom-tools/DbzLegendsAnalyser/DbzLegendsAnalyser.slnx`
- `dotnet test` sur `DbzLegendsConverter.Tests`, `PsxFormats.Tests` et, dès la tâche 3.1, `DbzLegendsGame.Tests`

## 1. Preuves et socle

- [x] ✅ 1.1 Relire dans Ghidra, en lecture seule, les adresses citées par les specs et pas encore relues le 2026-12-23. Validation : un tableau « adresse, attendu, trouvé » sous cette tâche. Un écart passe la tâche en ⚠️.
  - Fait le 2026-12-23 : instructions brutes du fichier `VS.EXE` et décompilation Ghidra, en lecture seule. **Aucun écart.**

    | Adresse | Attendu | Trouvé |
    |---|---|---|
    | 0x8008302C, 0x8008307C | vitesses avant et arrière, personnage 1 : 37 et 35 | identique ; lues à 0x8004A734 et 0x8004A774 |
    | 0x8004A638 | × 15 / 10 avec l'aura, départ par quarts | 0x8004A7B4 à 0x8004A7F4 |
    | 0x80083968, 0x8004A108 | colonne 8 × 100 / 28 | 0x8004A368 à 0x8004A394 ; 42 pour le personnage 1 |
    | 0x8004A518 | charge +300, plafond 16000 | 0x8004A598, 0x8004A61C |
    | 0x8004AA9C | esquive : 15 pas, 50 par pas | 0x8004ACE0, 0x8004ACEC |
    | 0x8004AD80 | angles : 0x400 haut, ±0x400 côtés, 0x600 bas | identique |
    | 0x80048C20 | deux appuis à 4 pas au plus, gardés 5 pas | 0x80048CA8, 0x80048D50 |
    | 0x80049A24 | aura : Haut ou Bas + Triangle, ou Triangle en vol | identique |
    | 0x8004FD24 | coût de l'aura à chaque pas | identique, sauf en pause |
    | 0x8004CD84 | fin d'épuisement : ki remonté à 400 | 0x8004CE40 ; seuil d'entrée 400 à 0x8004B0F0, 60 pas + 1 à 0x8004B12C |
    | 0x80047740 | teinte 0xFF avec l'aura, 0x80 sans | 0x80047794, 0x800477C0 |
    | 0x800512CC | ±480, hauteur 0 à 768 | 0x80051460 à 0x8005149C |
    | 0x80054E24 | un pas qui sort est refusé en entier | identique |
    | 0x80083DBA, 0x80083DDE, 0x80083D72 | (160, 0, 0), (−160, 0, 0), santé 1600, ki 16000 | identique ; copiées par 0x800594B4 |
    | 0x80027670 | distance, cible et angles du combat ; passage après START | 0x8002797C à 0x80027A54, 0x8002895C à 0x80028A78 |
    | 0x8002796C | 80 pas au moins | 0x80027938 (0x50) |
    | 0x80040F78, 0x80041090 | 80 nuages, 500 − valeur, échelle 5, visibles si la cible est négative ou vaut 1000 et plus | 0x80041180, 0x800410CC, 0x80040F9C, 0x80041090 |
    | 0x80082720, 0x80082738 | images 96×32 et 88×40 | identique |
    | 0x80041724, 0x80041AA8, 0x80041D20 | sol, montagnes, défilement | déjà contrôlés par `VsExeConstants` |
    | 0x80102078, 0x80102100, 0x801022DC | attente 0 et 1 ; avancer 3 puis 5, 2 si la pente passe 45° ; arrêt à 25 unités | identique |
    | 0x801024E4, 0x8010264C, 0x80102690 | recul 4 puis 6, sans changer de hauteur | identique |
    | 0x80102898, 0x801028C4 | esquive : séquence 5 | identique |
    | 0x80102AA4, 0x80102AF4, 0x80102B10, 0x80102B34 | charge 15 puis 16 | identique |
    | 0x80103EA8 | épuisement 14 | identique |
- [x] ✅ 1.2 Mesurer dans PCSX-Redux, sous le verrou `%TEMP%/pcsx-redux.lock`, ce qui manque. Validation : valeurs notées ici, captures hors de git.
  - Après START, en mode 0 : hauteur, inclinaison, distance et angle à chaque pas, jusqu'au cadrage de combat.
  - Sens de Droite et Gauche à l'écran, pour chacun des deux camps.
  - Vitesses d'un second personnage, le plus lent en avant (numéro 25, 31 par pas).
  - Cadence réelle avec deux auras allumées : images de l'écran par pas de jeu.
  - Fait le 2026-12-23, en deux lancements, état forcé en mémoire depuis la même sauvegarde :

    | Mesure | Résultat |
    |---|---|
    | Après START | par pas : hauteur −9 jusqu'à −192, inclinaison −1 jusqu'à 208, distance −4 jusqu'à 1316, angle +32 jusqu'à 2062 ; 80 pas quand l'angle est déjà proche, jusqu'à environ 150 sinon |
    | Fin du passage | l'inclinaison (208 à 192) et la distance (1316 à 1024) changent en un seul pas ; la cible glisse en 8 pas, jusqu'à −120 |
    | Droite, à l'écran | vers la caméra si le combattant est à gauche de l'image, vers le fond s'il est à droite ; Gauche fait l'inverse |
    | Numéro 25, avancer | 7, 7, 14, 21, 28, puis 31 par pas |
    | Numéro 25, reculer | 7, 14, 21, 28, puis 30 par pas ; arrêt à −480 |
    | Numéro 25, aura | 64 de ki par pas |
    | Cadence | 3 images de l'écran par pas ; 77 pour 26 pas avec deux auras |

  - Le passage après START est lancé en forçant l'état du combat, pas avec le bouton.
  - **Deux corrections de la spec**, relevées image par image : le recul montre la séquence 6 dès le départ, sauf en sortie d'esquive, de charge ou d'épuisement ; la charge ne montre jamais la séquence 15.
- [ ] 🧪 1.3 Avancer le sous-module `custom-tools/CasaEngineMonogame` jusqu'à un commit qui contient les changements moteur, puis recontrôler les API du design. Vérifier que le brouillard agit dans la couche `Background` et que la couleur d'un sprite animé peut doubler. Validation : builds et tests passent ; écran titre, arènes et personnages se chargent comme avant.
  - Sous-module à `7ae249675` (branche commune du moteur). Builds et tests ciblés réussis. Vérifié par la session, au Launcher : le brouillard agit dans la couche `Background`.
  - Manque du moteur : `AnimatedSpriteComponent` n'a pas de facteur de couleur au-dessus de 1, donc l'aura ne peut pas doubler l'éclat du combattant. À revoir avec `5b7a9894d`.
  - Reste 🧪 tant que les changements du moteur ne sont pas archivés. L'écran titre et les menus ne sont pas revus par cette session.

## 2. Données et images

- [x] ✅ 2.1 Compléter `VsExeConstants` : vitesses, coût de l'aura, esquive, charge, limites, positions, caméra, nuages (design, décisions 2, 6 et 10). Validation : tests des valeurs du design pour les personnages 1 et 25, et d'une instruction modifiée.
  - Fait : les valeurs sont dans un fichier à part, `BattleFlightConstants.cs`, pour ne pas gêner les autres sessions. 41 constantes et 10 suites d’instructions de calcul contrôlées en entier. Tests ciblés : 99 réussis. Personnage 25 : 31, 30, aura 64 par pas.
- [x] ✅ 2.2 Convertir les séquences 2 à 6 et 14 à 16 des 36 archives (design, décision 11). Validation : tests des durées en secondes et du nombre d'images ; volume et temps de conversion notés ici.
  - Fait : 10 animations de plus par archive, dans `FighterFlightAnimations.cs`, au rythme relevé dans l'émulateur. 36 planches de 639×1279 au plus, 3240 sprites, 2160 animations par vue. Conversion complète en 8 s ; 5472 fichiers et 16 Mo pour les personnages (espace disque).
  - La charge et l'épuisement n'ont que deux dessins, l'un pour les 2 vues de dos, l'autre pour les 3 autres ; la planche les garde une seule fois.
  - *Modifié par la tâche 3.5 :* un seul rythme de recul, toute la séquence 2, plus de séquence 15.
  - Tests : 136 sur les personnages, 70 dans `PsxFormats.Tests`, tous réussis.
- [x] ✅ 2.3 Lire et écrire l'image des nuages des 8 arènes. Validation : test des tailles, 96×32 ou 88×40 ; empreintes comparées à un décodeur écrit à part.

## 3. Règles du vol, sans affichage

- [x] ✅ 3.1 Créer `custom-tools/DbzLegendsGame/` et ses tests, les types de données et la copie de la DLL par le convertisseur (design, décisions 1 et 2). Validation : builds ; le projet généré se charge avec la DLL ; les données se relisent.
  - Fait : `DbzLegendsGame.dll` copiée à côté du fichier de projet, `GameplayDllName` écrit. Deux documents dans `Battle/` : `flight-settings.typeddata` et `fighter-flight.typeddata`. 387 tests du convertisseur réussis ; conversion complète sans erreur.
  - Un schéma s'inscrit sur le gestionnaire d'assets du projet, que le plugin ne reçoit pas : le script qui lira les données (tâche 5.1) appellera `BattleData.Register` une seule fois.
  - Limites, positions, caméra, nuages et délais d'appui seront écrits dans leurs propres assets, aux tâches 4.3 et 5.1 à 5.4.
- [x] ✅ 3.2 Écrire le ki, l'aura, la charge et l'épuisement (specs du même nom). Validation : tests des durées et des coûts à 30, 60 et 144 images par seconde.
  - Fait : `FighterEnergy`, sans dépendance au moteur. L'instant où le ki atteint 400 est calculé dans la mise à jour : durées et coûts ne dépendent pas de la cadence. 13 tests réussis.
  - Le ki s'arrête à 400 quand l'aura le vide. Le jeu, par pas de 42, descend un peu plus bas (364 mesuré) avant de remonter à 400.
- [x] ✅ 3.3 Écrire les états et la direction voulue : avancer, reculer, esquiver (design, décisions 3 et 4). Validation : tests contre les trajectoires mesurées du design, à 30, 60 et 144 images par seconde.
  - Fait : `FighterFlight` reçoit les ordres et les positions, et rend une direction, une vitesse et une accélération (`FlightMotion`). Elle ne connaît pas le contrôleur. Elle utilise `FiniteStateMachine` du moteur. 75 tests réussis, à 30, 60 et 144 mises à jour par seconde.
  - Les tests déplacent le combattant avec un corps d'essai, qui suit la règle d'accélération écrite dans `add-character-flying-movement`. Le vrai contrôleur sera testé à la tâche 5.1.
  - *Remplacé par la tâche 3.4.* Esquive à droite, comparée au relevé pas par pas : même distance finale à 1 % près, et toute la courbe à moins de 25 unités, soit un demi-pas du jeu. L'arrivée est environ 3° plus loin autour de l'adversaire.
  - Avancer vise un point à 25 unités devant l'adversaire, à sa hauteur : c'est ce que donne l'arrêt mesuré en (280, 0, 283).
  - Un recul arrêté par une limite ne reprend qu'après un nouvel appui sur Bas. Confirmé par l'auteur le 2026-12-23.
  - Une esquive lancée pendant la charge allume l'aura, comme dans `DecodeCommandFlagsClear`.

- [x] ✅ 3.4 Retirer les effets du calcul par pas de la console (décision de l'auteur du 2026-12-23, « OK moderne » ; design, décisions 3 et 12). Validation : tests des distances de l'esquive de côté, identiques à 30, 60 et 144 mises à jour par seconde ; builds et tests.
  - Fait : plus d'historique des positions ni de retard de visée. L'esquive de côté suit un angle de 20° vers l'extérieur : 307, 377, 657 et 1057 unités pour des départs à 50, 120, 400 et 800.
  - Tolérances : les tests de l'esquive de côté ne comparent plus au relevé du jeu, dont la règle est différente. Ils exigent 0,5 unité, parce que la courbe est calculée exactement.
  - Épuisement : 60 pas au lieu de 61.
  - Les autres cas sont listés dans le design (décision 12) et posés à l'auteur (questions 8 à 14).

- [x] ✅ 3.5 Appliquer les réponses de l'auteur aux questions 8 à 14 (« OK relecture vol », 2026-12-23) dans le code, les données, les tests et le plan. Validation : builds, tests, conversion complète et `openspec validate --all`.
  - Accélération : 0,20 s. En 0,5 s depuis l'arrêt : 295 unités, contre 283 dans le jeu.
  - Animations : 8 de vol par archive au lieu de 10. `back` remplace `back-ground` et `back-air`, à 0,20 s par image ; `forward-steep` a ses trois images, dont la première est un dessin de l'attente en l'air ; `sequence-15` est retirée. 3060 sprites et 1800 animations par vue.
  - `BattleFlightConstants` ne lit plus la mémoire des appuis, la règle des nuages ni les vitesses de caméra après START.
  - Restent à faire dans les tâches bloquées : nuages (4.3), appuis (5.2), caméra (5.3).
- [x] ✅ 3.6 Fusionner `xcasadio/fighter-sprite-plan` (images entières, commit `65eceb6`) et vérifier les images du vol (design, décision 11). Validation : tests des deux branches, conversion complète, comparaison des projets générés avant et après.
  - 262 sprites sur 3060 retrouvent des pixels, soit 194 dessins sur 2160. Les 3060 gardent leur origine et leurs anciens pixels, avec une ligne et une colonne de plus. Planches de 644×1214 au plus, au lieu de 639×1199.
  - Tests : 425 pour le convertisseur, 75 pour `DbzLegendsGame`, 70 pour `PsxFormats` dans la branche des personnages et 78 ici.

## 4. Décor de combat

- [ ] 🧪 4.1 Remplacer le cylindre par le panneau qui suit la caméra, et mettre sol et panneau dans la couche `Background` (design, décision 8). Validation : tests de la place, de l'horizon droit, du défilement et de la largeur en 16:9 ; comparaison du plan d'ouverture avant et après.
  - Fait : panneau de 7168 unités, placé et tourné par `ArenaScript`, sol et panneau dans la couche `Background`. Tests de la place, du pied, du haut et de la largeur en 4:3, 16:9 et 21:9.
  - Vérifié par la session, au Launcher : ouverture, passage au combat, combat au sol et en l'air. Le panneau disparaissait après START, parce qu'un modèle est statique par défaut : corrigé par une politique d'entité dynamique, avec un test.
  - Attend l'œil de l'auteur.
- [ ] 🧪 4.2 Refaire le brouillard des 8 arènes (design, décision 9). Validation : test de l'éclaircissement à 100 et 1000 unités de haut ; écarts de couleur avec les captures du jeu notés ici.
  - Fait par la session des arènes : intensité 8, test de l'éclaircissement à toute hauteur de caméra. Vérifié par la session : le brouillard agit encore après le passage du sol dans la couche `Background`.
  - Les écarts de couleur avec les captures du jeu n'ont pas été remesurés ici.
- [ ] 🧪 4.3 Ajouter les 80 nuages, toujours visibles (design, décision 10). Validation : tests des places et de l'image ; comparaison avec une capture du jeu.
  - Fait : 80 nuages par arène et par monde d'essai, tests des places et de l'image. Vérifié par la session, au Launcher.
  - Comparé au jeu dans PCSX-Redux le 2026-12-24, 15 captures : adversaires à 768 et 0, 768 et 400, 768 et 768, à cinq places.
  - Un combattant en haut, l'autre au sol : le jeu montre les nuages, et un nuage proche peut blanchir l'image.
  - Repris à états égaux le 2026-12-24, 8 états : quand un coup envoie l'adversaire au-dessus du joueur, les nuages, lointains compris, éclaircissent au plus 5 % de l'image dans le jeu, contre 44 % chez nous dans le pire des trois cas mesurés et 8 % après correction. Cause : notre caméra trop loin, derrière une rangée de nuages. Corrigé par la limite de distance (design, décision 6), avec un test.
  - Les deux en haut, ou à 768 et 400 : le jeu cache tous les nuages. Ils restent visibles ici, selon le choix de l'auteur (question 11, option A).

## 5. Vol dans l'arène

- [ ] 🧪 5.1 Écrire le combattant : contrôleur en mode vol, animations, ombre et limites (design, décisions 3, 7 et 11). Validation : tests dans un monde sans affichage, trajectoires et limites comprises.
  - Le moteur commun est là (fusion de `0de9936`). DLL de jeu écrite : `FighterBody`, `BattleSteps`, `FighterAnimator`, `FlightTrialMode`. 129 tests réussis dans `DbzLegendsGame.Tests`, trajectoires et limites comprises, à 30, 60 et 144 images par seconde. Reste le monde écrit par le convertisseur (5.4).
  - Monde écrit et vérifié par la session, au Launcher : images, ombre au sol, arrêt aux limites. L'éclat du combattant avec aura manque : `AnimatedSpriteComponent` n'a pas de facteur de couleur au-dessus de 1, aussi dans `5b7a9894d`. L'aura elle-même est dessinée par `add-fighter-ki-attacks`, qui lit `HasAura`.
- [ ] 🧪 5.2 Écrire les actions du joueur et les doubles appuis, sans mémoire des appuis (design, décision 5). Validation : tests des appuis simulés, dont deux appuis trop espacés et l'esquive sans aura.
  - Fait : `PlayerOrderSource` produit les ordres du contrat commun pour avancer, reculer, charger, garder et tirer.
  - Esquives ajoutées avec les suites de touches du moteur `7ae249675` : deux appuis en 0,20 s. 133 tests réussis dans `DbzLegendsGame.Tests`.
  - Vérifié par la session, au clavier : avancer, reculer, charger, aura, esquives haute, droite et gauche. Esquive basse vue loin des limites le 2026-12-24.
  - Manette vérifiée par les tests seulement (`GamePadOrdersTests`) : du bouton simulé à l'ordre du combattant, avec le fichier écrit par le convertisseur et l'entrée du moteur, à 30, 60 et 144 images par seconde. Aucune vraie manette n'a été essayée.
- [ ] 🧪 5.3 Écrire la caméra de combat et le mouvement adouci de 4 s après START (design, décision 6). Validation : tests des cinq distances du réglage, et, pour une grille de positions en 4:3 et 16:9, des deux combattants dans l'image et du décor qui la couvre.
  - Fait : caméra de groupe et mouvement de 4 s. Test sur toutes les paires d'une grille de 36 places, en 4:3 et 16:9 : la plus grande image d'un combattant tient en entier, et le décor couvre l'image. Ce test remplace les cinq distances à 1 % (coordinateur, 2026-12-23).
  - Vérifié par la session, au Launcher. Le retard identique à 30, 60 et 144 images par seconde n'a pas de test ici : il dépend du composant du moteur.
  - Distance la plus grande passée de 3840 à 2850 le 2026-12-24, contre la tache blanche des coups vers le haut. À confirmer par l'auteur.
  - Souplesse à régler par l'auteur.
- [ ] 🧪 5.4 Écrire le monde d'essai (question 7). Validation : test du monde relu, références résolues ; le projet démarre sur l'écran titre.
  - Fait : `fighter-flight.json`, adversaire au sol, et `fighter-flight-air.json`, adversaire à 400 unités de haut. Tests des mondes, des références et des fichiers de lancement ; le projet démarre toujours sur l'écran titre.
  - 278 tests ciblés du convertisseur réussis. La suite complète revient à la session d'intégration.

## 6. Vérification et fin

- [ ] 🧪 6.1 Lancer une conversion complète et essayer le monde dans l'éditeur, puis Play : avancer, reculer, quatre esquives, charge, aura, épuisement, bords. Régler avec l'auteur la souplesse de la caméra, l'enchaînement après une esquive, et juger les images du recul et du vol à forte pente. Validation : journal sans erreur, `git status` propre, écarts avec les captures notés ici. La tâche reste 🧪 tant que l'auteur n'a pas essayé le vol.
  - Conversion complète réussie, puis deux mondes essayés au clavier par la session, avec captures et sans avertissement au journal. Restent une vraie manette et l'éditeur.
  - Vérifié par le coordinateur le 2026-12-24, sur `fighter-flight-air.json` : ouverture, START, avancer vers l'adversaire en l'air, arrêt devant lui, recul, arrêt.
  - Épuisement vérifié par la session le 2026-12-24 : 19 s d'aura vident le ki, avancer est refusé, puis de nouveau accepté après la récupération.
- [x] ✅ 6.2 Mettre à jour `docs/DBZ_LEGENDS_CONVERTER.md`, et enregistrer en ADR la DLL de jeu et le décor qui suit la caméra (skill `adr`). Validation : liens vérifiés, index à jour.
  - Fait le 2026-12-24 : ADR-0007, ADR-0008, index, sections « Battle arenas » et « Flight » de la documentation. Liens vérifiés par script.
- [ ] 🧪 6.3 Lancer les builds, tous les tests et `openspec validate --all`, puis faire vérifier le changement par l'agent `verifier`. Validation : sorties et verdict notés ici.
  - Le 2026-12-24 : builds réussis ; 133 tests de `DbzLegendsGame.Tests` et 284 tests ciblés du convertisseur réussis ; `openspec validate --all` : 10 réussis, 0 échec.
  - Reste la suite complète, lancée par la session d'intégration sur `xcasadio/vs-mode`, et la relecture par `verifier` : cette session a pour consigne de ne pas lancer d'autre agent.
  - `openspec` refusera l'archivage tant que la spec de l'arène n'est pas archivée.
