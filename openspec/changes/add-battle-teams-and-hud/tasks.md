# Tasks

## Règle moteur moderne

Toute décision suit cette règle : le jeu et les features s'implémentent comme dans un moteur de jeu moderne (Unity, Unreal, Godot). On ne recrée pas le fonctionnement de la PSX ; on n'ajoute au moteur aucune exception de feature qui ne soit pas « moderne » ; on ne contourne pas les features du moteur dans la DLL gameplay (décision de l'auteur du 2026-12-22).

Chaque tâche cochée correspond à un commit qui inclut la mise à jour de ce fichier. L'icône donne le statut : ⏳ Todo, 🚧 In progress, 🧪 Needs testing, ✅ Done (case cochée), ⚠️ Blocked (raison écrite sous la tâche).

**Le code attend le feu vert du coordinateur.** Ensuite, les groupes 1 à 3 peuvent commencer tout de suite. Les groupes 4 à 6 attendent le moteur ou une autre partie.

Commandes :

- `dotnet build custom-tools/DbzLegendsConverter/DbzLegendsConverter.slnx -m:4`
- `dotnet build custom-tools/DbzLegendsAnalyser/DbzLegendsAnalyser.slnx -m:4`
- `dotnet test` sur `DbzLegendsConverter.Tests`, `PsxFormats.Tests` et `DbzLegendsGame.Tests`, filtré sur les classes touchées, puis en entier au groupe 7

« Trois cadences » veut dire 30, 60 et 144 mises à jour par seconde.

## 1. Preuves

- [x] ✅ 1.1 Relire dans Ghidra, en lecture seule, ce que les specs citent d'après la transcription seule : 0x8005CBE0, 0x800596E4, 0x80058120, 0x80058338, 0x8005C048, 0x8005C6E4, 0x8005CF78, 0x800578E0, 0x8005EE5C et les éclairs de 0x80042054. Validation : tableau « adresse, attendu, trouvé » sous cette tâche ; un écart corrige la spec dans le même commit.

  Relecture du 2026-12-23, dans Ghidra et par désassemblage de `VS.EXE` :

  | Adresse | Attendu | Trouvé |
  |---|---|---|
  | 0x8005CBE0 | équipes serrées ; tête n = personnage n | confirmé : la tête du personnage n est à (n − 1) × 0x1000 de `FACE.B`. Les cinq blocs d'`OV_CHR_A.B` (+0x300, +0x2300, +0x4600, +0x6400 et les palettes) ont les tailles utilisées par l'analyseur |
  | 0x800596E4 | cible = même place ; sinon premier présent (PROBABLE) | place vide : première place adverse, toujours occupée car les équipes sont serrées. **Passe à CERTAIN** |
  | 0x8005B1BC (et non 0x80058120, qui dessine les barres) | santé 20 puis 1 par pas ; ki direct ; panneaux en 8 et 4 pas | confirmé. **Deux ajouts** : une santé à 0 vide la barre aussitôt ; après une baisse, la barre attend 30 pas avant de remonter |
  | 0x80058338 | compteur à partir de 2, retournement en 8 pas | confirmé ; le contenu change au 4e pas |
  | 0x8005C048 | bandeau 8, 64, 8 pas ; places 0 à 6 contre l'IA | confirmé ; il sort plus tôt si une super attaque ou START arrive |
  | 0x8005C6E4 | limite des couleurs, défilement de 1 à 8 pixels, sortie de 8 pixels par pas | confirmé. **Précision** : pleine, la jauge clignote en entier, une fois par pas |
  | 0x8005CF78 | gagnant de la jauge = combattant actif de l'équipe favorisée | confirmé : équipe 1 si la valeur est 30000, sinon équipe 2 |
  | 0x800578E0 | résultat 3, 4 ou 5 | confirmé : équipe 1 → 3 (modes 0 et 1) ou 5 ; équipe 2 → 4 (mode 0) ou 5 |
  | 0x8005EE5C, 0x8005E1EC | volumes 82 et 54 ; durée en 3e argument (PROBABLE) | volumes confirmés. L'argument est le nombre de mises à jour d'une rampe linéaire : 16 au lancement, 40 jusqu'à 0 au départ d'une super attaque. **Passe à CERTAIN**, sauf la durée d'une mise à jour du son |
  | 0x80042054, 0x800424B0 | éclair blanc du K.-O. | montée additive de 16 sur 255 par pas, de 2,51 à 3,01 s, jusqu'à 160 ; puis descente en trois pas environ. **Corrigé le 2026-12-24 par les captures** : la couleur s'applique à une texture blanche, 128 vaut donc 1. L'écran gagne 32 sur 255 par pas et devient tout blanc |
- [x] ✅ 1.2 Mesurer dans PCSX-Redux, sous le verrou `%TEMP%/pcsx-redux.lock` : durée d'un K.-O., visage montré quand on frappe et quand on est touché, cible d'une super attaque. Validation : valeurs notées ici, captures hors de git.

  Mesures du 2026-12-23, point 7 chargé, un relevé par pas du jeu. Un pas dure 3 images d'écran.

  | Mesure | Méthode | Résultat |
  |---|---|---|
  | Durée d'un K.-O. | santé de la place 6 mise à 0 en combat | compteur à 64 au pas suivant, disparition 65 pas plus tard ; 195 images d'écran, soit 3,25 s avec le pas de détection |
  | Sens des visages | 1100 pas d'IA contre IA ; 271 pas où la jauge monte | 263 fois sur 271, l'équipe qui gagne a les bits 0x200FF et l'autre les bits 0x7F00. Aucun cas inverse. **0x7F00 = touché (2e dessin), 0x200FF = attaque (3e dessin)** : CERTAIN |
  | Cible d'une super attaque | jauge mise à 30000, cible de la place 0 mise à 7, place d'en face = 6 | la place 7 perd 500 de santé, la place 6 rien. **La cible est celle du combattant actif** : CERTAIN |
  | Rampe de volume | volume lu à chaque pas | elle avance d'un cran par pas : 82 → 15 en 33 pas au départ d'une super attaque. **Après le dernier K.-O., 82 → 0 en 16 pas** |
  | Affichage pendant une super attaque | capture au pas 25 | panneaux et jauge sont tous sortis de l'écran |
- [x] ✅ 1.3 Corriger `docs/CASAENGINE_BATTLE_STUDY.md` : durée du K.-O., équipe aidée par le multiplicateur, boutons du joueur 2. Validation : relecture ; chaque correction cite son adresse. Fait : trois lignes corrigées, adresses 0x8005A7D8, 0x80055FE4 et 0x80057064.

## 2. Lecteurs et données

- [x] ✅ 2.1 Écrire `FaceLoader` dans `PsxFormats` et l'utiliser dans `FACE_B_View`. Validation : tests sur un fichier fabriqué, une taille fausse et le vrai disque (38 têtes, 3 dessins) ; build de l'analyseur.
- [x] ✅ 2.2 Écrire `BattleHudImageLoader` dans `PsxFormats` et l'utiliser dans `OV_CHR_A_View`. Validation : tests des tailles de chaque bloc et d'un fichier tronqué ; build de l'analyseur.
- [x] ✅ 2.3 Écrire `BattleRulesConstants` : valeurs des règles et de l'affichage, avec le contrôle des instructions. Validation : tests des valeurs du design et d'une instruction modifiée.
  - Fait : 31 valeurs contrôlées instruction par instruction, multiplicateurs lus pour les deux équipes, ordre des instants du K.-O. vérifié. La santé affichée est à 0x8005B1BC ; design et spec corrigés.
- [x] ✅ 2.4 Écrire les types et schémas de données (`battle-rules`, `battle-hud-settings`, `default-battle`), et les documents du convertisseur. Validation : les documents générés se relisent ; durées en secondes contrôlées.
  - Fait : trois documents. Les niveaux de musique sont relatifs, car les fichiers ont déjà le volume du combat. Le combat par défaut (1, 2, 3 contre 4, 5, 6, arène 4) est un choix du projet.
- [x] ✅ 2.5 Écrire la planche des portraits et ses 114 sprites. Validation : tests du nombre, des tailles et du lien avec le numéro du personnage ; empreintes comparées à un décodeur écrit à part.
  - Fait : 38 têtes de 3 dessins. Planche regardée (vérifié par la session) ; empreintes égales à celles du décodeur Python écrit à part.
- [x] ✅ 2.6 Écrire la planche de l'affichage et ses sprites, avec leurs palettes, et les deux dégradés de la jauge. Validation : tests des découpes et des couleurs bleue et rouge ; planche regardée ; conversion complète sans fichier dans git ; `docs/DBZ_LEGENDS_CONVERTER.md` à jour.
  - Fait : découpes, palettes et dégradés testés ; planche regardée (vérifié par la session). Conversion complète du vrai disque en 59 s, hors du dépôt.

## 3. Règles sans affichage

- [x] ✅ 3.1 Écrire les types du contrat commun : `BattleConfiguration`, `BattleTeam`, `BattleResult`, `GameSession`, `SuperAttackRequested` et `SuperAttackFinished`. Aligner ce plan sur le contrat. Validation : tests d'une équipe vide, d'un doublon, de l'égalité et de la configuration par défaut.
  - Fait : 89 tests de `DbzLegendsGame.Tests` passent. `dotnet test` reste bloqué au lancement de `testhost.exe` sur cette machine, dans toutes les sessions. Les tests sont donc lancés avec le lanceur officiel `xunit.runner.utility`, dans un seul processus.
- [x] ✅ 3.2 Écrire `BattleRoster` : combattant actif, cibles, vaincus et remplacement. Validation : tests de chaque scénario de `battle-teams`, sauf les ordres.
  - Fait : les tests couvrent les scénarios de battle-teams, sauf les ordres. Contre un joueur, une IA sans adversaire en face suit le combattant actif.
- [x] ✅ 3.3 Écrire `PowerBalance`. Validation : tests des scénarios de `power-balance` et des trois multiplicateurs, dans les deux sens.
  - Fait : les trois multiplicateurs, dans les deux sens. Une jauge pleine ne bouge plus jusqu'à la fin de la super attaque.
- [x] ✅ 3.4 Écrire `BattleFlow` : ouverture, combat, K.-O. et K.-O. simultanés. Validation : tests des durées et de deux K.-O. à 0,03 s et 0,08 s d'écart, aux trois cadences.
  - Fait avec 3.5, dans la même classe. Les événements portent l'heure des combattants, qui s'arrête pendant une suspension ; BattleFlow la convertit.
- [x] ✅ 3.5 Ajouter à `BattleFlow` la super attaque, la victoire et le départage. Validation : tests de la jauge pleine pendant un K.-O., d'un K.-O. causé par la scène et des trois départages ; combat rejoué, identique aux trois cadences.
  - Fait : un combat daté rejoué aux trois cadences donne le même gagnant, la même suite de combattants actifs et la même jauge.
- [x] ✅ 3.6 Écrire les modèles de vue : santé suivie, ordre des panneaux, visages, compteur, bandeau et jauge. Validation : tests des durées de `battle-hud` aux trois cadences ; aucune notification quand rien ne change.
  - Fait : seul le défilement de la jauge notifie quand rien ne change. Les durées de déplacement, d'agrandissement et de retournement des panneaux appartiennent à l'écran (4.3).
- [x] ✅ 3.7 Écrire le tirage et les niveaux de `BattleMusic`, sans la lecture. Validation : test des huit séquences et d'aucune autre, avec un hasard fixé.
  - Fait. La reprise après une super attaque utilise la rampe du lancement, 0,80 s : choix du projet.
- [x] ✅ 3.8 Écrire l'ADR « Battle rules run in a gameplay mode and exchange events with the other systems », avec le skill `adr`. Prendre un numéro libre sur toutes les branches. Validation : index à jour, sources citées.
  - Fait : ADR-0012.

## 4. Écrans

- [x] ✅ 4.1 Avancer le sous-module du moteur, si une autre partie ne l'a pas fait, et inscrire les schémas par le plugin. Validation : builds et tests ; écran titre, arènes et personnages comme avant.
  - Fait par les fusions de vs-mode : sous-module à c6135b6ae, schémas inscrits par le plugin.
- [x] ✅ 4.2 Écrire l'écran du combat : panneaux et jauge centrale. Validation : chargement dans un test ; captures en 4:3 et 16:9 avec des données d'essai, comparées au jeu.
  - Fait le 2026-12-24, vérifié par le coordinateur sur une planche à côté du jeu (960×720 et 1280×720). `add-bound-screen-design-scale` n'est pas nécessaire : la classe de l'écran (ADR-0426 du moteur) suffit.
  - Les arènes déclarent `scale_ui` (ADR-0429 du moteur, commit 6ab9fe603) : sans lui, l'écran y était dessiné à l'échelle 1.
  - Essai : `battle-hud-trial.json`, un combat de 18 secondes écrit d'avance avec les vraies règles.
  - Branché dans le vrai combat : `BattleGameplayMode` est la source du HUD, et la scène `arena-battle-start` des huit arènes ouvre l'écran avant le plan d'ouverture. Vérifié par la session : combat de 120 secondes avec une super attaque, sans avertissement.
- [x] ✅ 4.3 Ajouter le compteur d'enchaînement, le bandeau et les animations des panneaux. Validation : captures aux instants 0, 0,20 et 0,40 s ; aucun travail de mise en page répété quand rien ne change.
  - Fait le 2026-12-24, vérifié par le coordinateur sur la même planche. Les captures sont prises toutes les 0,5 seconde ; les instants des mouvements sont contrôlés par les tests, qui vérifient aussi que les mouvements ne refont pas la mise en page.
  - Laissés de côté : la perspective du panneau qui se retourne et l'éclat d'un pas sur la tête.
- [x] ✅ 4.4 Écrire l'écran de pause. Validation : navigation à la manette et au clavier, depuis chaque joueur ; captures.
  - Fait le 2026-12-24, vérifié par la session dans le vrai jeu, au clavier : reprise, recommencer, choix des combattants, sans erreur. START de la manette est contrôlé par les données ; aucune manette n'a été essayée.

## 5. Combat dans le monde

- [x] ✅ 5.1 Écrire `BattleGameplayMode` et le monde de combat : entrée des six combattants, ouverture et START. Validation : test dans un monde sans affichage ; places et cibles de départ ; monde ouvert avec la configuration par défaut.
  - Fait : huit tests dans un monde sans affichage. Le projet `battle.json` ouvre le combat par défaut. Vérifié par la session sur le disque converti.
- [x] ✅ 5.2 Brancher les joueurs : possession, quatre actions de changement, caméra sur le combattant actif et sa cible. Validation : tests des deux joueurs et des trois sortes de combat, avec des entrées simulées.
  - Fait. Un joueur au clavier contre l'IA : vérifié par le coordinateur, 40 s de combat.
- [x] ✅ 5.3 Ajouter la pause. Validation : tests de l'arrêt du temps, des sons et de la musique, de la reprise exacte et de `TimeScale` rendu à 1 en quittant le monde.
  - Fait : `BattlePause`. L'arrêt des sons à l'oreille reste à écouter.
- [ ] 🧪 5.4 Ajouter la disparition après un K.-O. : clignotement, éclaircissement et éclairs. Validation : test des instants aux trois cadences ; captures comparées au jeu.
  - Fait : clignotement du combattant et de son ombre, et éclair blanc (`KnockOutLook`), avec des tests aux trois cadences. La visibilité s'inverse à chaque pas (0x80056C64).
  - Manque : l'éclaircissement. Il attend une couleur de sprite plus forte que 1 dans le moteur ; `AnimatedSpriteComponent.Color` s'arrête à 1. Reste donc cette décision de l'auteur sur le moteur.
  - Clignotement, éclair blanc et fondus validés dans le jeu par l'auteur le 2026-12-24.
- [x] ✅ 5.5 Ajouter la fin : le résultat va une fois à `GameSession`. Validation : test d'un second combat dans la même partie ; aucune entité ni aucun son du combat précédent ne reste.
  - Fait : résultat envoyé une seule fois, testé aux trois cadences. Vérifié par la session dans le vrai jeu, au clavier : deux combats complets à la suite dans la même partie, le second après FIGHTER SELECT ; dans un autre essai, un combat relancé par REMATCH. Mémoire entre 58 et 146 Mo, sans hausse continue.
- [ ] 🧪 5.6 Jouer la musique, avec ses niveaux et sa reprise. Validation : tests des niveaux par phase ; écoute à noter en 🧪 si personne n'a écouté.
  - Branchée, avec les sons des coups. Niveaux par phase et reprise testés ; personne n'a encore écouté.

- [x] ✅ 5.7 Tourner chaque combattant vers sa cible dans le combat : le mode calculait la direction sans l'appliquer au corps, donc le moteur montrait toujours la vue de face (vu par l'auteur le 2026-12-24). Validation : test des six combattants et d'un changement de cible aux trois cadences, qui échoue sans la correction ; 741 tests du jeu. Validé dans le jeu par l'auteur le 2026-12-24.

