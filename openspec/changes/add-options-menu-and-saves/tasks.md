# Tasks

## Règle moteur moderne

Toute décision suit cette règle : le jeu et les features s'implémentent comme dans un moteur de jeu moderne (Unity, Unreal, Godot). On ne recrée pas le fonctionnement de la PSX ; on n'ajoute au moteur aucune exception de feature qui ne soit pas « moderne » ; on ne contourne pas les features du moteur dans la DLL gameplay (décision de l'auteur du 2026-12-22).

**Statuts :** ⏳ Todo · 🚧 In progress · 🧪 Needs testing · ✅ Done · ⚠️ Blocked. Une tâche = un commit, qui met à jour ce fichier.

**Contrôles communs**, notés « contrôles » ci-dessous :
- `dotnet build custom-tools/DbzLegendsConverter/DbzLegendsConverter.slnx` ;
- `dotnet test custom-tools/DbzLegendsConverter/DbzLegendsConverter.slnx`.

## 1. Décisions et mesures

- [x] ✅ 1.1 Reporter les réponses de l'auteur (Q1 à Q10) dans `proposal.md`, `design.md` et les specs, et créer l'ADR des décisions 2 et 3 (réglages déclarés, séparés des parties). Validation : `openspec validate add-options-menu-and-saves --strict`. **Fait le 2026-12-23** : ADR-0003.
- [x] ✅ 1.2 Établir la cadence des écrans Options et touches, et le fichier de `data/tracks/` joué par le menu ; les noter dans `docs/OPTIONS_AND_SAVE_STUDY.md` avec la méthode. Validation : deux relevés donnent la même cadence. **Fait le 2026-12-23** : un tour par balayage (59,826 images/s), deux relevés identiques ; piste 3 du disque, soit le fichier `(1).wav` (étude, §1.4 et §1.6).

## 2. Images et constantes

- [x] ✅ 2.1 Déplacer la lecture de `USAGI.B` de `USAGI_B_View` vers `PsxFormats` (`UsagiBLoader`), avec sa table lue dans `SELECT.EXE` ; le viewer l'utilise. Validation : `dotnet build custom-tools/DbzLegendsAnalyser/DbzLegendsAnalyser.slnx`, tests de `PsxFormats.Tests`, images du viewer identiques à l'octet avant et après.
  - Fait : `UsagiBLoader`, `UsagiBImages` et `PsxExeFile` (lecture d'un exécutable par adresse) dans `PsxFormats`. Le viewer trouve `SELECT.EXE` à la racine du disque, au-dessus de `SUB`. Les 25 images et leurs libellés sont identiques avant et après (SHA-256 des pixels). La table lue vaut celle que le viewer portait à la main.
  - Changement voulu : un `USAGI.B` abîmé ou un `SELECT.EXE` absent donne une erreur, au lieu d'images manquantes sans message.
- [x] ✅ 2.2 Lire dans `SELECT.EXE` et `SLPS_003.55` les positions, tailles, tables et défauts, avec contrôle d'instruction. Validation : contrôles ; un test par constante, et un test avec un octet modifié.
  - Fait : `SelectExeConstants` (187 constantes, 5 tables) et `BootExeConstants` (14 masques, défauts de la difficulté et du son, contrôle des 30 écritures). Le contrôle d'instruction est partagé avec l'écran titre (`ExeConstant`).
  - Double source : adresses lues dans le désassemblage, valeurs attendues prises dans le portage C# ; aucun écart. Chaque instruction modifiée est refusée, avec le nom de la constante. Convertisseur : 266/266.
  - Messages lus : 1, 3, 4, 5 et 9, les seuls que les specs utilisent. Les messages propres à la carte mémoire (2, 6, 7, 8) et le 10, jamais affiché, ne le sont pas.
  - Les courbes de sortie des deux écrans seront lues avec leur animation (3.1, 5.2).
- [x] ✅ 2.3 Générer le fond, les libellés, les valeurs, les 11 actions, l'image de la manette et les messages. Validation : contrôles ; vérification visuelle notée contre le viewer.
  - Fait : 4 images et 48 sprites (`OptionsScreenSource`, `OptionsAssetWriter`), découpés et placés par les constantes de `SELECT.EXE`. `SELECT.EXE`, `SLPS_003.55` et `SUB/USAGI.B` deviennent des entrées obligatoires. Convertisseur : 287/287.
  - Contre le viewer : sur les 4 images, aucun texel visible ne diffère ; les texels transparents sont ceux que le viewer montre noirs. Les deux écrans et les messages, recomposés à 320x240 depuis les fichiers générés, sont lisibles, sans sprite coupé ni décalé. Pas de comparaison avec une capture du jeu.
  - Bornes des sprites : un sprite sans échelle ni rotation est dessiné texel pour texel (`GsSortSprite`), donc en entier. Seule la manette, que le jeu laisse à l'échelle 4168/4096, perdait une colonne et une ligne ; elle est entière depuis 6.4.

- [x] ✅ 2.4 Générer le libellé 初期設定 (Q11) : 初期 en Yuji Boku, 設定 du jeu, licence jointe. Validation : contrôles ; image comparée à celle que l'auteur a approuvée.
  - Fait : `DefaultsLabel`, sprite `buttons-defaults` (80x16, cadre orange du libellé 操作設定 comme sur l'image approuvée), et `Licenses/YujiBoku-OFL.txt` dans le projet. Un test vérifie que le cadre et 設定 sont ceux du jeu, au pixel près. Convertisseur : 344/344.
  - Place prévue : sous les 11 lignes, au même pas de 17 pixels (y = 223 à 238) ; à confirmer à l'écran en 5.2.

## 3. Écran Options

- [x] ✅ 3.1 Générer `options.uiscreen` : quatre lignes, navigation en boucle, entrée et sortie animées, entrée provisoire depuis le titre. Validation : contrôles ; l'écran se charge avec le code du moteur ; durée égale à 30 et 60 images/s.
  - Débloquée : le code de la tâche 4.3 de `add-casaengine-project-converter` est dans la branche ; il n'attend plus que la recette de l'auteur.
  - Fait : `OptionsScreenUiWriter` et `OptionsScreenMotion`. Un test compare l'entrée et la sortie aux positions du jeu, image par image (32 et 32) ; les deux durent autant à 30, 60 et 144 images/s. Convertisseur : 341/341.
  - Vu dans CasaEngine.Launcher : le titre ouvre Options après son délai d'inactivité, et l'écran à l'arrêt est identique au pixel près à la recomposition de 2.3, les trois libellés non choisis étant assombris. La sortie et les touches n'ont été jouées que dans les tests, sans fenêtre.
  - Mapping de l'interface : Rond valide, Croix annule, répétition de 217 ms puis 84 ms, lues dans `SELECT.EXE`.
  - Constat : à la sortie, les lignes 操作設定 et 設定 sautent en haut de l'écran au lieu de monter. Le jeu a les pas 1,44 et 1,76, probablement une erreur pour 14,4 et 17,6. Reproduit tel quel (design, décision 9) ; l'auteur garde ce saut (2026-12-23).
  - Les valeurs montrent les défauts du jeu ; gauche, droite et valider agissent depuis 4.2 et 4.3.
- [x] ✅ 3.2 Générer la musique du menu : `.sound` streamé, en boucle, depuis la piste 3 du disque (`data/tracks/`, fichier `(1).wav`). Validation : contrôles ; écoute par l'auteur.
  - Fait : `Audio/menu-music.wav`, copie exacte de la piste, et `Audio/menu-music.sound` (streamé, en boucle depuis le début, bus `Music`). La piste devient une entrée obligatoire ; aucune ou plusieurs pistes `(1).wav`, ou un autre format, sont refusés avant toute écriture. Convertisseur : 295/295.
  - Le menu de choix du mode joue ce son (Q13, `add-mode-select-menu`). **Accord de l'auteur le 2026-12-23** : « OK musique menu », après l'écoute dans CasaEngine.Launcher (`b085b25`).
- [x] ✅ 3.3 Garder le logo et la bande verticale du menu de mode dans Options (décision de l'auteur, Q6 de `add-mode-select-menu`). Validation : contrôles ; comparaison à une capture du jeu.
  - Fait : image `menu-sheet` (page `0x0E` entière, utile aussi au menu de mode), sprites `menu-band` et `menu-logo`. Places et tailles lues dans `BuildModeMenuScreen @ 0x8002EA8C`. Convertisseur : 385/385.
  - Capture d'Options au repos faite dans PCSX-Redux le 2026-12-23 : aucun pixel d'écart sur le logo et sur les parties visibles de la bande, à un niveau de couleur près sur 32.
  - Comme dans le jeu, les deux ne bougent pas pendant l'entrée et la sortie. Tant que le titre ouvre Options directement (Q9), elles apparaissent donc d'un coup sur le noir ; le menu de mode les aura déjà à l'écran.

## 4. Réglages et sauvegarde

- [ ] 🧪 4.0 Avancer le sous-module CasaEngine jusqu'à `061506512` : sortie mono, réglages du joueur, leur liaison aux écrans, reconfiguration des touches et manettes de l'interface. Validation : builds, tests du convertisseur et de CasaEngine, titre et Options dans CasaEngine.Launcher.
  - **Ce commit n'est pas poussé** : il est seulement dans la branche locale `xcasadio/input-rebinding` de `D:/development/repo/CasaEngineMonogame`. Un clone neuf ne peut pas récupérer le sous-module avant que l'auteur pousse cette branche.
  - Fait : solution du convertisseur, `CasaEngine.Launcher` et `CasaEngine.Tests` compilés sans erreur. Convertisseur : 344/344. Dans le Launcher, le titre ouvre Options, et l'écran à l'arrêt est identique au pixel près à celui d'avant.
  - `89079c703` d'abord, puis `814dc0800`, qui le contient : le démarrage des réglages prend un paramètre de plus, et seul `ScreenHost` (tests) a dû suivre. Convertisseur : 365/365.
  - Puis `061506512`, quatre corrections de relecture sans changement d'API ni de format : les trois projets compilent, convertisseur 417/417.
  - La suite de CasaEngine n'a **pas** été lancée sur ce commit. Décision du coordinateur, 2026-12-23 : la branche passera sur le moteur commun (`D:/development/repo/ce-union`), dont la suite complète couvrira ce code. La tâche reste 🧪 jusque-là.
- [x] ✅ 4.1 Déclarer les réglages du projet et leurs défauts. Validation : contrôles ; un test compare les défauts aux octets de `SLPS_003.55`.
  - Fait : `PlayerSettingsWriter` écrit `player-settings.userSettings` (`audio.output`, `game.difficulty`), nommé par la clé `UserSettings` du projet. Convertisseur : 348/348.
  - Les touches des joueurs (`input.player1`, `input.player2`) y sont depuis 5.1.
- [x] ✅ 4.2 Lier les lignes 音楽 et 難易度 aux réglages, et 1P/2P à la présence de la manette. Validation : contrôles ; scénarios « Changement d'une valeur ».
  - Fait : quatre `selectors` en boucle dans `options.uiscreen` ; `remember_state` retrouve la ligne et les choix 1P/2P et セーブ/ロード pendant la session. Convertisseur : 351/351.
  - Les tests jouent la vraie boucle d'interface du moteur, sans fenêtre (`ScreenHost`) : sa pile d'écrans, son mapping et son service de réglages.
- [x] ✅ 4.3 Brancher セーブ et ロード, avec les panneaux de message et la lecture au démarrage. Validation : contrôles ; scénarios de `player-settings-save`, fichier absent, corrompu et non inscriptible compris.
  - Fait : `OptionsMessages`. セーブ中 (0,5 s) et ロード中 (0,25 s) sont deux calques de l'écran Options ; les trois échecs sont des écrans modaux que seul Annuler ferme. Le fond est noirci de moitié, comme la boîte semi-transparente du jeu (`0x8002826C`). Convertisseur : 364/364.
  - Limite : le moteur donne le focus à un écran à sa troisième image. Une direction appuyée dans les deux premières images d'un message déplace encore la ligne d'Options en dessous.
- [x] ✅ 4.4 Relier `audio.output` à la sortie mono. Validation : contrôles ; un rendu hors ligne donne deux canaux identiques.
  - Fait : `audio.output` déclare la cible `audio.output_mode` du moteur, qui suit le réglage tout de suite et au lancement. Un test rend un son placé à gauche avec le vrai mixeur : deux canaux identiques en モノラル, après le changement comme après une relance. Convertisseur : 365/365.

## 5. Écran des touches

- [x] ✅ 5.1 Générer le `.buttonsMapping` de jeu (11 actions réglables, directions et Start fixes), séparé de celui de l'interface. Validation : contrôles ; un test compare l'affectation à la table du jeu.
  - Fait : `GameInputWriter` écrit `game-input.buttonsMapping`, nommé par la clé `PlayerInputMapping` ; `PlayerSettingsWriter` déclare `input.player1` et `input.player2`. Le bouton de chaque action vient des masques de `SLPS_003.55` et de l'ordre des lignes de `SELECT.EXE`. Convertisseur : 366/366.
  - Aucune action n'a de touche de clavier : le jeu n'en donne pas. À décider quand un combat se jouera dans CasaEngine.
- [x] ✅ 5.2 Générer l'écran des touches, un fichier par joueur : lignes, échange, abandon, ligne « valeurs par défaut », traits vers la manette, animations. Validation : contrôles ; scénarios « Réglage des touches » et « Retour aux touches par défaut ».
  - Fait : `ButtonScreenMotion` et `ButtonScreenUiWriter` écrivent `button_config_1p` et `button_config_2p`, sur les `input_binding_rows` du moteur. 24 constantes de plus lues dans `SELECT.EXE`. Convertisseur : 417/417.
  - Les tests comparent l'entrée et la sortie, image par image, à un relevé de PCSX-Redux du 2026-12-23 ; ils jouent l'échange, l'abandon, le retour aux défauts, l'indépendance des deux joueurs et la relecture après enregistrement.
  - Dans CasaEngine.Launcher (écran 1P, au clavier) : entrée, traits, échange et sortie. À l'arrêt, contre une capture du jeu : aucun écart sur les lignes, l'en-tête et le logo ; la manette et le bout du trait sont à moins d'un pixel (échantillonnage de l'échelle 4168/4096, remplacée par 1 en 6.4). L'écran 2P demande une deuxième manette : pas vu en fenêtre.
  - Écarts voulus avec le jeu : design, décision 7.

## 6. Fin

- [x] ✅ 6.1 Mettre à jour `docs/DBZ_LEGENDS_CONVERTER.md` : nouvelles entrées, écrans générés, réglages, limites. Validation : relecture contre le code.
  - Fait. Parcours complet dans CasaEngine.Launcher, au clavier : changer 音楽 et 難易度, échanger deux touches, セーブ, relancer, retrouver les valeurs, 初期設定.
- [x] ✅ 6.2 Recette de l'auteur dans CasaEngine : parcourir les deux écrans, enregistrer, relancer, recharger. **Accord de l'auteur le 2026-12-23** : « options OK », après l'essai de la version `e0b26ef`.
  - La phrase à laquelle l'auteur répondait couvrait les réglages, l'échange des touches, la sauvegarde puis la relance, la deuxième manette si l'auteur en a une, et trois écarts avec le jeu : le fondu des valeurs, les traits bleu et jaune, les lignes échangées qui glissent à gauche.
  - L'auteur n'a pas dit si la deuxième manette avait été essayée. L'écoute de la musique du menu (3.2) n'est pas couverte.
- [x] ✅ 6.3 Déclarer les manettes 1 et 2 pour l'interface (`UIGamePads`) dans le projet généré. Validation : contrôles ; un test lit la clé écrite.
  - Fait : `UIGamePads` vaut `[1, 2]` dans le fichier de projet. Convertisseur : 417/417. L'effet avec deux vraies manettes reste à voir par l'auteur (6.2).
- [x] ✅ 6.4 Corrections demandées par l'auteur (« OK audit », 2026-12-23) : manette à l'échelle 1, retards d'ordre d'exécution retirés, images entières. Validation : contrôles ; captures avant et après.
  - Fait : design, décisions 7 et 15. Convertisseur : 421/421. Dans le Launcher : après, chaque texel de la manette tombe sur un pixel (sauf ceux que le trait couvre), et le logo ne gagne que les 3 pixels du bout du Z.
  - Pas changé : le saut de deux lignes à la sortie d'Options (choix de l'auteur), et les deux écrans 1P et 2P séparés (un plan moteur pour les paramètres d'écran est à part).
  - Constat : le titre, les libellés et les lignes bougeaient encore 1,5 image après l'en-tête, et 0,5 image après le début de la sortie. Réglé en 6.5.
- [x] ✅ 6.5 Retirer ces deux derniers décalages, s'ils viennent de l'ordre d'exécution. Validation : contrôles.
  - Fait : ils en viennent, preuve dans le design, décision 7. Les tests comparent toujours aux places relevées dans le jeu, à l'instant sans décalage. Convertisseur : 421/421.
- [x] ✅ 6.6 Relecture indépendante (`openspec/config.yaml`) et corrections confirmées. Validation : contrôles.
  - Corrigé : un `SELECT.EXE` ou un `SLPS_003.55` aux valeurs impossibles faisait planter le convertisseur, parfois après l'écriture de 86 à 94 fichiers. Tout est contrôlé avant d'écrire. Balayage ponctuel, chaque constante mise à 0, 1, 0x7FFF et 0xFFFF : 585 conversions complètes, 519 refus avec message, aucun plantage ; huit cas restent en test.
  - Corrigé : deux phrases fausses, sur les bords de la manette et du logo, et sur les identifiants stables d'une conversion à l'autre.
  - Tests ajoutés : durée de l'écran des touches à 30, 60 et 144 images/s, bout et couleur des traits, nom du fichier manquant, touches enregistrées par セーブ. Convertisseur : 432/432.
  - Pas couvert par un test : une vraie manette, le journal quand le fichier de réglages est abîmé, et l'absence de coupure au passage en mono.

## Points ouverts

- Q14, tranchée par l'auteur le 2026-12-23 (« OK relâcher ») : valider 初期設定 quand une ligne est prise doit relâcher cette ligne. Aujourd'hui, les touches reviennent aux défauts mais la ligne reste prise. Le changement se fait dans CasaEngine (lancé dans `D:/development/repo/ce-rebinding`), sans contournement dans le convertisseur. Reste ouvert ici : avancer le sous-module une fois ce changement livré, puis vérifier le comportement.

- Q12, tranchée par l'auteur le 2026-12-23 : manettes 1 et 2, par `add-ui-input-for-every-gamepad` (CasaEngine). Livré (6.3).
- Les changements CasaEngine sont approuvés par l'auteur (2026-12-23). `add-audio-mono-output`, `add-user-settings` et `add-ui-screen-settings-binding` sont dans le sous-module (4.0), pas encore archivés ni poussés. `add-runtime-input-rebinding` et `add-ui-input-for-every-gamepad` y sont aussi depuis `814dc0800`.
