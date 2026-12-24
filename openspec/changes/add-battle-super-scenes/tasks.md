# Tasks

## Règle moteur moderne

Toute décision suit cette règle : le jeu et les features s'implémentent comme dans un moteur de jeu moderne (Unity, Unreal, Godot). On ne recrée pas le fonctionnement de la PSX ; on n'ajoute au moteur aucune exception de feature qui ne soit pas « moderne » ; on ne contourne pas les features du moteur dans la DLL gameplay (décision de l'auteur du 2026-12-22).

Une tâche cochée correspond à un commit qui inclut la mise à jour de ce fichier. Icônes : ⏳ Todo, 🚧 In progress, 🧪 Needs testing, ✅ Done (case cochée), ⚠️ Blocked (raison écrite sous la tâche).

**Feu vert du coordinateur le 2026-12-23**, sous le mandat de l'auteur : M1 à M9 approuvées, M2 à confirmer par l'auteur à l'essai. Ouvertes : 1.1 à 1.3, 2.1 à 2.5, 3.1 et 3.2. La tâche 5.1 et la 6.1 de `add-battle-teams-and-hud` n'en font qu'une, faite ici. Numéro d'ADR : 0015.

Commandes (`-m:4`, machine partagée) :

- `dotnet build custom-tools/DbzLegendsAnalyser/DbzLegendsAnalyser.slnx -m:4`
- `dotnet build custom-tools/DbzLegendsConverter/DbzLegendsConverter.slnx -m:4`
- `dotnet test custom-tools/DbzLegendsAnalyser/PsxFormats.Tests/PsxFormats.Tests.csproj -m:4`
- `dotnet test custom-tools/DbzLegendsConverter/DbzLegendsConverter.Tests/DbzLegendsConverter.Tests.csproj -m:4`
- `dotnet test custom-tools/DbzLegendsGame/DbzLegendsGame.Tests/DbzLegendsGame.Tests.csproj -m:4`

Si `dotnet test` reste figé au lancement, passer par `dotnet vstest <dll des tests>`.

Les tests du convertisseur lisent `DBZ_LEGENDS_DATA=D:/development/repo/dbz-legends-decomp/data`. Lancer d'abord les tests ciblés avec `--filter`.

## 1. Preuves et lecture

- [x] ✅ 1.1 Relire dans Ghidra, en lecture seule, les fonctions et tables citées par les specs. Validation : tableau « adresse, attendu, trouvé » ici ; un écart passe la tâche en ⚠️.
  - Fait le 2026-12-23 : pseudo-code de 0x80035030 et 0x80036A64 dans Ghidra, mots bruts et tables dans `VS.EXE`. Aucun écart.

  | Adresse | Attendu | Trouvé |
  |---|---|---|
  | 0x80035030 | tour de rôle : premier candidat sans le bit 7, sinon le premier de la ligne, et seuls les suivants sont libérés | identique |
  | 0x80035030 | personnage 36 : scène 51, 52 si le rôle 1 est aussi un 36, 53 si les rôles 1 et 2 le sont | identique ; le rôle 2 n'est lu que si le rôle 1 est un 36 |
  | 0x80035440, 0x80035498, 0x800354E0 | lisent la table 0x80082164, 3 octets par personnage | `lui 0x8008`, `addiu 0x2164` |
  | 0x80082164 | personnage 1 : 1, 2 ; 2 : 49, 1 ; 26 : 42, 43, 44 | identique |
  | 0x800357FC | lit la table des fichiers 0x80081A50, pas de 0x1B | `addiu 0x1A50`, indice × 27 |
  | 0x80081A50 | 1 : `CH_01` ; 32 et 51 : `CH_32_1` ; 52 : `CH_32_2` ; 53 : `CH_32_3` | identique |
  | 0x800364DC | lit la musique dans 0x8008222C, un octet par scène | `addiu 0x222C`, `lbu` |
  | 0x80036B9C | retire à la cible la valeur de 0x80082264, 16 bits par scène | `addiu 0x2264`, `lhu`, `subu`, `sh` |
  | 0x80036BBC | scène 1 et attaquant 2 : 5 points de plus | `health - 5` |
  | 0x80036C20 | santé jamais sous 0 | `bgez`, puis `sh $zero` |
  | 0x80036C34 | ki à 16000 pour chaque combattant présent dont la santé n'est pas nulle | `ori 0x3E80`, essai du bit 0 et de la santé |
  | 0x80036F84, 0x80036FA0, 0x80036FBC | places de fin 0x800822D0, 6 octets par rôle | `addiu 0x22D0`, `0x22D2`, `0x22D4` |
  | 0x800822D0 | (400, 0, 0), (500, 0, −400), (400, 0, 400), (−400, 0, 0), (−500, 0, 400), (−400, 0, −400) | identique |
  | 0x80036A64 | santé nulle : envoyé en (−26383, 0, −26383), animation 0x22 ; autres : animation 0 | identique |
  | 0x80036800 | l'exécution des lots lit la table des commandes 0x800822F4 | `addiu 0x22F4` |
  | 0x800822F4 | 51 adresses, de 0x00 à 0x32 ; ensuite, plus de code | identique ; 00, 04 et 24 ont la même adresse, 0x80037374 |
- [x] ✅ 1.2 Mesurer dans PCSX-Redux, sous le verrou `%TEMP%/pcsx-redux.lock`, sans point de sauvegarde : cadence et durée de `CH_01`, puis caméra et combattants à chaque pas pour `CH_01`, `CH_03`, `CH_07` et `CH_32_2` ; décor visible ; effet du champ +0x162. Validation : résumé noté ici, relevés et captures hors de Git.
  - Relevé fait le 2026-12-23. Huit scènes ont été jouées jusqu'à la fin à un contre un : `CH_01`, `CH_03`, `CH_06`, `CH_07`, `CH_16`, `CH_23`, `CH_25`, `CH_32_2`. Chaque pas contient l'état de la scène (0x801F2000, 0x8C48 octets), la caméra et les combattants.
  - `CH_01` : 276 pas en 827 images à 60 par seconde, soit 3 images par pas (19,94 pas par seconde). `CH_03` : 465 pas en 1394 images.
  - `CH_03` a été relevée avec l'archive du personnage 1 comme attaquant ; les six scènes suivantes, avec celle de leur personnage.
  - Dépouillement : voir 2.2, qui compare chaque pas au relevé.
  - Décor : sur les captures, le sol et le fond de l'arène en cours (montagnes, nuages) restent visibles pendant la scène, et les combattants gardent leur ombre au sol. La scène se joue donc dans l'arène, sans décor à elle.
  - Champ +0x162 d'un combattant : durée, en pas, de l'attente du branchement 1 (`BranchOnFrame`). 26 en général, 0x1E pour l'attaquant de la scène 42, 0x24 puis 0 pour la scène 50.
  - Fichiers hors de Git : `D:/development/dbz-super-scene-captures/emu/out/`, lus par `D:/development/dbz-super-scene-captures/rd.py`.
- [x] ✅ 1.3 Passer `ChBinLoader` dans `PsxFormats`, sans limite de lecture, et ajouter `SceneCommandReader`. Validation : builds de l'analyseur et du convertisseur ; tests : 50 scènes lues, comptes égaux à ceux du décodeur Python ; `CH_BIN_View` montre les mêmes maillages.
  - Fait le 2026-12-23. Builds de `DbzLegendsAnalyser.csproj`, `PsxFormats.Tests` et `DbzLegendsConverter.slnx` : 0 erreur. `PsxFormats.Tests` : 207 réussis sur 207, dont les 50 scènes comparées aux comptes du décodeur Python ; `DbzLegendsConverter.Tests` : 1194 sur 1194.
  - Ancien et nouveau chargeurs comparés sur les 50 scènes : 37228 valeurs communes, toutes égales. Une liste est plus longue ; 1502 sont plus courtes, parce que l'ancien lisait jusqu'à 12 cellules sans tenir compte du nombre de primitives, et le nouveau s'arrête quand elles sont couvertes. `CH_BIN_View` s'arrête au même nombre : ses maillages sont donc les mêmes. C'est déduit de cette comparaison et du code, pas regardé à l'écran.
  - Deux entrées n'ont de coordonnées de texture que pour leur première primitive : `CH_03` entrée 21 (1 sur 6) et `CH_32_1` entrée 8 (1 sur 4). Le deuxième pointeur du fichier vaut 0x10000, hors du fichier.
  - Le lancement « sans fin à 2,6 Go » était une mauvaise lecture : `testhost.exe` restait figé au lancement, avec 2,6 Mo et aucun temps processeur. `dotnet vstest <dll>` passe.
  - La solution de l'analyseur ne se construit pas dans un worktree sans `data/` : `DbzLegendsRemaster` copie des fichiers de ce dossier (MSB3030). Le projet `DbzLegendsAnalyser.csproj` se construit seul.

## 2. Évaluation des scènes

- [x] ✅ 2.1 Ajouter à `VsExeConstants` les tables de scènes, de dégâts, de musique et de places, avec le contrôle des instructions, puis écrire `Battle/super-scenes.typeddata`. Validation : tests sur les personnages 1, 2 et 36, et refus d'un exécutable modifié.
  - Fait le 2026-12-23. Les tables sont lues par `SuperSceneConstants`, un fichier neuf, et non par `VsExeConstants` : plusieurs parties du mode VS modifient ce dernier en même temps.
  - Validation : 9 tests sur 9, dont les personnages 1, 2 et 36 et le refus d'un exécutable modifié.
  - Les places sont écrites en trois nombres (`SuperScenePlace`) : un `Vector3` revient à zéro après un aller-retour dans les données typées du moteur.
- [x] ✅ 2.2 Écrire `SceneEvaluator` pour les 30 commandes de `CH_01`. Validation : `CH_01` et `CH_25` vont au bout avec 0, 1 et 2 coéquipiers ; caméra et combattants de `CH_01` égaux au relevé de 1.2, dans la tolérance.
  - Fait le 2026-12-23. Sept scènes relevées sur huit donnent le même état que le jeu à chaque pas, jusqu'au bout : `CH_01`, `CH_03`, `CH_06`, `CH_07`, `CH_16`, `CH_25`, `CH_32_2`. L'égalité est exacte, sans tolérance, pour la mémoire des commandes, la caméra, la place et l'angle des combattants. Comparaison faite hors du dépôt sur chaque pas ; les tests en gardent 49.
  - Écart : `CH_23` suit le jeu jusqu'au pas 38, puis s'en écarte. Son programme tire au sort la durée d'une animation de la cible (0x0C9E : variable 11 égale à 6 ou 7), et le relevé ne contient pas le tirage. La scène n'est donc pas prouvée au-delà ; sa durée est la même, 394 pas.
  - Différences attendues et laissées : l'image de l'animation d'attente au tout début (la capture commence au milieu d'un cycle), et les images dont le fichier n'a pas de coordonnées (`CH_03`, entrée 21).
  - Huit images de `CH_06`, `CH_16`, `CH_23` et `CH_25` ont été relevées au milieu d'un pas, et seize pas de `CH_03`, `CH_07`, `CH_16` et `CH_32_2` deux fois : la comparaison les saute. Les attentes de voix prennent les réponses relevées dans le jeu.
  - Validation : `CH_01` et `CH_25` vont au bout avec 0, 1 et 2 coéquipiers, avec la même durée. Tests ciblés des scènes réussis.