## 6. Branchement des autres parties

- [x] ✅ 6.1 Super attaques de D : faite par la tâche 5.1 de `add-battle-super-scenes`. Cocher ici quand elle est fusionnée.
  - Fusionnée. Seule la scène 33 existe ; les autres super attaques donnent leur résultat sans image et l'écrivent dans le journal.
- [x] ✅ 6.2 Brancher santé, apports, enchaînements et visages de A. Validation : test d'un combat à coups réels jusqu'à la victoire ; un seul type par notion.
  - Fait : combats joués par l'IA jusqu'à la victoire, aux trois cadences.
- [x] ✅ 6.3 Brancher l'IA de C sur les combattants sans joueur. Validation : dix combats IA contre IA finissent, sans erreur.
  - Fait : dix combats de trois contre trois, chacun avec un hasard différent, vont jusqu'au résultat dans un test sans affichage.
- [x] ✅ 6.4 Brancher la configuration de F, et appeler sa revanche et ses retours depuis la pause. Validation : du menu au combat, revanche, puis retour au choix des combattants.
  - Vérifié par la session dans le vrai jeu, au clavier : du titre au combat ; depuis le résultat, REMATCH attend un nouvel appui sur START, FIGHTER SELECT garde les équipes et mène à un nouveau combat fini, MODE SELECT revient au menu des modes ; depuis la pause, RESTART et FIGHTER SELECT. Pas essayé avec une vraie manette.

