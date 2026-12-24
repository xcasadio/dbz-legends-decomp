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
- [ ] ⏳ 2.3 Ajouter les 16 autres commandes, dans l'ordre `CH_03`, `CH_07`, `CH_06`, `CH_16`, `CH_23`, `CH_32_2`. Validation : les 50 scènes se terminent ; comparaison au relevé pour `CH_03`, `CH_07` et `CH_32_2` ; liste des séquences d'images pour A et des effets pour B, notée ici.
- [ ] ⏳ 2.4 Simplifier les relevés en clés, et compter ce qui ne se réduit pas à une couleur ou à une échelle par élément. Validation : test des tolérances sur les 50 scènes ; tableau des clés, éléments et tailles ; conclusion écrite sur le manque 5.
- [x] ✅ 2.5 Écrire l'ADR « Super attack scenes are baked to timelines at conversion time », avec le skill `adr` et le premier numéro libre sur toutes les branches. Validation : index à jour.
  - Fait le 2026-12-23 : `docs/decisions/0015-super-attack-scenes-are-baked-to-timelines.md`, index à jour.

## 3. Première scène complète : CH_01

- [x] ✅ 3.1 Écrire `SuperSceneSelector` et `SuperSceneOutcome`. Validation : tests du tour de rôle, du personnage 36, des dégâts, du coup fatal, du ki et des places.
  - Fait le 2026-12-23. `DbzLegendsGame.Tests` : 119 réussis sur 119.
  - `BattleConfiguration.Create` refuse deux fois le même personnage : les scènes 52 et 53, qui demandent plusieurs personnages 36, ne peuvent donc pas être tirées aujourd'hui. La règle est gardée telle que la spec la décrit.
- [ ] ⏳ 3.2 Écrire les modèles et les planches de `CH_01`, avec leurs modes de transparence. Validation : test de conversion ; modèles et textures ouverts dans l'éditeur.
- [ ] ⚠️ 3.3 Écrire la cinématique, la caméra et les effets de `CH_01`. Validation : validateur du moteur sans message ; test des assets cités ; scène vue dans l'éditeur.
  - Attend `add-cutscene-sprite-animations`, `add-cutscene-transform-tracks` et `add-effect-mesh-uv-tracks` dans le moteur. Aucun n'existe encore.
- [ ] ⚠️ 3.4 Écrire `SuperScenePlayer` et le monde d'essai : fondus, figurants, passage par START, scène absente. Validation : tests du résultat appliqué une seule fois, scène vue, passée et absente ; durée et état final égaux à 30, 60 et 144 images par seconde ; temps d'image mesuré.
  - Attend 3.3.
- [ ] ⚠️ 3.5 Ajouter les sons, les répliques et la musique de `CH_01`. Validation : test des sons cités ; écoute ; plus aucun son après le passage.
  - Attend la fusion de `add-battle-sound-conversion`.
- [ ] ⚠️ 3.6 Faire la planche de comparaison de `CH_01` : huit images du jeu et de CasaEngine. Validation : planche hors de Git, écarts notés ici et corrigés ou justifiés.
  - Attend 3.4.

## 4. Les 49 autres scènes

Chaque groupe suit la même validation : contrôle automatique de la décision 8, planche par scène, écarts notés ici.

- [ ] ⚠️ 4.1 Scènes à coéquipiers déplacés : `CH_03`, `CH_11`, `CH_18`, `CH_28`, `CH_32_2`, `CH_32_3`, `CH_37`, `CH_45`.
  - Attend la fin du groupe 3, et `add-cutscene-sound-fades` pour les volumes.
- [ ] ⚠️ 4.2 Scènes à sommets déplacés qui restent : `CH_04`, `CH_06`, `CH_10`, `CH_26`, `CH_29`, `CH_31`, `CH_36`, `CH_38`, `CH_44`, `CH_49`.
  - Attend 4.1, et `add-effect-mesh-vertex-tracks` si la tâche 2.4 le confirme.
- [ ] ⚠️ 4.3 Autres scènes de `CH_BIN1`.
  - Attend 4.1.
- [ ] ⚠️ 4.4 Autres scènes de `CH_BIN2`.
  - Attend 4.1.
- [ ] ⚠️ 4.5 Remplacer les effets sautés par ceux de B dans les 26 scènes concernées. Validation : plus aucun avertissement d'effet absent.
  - Attend `add-fighter-ki-attacks`.
- [ ] ⚠️ 4.6 Brancher les séquences d'images hors vol. Validation : aucune séquence demandée n'est absente, pour les 36 archives.
  - Attend `add-fighter-melee-combat`.

## 5. Dans le combat

- [ ] ⚠️ 5.1 Relier `SuperScenePlayer` à la demande et à la fin de scène de E, et supprimer la pause d'une seconde qui le remplaçait. Validation : test d'un combat complet, avec et sans K.-O. de la cible, scène vue et passée, pour les deux équipes.
  - Attend `add-battle-teams-and-hud`. Correspond à sa tâche 6.1 : une seule des deux est à faire.
- [ ] ⏳ 5.2 Mettre à jour `docs/DBZ_LEGENDS_CONVERTER.md`, `docs/structure-ch-bin-files.md` et la fiche 4.12 de l'étude. Validation : relecture.
- [ ] ⚠️ 5.3 Conversion complète, puis essai de l'auteur : les 38 personnages, et le passage par START (M2). Validation : avis de l'auteur noté ici.
  - Attend tout ce qui précède.