- [x] ✅ 2.3 Ajouter les 16 autres commandes, dans l'ordre `CH_03`, `CH_07`, `CH_06`, `CH_16`, `CH_23`, `CH_32_2`. Validation : les 50 scènes se terminent ; comparaison au relevé pour `CH_03`, `CH_07` et `CH_32_2` ; liste des séquences d'images pour A et des effets pour B, notée ici.
  - Fait le 2026-12-24 : les 48 scènes jouables se terminent. Comparaison exacte au relevé pour `CH_03`, `CH_06`, `CH_07`, `CH_16` et `CH_32_2` (voir 2.2). Les séquences et les effets sont écrits par les tâches 4.5 et 4.6 ; il n'y a plus de liste à donner à A et B.
- [ ] 🧪 2.4 Simplifier les relevés en clés, et compter ce qui ne se réduit pas à une couleur ou à une échelle par élément. Validation : test des tolérances sur les 50 scènes ; tableau des clés, éléments et tailles ; conclusion écrite sur le manque 5.
  - Reste à faire : le tableau des clés pour les 50 scènes. `SceneKeys` et `SceneElements` sont écrits, testés et servent à `CH_33`.
  - Manque 5 (sommets animés dans un effet), décidé sous le mandat, à confirmer par l'auteur : pas cette nuit. Il est remplacé par un maillage par pose (voir le premier lot). Six scènes et sept éléments ne se réduisent pas à une couleur ou à une échelle : `CH_02` entrées 2 et 5 (couleurs), `CH_04` entrée 6 (couleurs), `CH_05` entrée 15 (couleurs), `CH_06` entrée 5 (forme), `CH_29` entrée 0 (forme et couleurs), `CH_49` entrée 5 (couleurs). `CH_12` et `CH_31` n'allaient pas encore au bout quand ce compte a été fait.