## 7. Contrôles finaux

- [ ] ⚠️ 7.1 Convertir le vrai disque et jouer un combat complet dans chacune des trois sortes. Validation : tous les tests ; captures comparées au jeu ; cadence et mémoire notées ici ; `openspec validate --all`.
  - Vérifié par la session : vrai disque converti, combats complets de 1P contre COM, de COM contre COM, et de 1P contre 2P avec deux manettes simulées (équipes, combat jusqu'au K.-O., résultat commandé par 2P). Pas essayé avec de vraies manettes.
  - Pause et résultat, vérifiés par la session dans le vrai jeu avec CasaEngine b3dc93ee3 (ADR-0430), sans protection dans `BattlePause` : START ferme la pause sans la rouvrir, puis la rouvre au second appui ; un joueur ferme la pause ouverte par l'autre ; B tenu à la fermeture ne donne pas de coup ; « haut » tenu agit tout de suite ; REMATCH avec le bouton tenu, au clavier et à la manette simulée, laisse le combat dans son ouverture jusqu'à un nouvel appui. Les entrées des joueurs sont fermées pendant la pause (`IsInputEnable`) : sinon, un appui sous la pause et un appui juste après donnaient une esquive.
  - Captures comparées au jeu par la session le 2026-12-24 (PCSX-Redux, un contre un, même arène ; ouverture, K.-O. pas à pas, fin, résultat). Trois écarts nets corrigés : l'éclair du K.-O. s'arrêtait à 63 % de blanc ; la fin coupait à 0,80 s, sans fondu au noir de 1,60 s ; l'ouverture apparaissait sans sortir du noir. Le projet doit être reconverti.
  - Concordent : panneaux, jauge, début du clignotement, montée et chute de l'éclair, entrée des mots et du fond du résultat.
  - Écarts notés, non corrigés : pendant un K.-O., la caméra du jeu montre le vaincu de près, la nôtre garde les deux combattants ; après, elle est plus loin du gagnant. Le fondu d'ouverture a environ 0,2 s d'avance, à cause de la première image après le chargement. L'éclaircissement du vaincu manque (tâche 5.4).
  - Reste : la suite complète, passée sur `vs-mode`.
- [ ] ⚠️ 7.2 Relecture indépendante, puis correction de ce qui est confirmé. Validation : constats et suites notés ici.
  - Attend 7.1.

## Points ouverts

- **Moteur : couleur d'un sprite.** `AnimatedSpriteComponent.Color` s'arrête à 1. L'éclaircissement du vaincu attend une couleur plus forte ; rien ne le remplace.
- **Moteur : ouvrir un écran.** Un mode de jeu n'a pas de méthode publique pour ouvrir un écran. La pause passe par l'action de cinématique `OpenScreen`.
- **Moteur : corps déjà dans une limite.** Quand un balayage de `CharacterControllerComponent` part d'une forme qui touche déjà une limite, il rend un contact sans normale : le corps ne bouge plus, dans aucune direction, et le contact ne le signale pas. Un combattant restait ainsi figé au plafond et le combat ne finissait pas. La marge du contrôleur est maintenant à la taille du corps (0,25 au lieu de 0,03, réglage prévu par le moteur) : 0 blocage sur 12 000 essais, contre 60. Dans le moteur, un corps devrait toujours pouvoir sortir d'une limite ; à proposer.

## Workflow follow-up

- Essai par l'auteur : lisibilité des panneaux, changement de combattant et pause.
- Archivage du changement après cet essai.