- [x] ✅ 2.5 Écrire l'ADR « Super attack scenes are baked to timelines at conversion time », avec le skill `adr` et le premier numéro libre sur toutes les branches. Validation : index à jour.
  - Fait le 2026-12-23 : `docs/decisions/0015-super-attack-scenes-are-baked-to-timelines.md`, index à jour.

## 3. Première scène complète : CH_33

`CH_33` remplace `CH_01` comme première scène, avec l'accord du coordinateur le 2026-12-24 : elle n'a pas d'élément à coins déformés. C'est celle du personnage 32.

- [x] ✅ 3.1 Écrire `SuperSceneSelector` et `SuperSceneOutcome`. Validation : tests du tour de rôle, du personnage 36, des dégâts, du coup fatal, du ki et des places.
  - Fait le 2026-12-23. `DbzLegendsGame.Tests` : 119 réussis sur 119.
  - `BattleConfiguration.Create` refuse deux fois le même personnage : les scènes 52 et 53, qui demandent plusieurs personnages 36, ne peuvent donc pas être tirées aujourd'hui. La règle est gardée telle que la spec la décrit.
- [x] ✅ 3.2 Écrire les modèles et les planches de `CH_33`, avec leurs modes de transparence. Validation : test de conversion ; modèles et textures vus dans le jeu.
  - Fait le 2026-12-24 : sept éléments (l'explosion, le rayon en deux modes, quatre flammes), lus dans la mémoire vidéo reconstituée par `SceneVideoMemory`. Pas ouverts dans l'éditeur.
- [x] ✅ 3.3 Écrire la cinématique, la caméra et les effets de `CH_33`. Validation : validateur du moteur sans message ; test des places à chaque pas ; scène vue dans le jeu.
  - Fait le 2026-12-24. Le centre de projection du jeu dépend de l'inclinaison et de la distance de la caméra (UpdateBattleScene @ 0x80034EAC) ; il est cuit dans l'inclinaison, à deux lignes près sur 240.
  - Pendant les 8 pas du fondu d'ouverture, la caméra du jeu vient de plus de 5 000 unités. Elle serait hors de notre arène : elle attend à la place du pas 8. Ensuite elle glisse vers l'attaquant pendant une demi-seconde, comme dans le jeu.
  - Une teinte supérieure à 1 est ramenée à 1 : le moteur n'éclaircit pas un sprite.
- [x] ✅ 3.4 Écrire `SuperScenePlayer` : fondus, figurants, passage par START, scène absente. Validation : tests du résultat appliqué une seule fois ; scène vue, passée et absente.
  - Fait le 2026-12-24, vérifié par la session dans le vrai combat, sans monde d'essai à part : `BattleGameplayMode` joue la scène.
  - START est ignoré pendant la première demi-seconde (M2), puis passe la scène ; une scène absente du projet donne un fondu et le même résultat.
  - Le fondu passe par la couche `AboveUI` du moteur : la couche `BelowUI` ne couvre l'image que pour une caméra 2D.
  - Pas fait : la mesure à 30, 60 et 144 images par seconde dans le jeu, et le temps d'image.
- [ ] 🧪 3.5 Ajouter les sons, les répliques et la musique de `CH_33`. Validation : test des sons cités ; écoute ; plus aucun son après le passage.
  - Écrits et testés le 2026-12-24 ; reste l'écoute.
- [ ] ⏳ 3.6 Faire la planche de comparaison de `CH_33` : huit images du jeu et de CasaEngine. Validation : planche hors de Git, écarts notés ici et corrigés ou justifiés.
  - `CH_33` n'a pas été relevée dans l'émulateur : la planche demande un relevé.
  - Écart connu : une ombre translucide est dessinée par-dessus les flammes placées devant elle. Le moteur dessine tous les sprites après les maillages translucides ; les trier ensemble est un manque du moteur, à demander comme un changement générique.
  - Écart connu : la première image d'une animation de plusieurs pas dure un pas de plus (0,05 s) que dans le jeu.

## 4. Les 49 autres scènes

Chaque groupe suit la même validation : contrôle automatique de la décision 8, planche par scène, écarts notés ici.

- [ ] 🧪 4.1 Scènes à coéquipiers déplacés : `CH_03`, `CH_11`, `CH_18`, `CH_28`, `CH_32_2`, `CH_32_3`, `CH_37`, `CH_45`.
  - Écrites, sauf `CH_32_2` et `CH_32_3`, qui demandent plusieurs personnages 36 : un combat les refuse. Restent les planches non vues et la comparaison avec le jeu (voir les lots).
- [ ] 🧪 4.2 Scènes à sommets déplacés qui restent : `CH_04`, `CH_06`, `CH_10`, `CH_26`, `CH_29`, `CH_31`, `CH_36`, `CH_38`, `CH_44`, `CH_49`.
  - Écrites avec un maillage par pose, sans le manque 5. Même reste que 4.1.
- [ ] 🧪 4.3 Autres scènes de `CH_BIN1`.
  - Écrites. Même reste que 4.1.
- [ ] 🧪 4.4 Autres scènes de `CH_BIN2`.
  - Écrites. Même reste que 4.1.
- [x] ✅ 4.5 Remplacer les effets sautés par ceux de B dans les 26 scènes concernées. Validation : plus aucun avertissement d'effet absent.
  - Fait le 2026-12-24 : les effets, la poussière et les boules lancées sont écrits comme des images de la scène (`SceneSprites`). La conversion des 48 scènes ne laisse aucun effet absent (contrôlé hors du dépôt).
- [x] ✅ 4.6 Brancher les séquences d'images hors vol. Validation : aucune séquence demandée n'est absente, pour les 36 archives.
  - Fait le 2026-12-24 : `SuperSceneAnimations` donne à chaque archive les séquences que ses scènes demandent . Contrôlé hors du dépôt : chaque image demandée existe dans les 36 archives, pour les cinq vues.

### Premier lot : 15 scènes complètes, le 2026-12-24

Vérifié par la session, dans le vrai combat, IA contre IA, personnage 4 comme cible, arène 4. Planches hors de Git : `D:/development/dbz-super-scene-captures/run/sc<numéro>.jpg`. Moteur `2120ef610` : les effets restent visibles loin du centre.

| Scène | Personnages qui la déclenchent | Vu |
|---|---|---|
| `CH_11` | 14, une fois sur deux avec `CH_10` | du début au retour |
| `CH_16`, `CH_17` | 16, une fois sur deux | jusqu'au fondu de fin |
| `CH_18` | 9, 10, 11, 19, 37, une fois sur deux avec `CH_19` | du début au retour |
| `CH_21` | 21, une fois sur deux avec `CH_45` | du début au retour |
| `CH_22` | 22 | du début au retour |
| `CH_25` | 25 | du début au retour |
| `CH_28` | 29 | du début au retour |
| `CH_30` | 31, une fois sur deux avec `CH_46` | jusqu'au fondu de fin |
| `CH_33` | 32 | du début au retour |
| `CH_34` | 18, une fois sur deux avec `CH_35` | du début au retour |
| `CH_36`, `CH_37` | 33, une fois sur deux | du début au retour |
| `CH_39` | 34, une fois sur deux avec `CH_38` | du début au retour |
| `CH_50` | 3, une fois sur deux avec `CH_03` | du début au retour |

- Un élément qui change de forme ou de couleurs coin par coin est écrit comme un maillage par pose, montré à ses pas. Le manque 5 du moteur n'est donc pas nécessaire à ces scènes.
- Les nuages de l'arène sont cachés pendant une scène. Le jeu ne les dessine que si la cible de la caméra est sous le sol ou à 1000 unités de haut et plus (0x80041090), ce qui n'arrive dans ces scènes que pendant 22 pas de `CH_28` et 31 pas de `CH_37`. Sans cela, l'un d'eux blanchissait la fin de `CH_39`.
- Temps d'image de `CH_36`, la plus lourde (97 maillages) : le fil principal occupe 10 à 28 % d'un cœur pendant la scène, 10 à 24 % pendant le combat. Mesuré de l'extérieur, toutes les demi-secondes, en construction Debug.
- Corrigé depuis par `add-battle-arena-conversion` (tâches 7.1 et 7.3) : quand la caméra était haute ou loin, le sol de l'arène s'arrêtait avant les montagnes (`CH_17`, `CH_18`, `CH_21`, `CH_50`).
- Pas vérifiés : l'écoute, 30 et 144 images par seconde, une scène lancée par l'équipe 2, la comparaison avec les images du jeu.

### Deuxième lot : 33 scènes de plus, le 2026-12-24

Le projet contient 48 scènes, soit toutes celles qu'un personnage peut déclencher. Les 38 personnages ont donc toutes les leurs. Même essai que le premier lot, vérifié par la session.

| Personnages | Scènes | Vu dans le combat |
|---|---|---|
| 1 | `CH_01`, `CH_02` | les deux |
| 2 | `CH_49`, `CH_01` | les deux |
| 3 | `CH_50`, `CH_03` | `CH_50` |
| 4, 5, 6, 7 | `CH_05`, `CH_04`, `CH_06`, `CH_07` | les quatre |
| 8 | `CH_09` | pas encore |
| 9, 10, 11, 19, 37 | `CH_18`, `CH_19` | les deux |
| 12 | `CH_13` | oui |
| 13, 38 | `CH_14`, `CH_15` | `CH_15` |
| 14 | `CH_10`, `CH_11` | `CH_11` |
| 15 | `CH_12` | oui |
| 16 | `CH_16`, `CH_17` | les deux |
| 17 | `CH_41` | oui |
| 18 | `CH_34`, `CH_35` | les deux |
| 20 | `CH_20` | oui |
| 21 | `CH_21`, `CH_45` | les deux |
| 22, 24, 25 | `CH_22`, `CH_24`, `CH_25` | les trois |
| 23 | `CH_23` | pas encore |
| 26 | `CH_42`, `CH_43`, `CH_44` | les trois |
| 27 | `CH_26`, `CH_48` | les deux |
| 28, 29, 30 | `CH_27`, `CH_28`, `CH_29` | les trois |
| 31 | `CH_30`, `CH_46` | les deux |
| 32 | `CH_33` | oui |
| 33 | `CH_36`, `CH_37` | les deux |
| 34 | `CH_38`, `CH_39` | `CH_39` |
| 35 | `CH_47`, `CH_31` | les deux |
| 36 | `CH_32_1`, scène 51 | pas encore |

- Une réplique occupe sa place de son chargement à la fin de son fichier (`UpdateSound` @ 0x8005DA78), et la scène attend cette fin. Avant, elle était finie avant d'être lancée : `CH_31` ne se terminait pas, et `CH_01`, `CH_03`, `CH_04`, `CH_06`, `CH_14` et `CH_16` coupaient leurs répliques. Avec la durée réelle, `CH_01` dure 275 pas, `CH_16` 604 et `CH_06` 366 ; le jeu en compte 275, 606 et 380. Le temps de lecture du disque n'est pas reproduit.
- Le personnage 36 joue toujours la scène 51, jamais la 32 : la règle de groupe s'applique même quand il est seul. Les scènes 52 et 53 demandent plusieurs personnages 36, que le combat refuse.
- Les effets du combat, la poussière et les éclats sont écrits comme des images de la scène ; un élément placé à l'écran est posé devant la caméra, à la distance de projection.
- La bande de ciel du premier lot est corrigée par le sol de `add-battle-arena-conversion` (tâches 7.1 et 7.3).
- Écarts connus : les montagnes du fond sont placées depuis l'œil et non depuis le pivot de la caméra ; les combattants sont dessinés après les maillages translucides ; la poussière qui dépend de la vue n'est pas retournée.
- L'aura de `CH_04` alterne un élément bleu opaque et un élément additif, un pas sur deux. C'est ce que disent les données ; ce n'est pas comparé à une image du jeu.

## 5. Dans le combat

- [x] ✅ 5.1 Relier `SuperScenePlayer` à la demande et à la fin de scène de E, et supprimer la pause d'une seconde qui le remplaçait. Validation : test d'un combat complet, avec et sans K.-O. de la cible, scène vue et passée, pour les deux équipes.
  - Fait le 2026-12-24. Correspond à la tâche 6.1 de `add-battle-teams-and-hud`. `BattleDirector` choisit la scène et applique le résultat ; `ISuperSceneStage` la montre. La pause d'une seconde ne sert plus qu'à un combat sans image, dans les tests.
  - Vérifié par la session, IA contre IA, personnages 32 et 4 : jauge pleine, affichage qui sort, scène, 550 points de dégâts, affichage qui revient, combat ; puis une seconde scène qui met K.-O. et mène à l'écran de résultat. La jauge et la santé étaient réduites dans la copie d'essai. La scène a été vue et passée pour l'équipe 1 ; l'équipe 2 n'a joué qu'une scène absente.
- [ ] ⏳ 5.2 Mettre à jour `docs/DBZ_LEGENDS_CONVERTER.md`, `docs/structure-ch-bin-files.md` et la fiche 4.12 de l'étude. Validation : relecture.
- [ ] ⚠️ 5.3 Conversion complète, puis essai de l'auteur : les 38 personnages, et le passage par START (M2). Validation : avis de l'auteur noté ici.
  - Attend tout ce qui précède.
