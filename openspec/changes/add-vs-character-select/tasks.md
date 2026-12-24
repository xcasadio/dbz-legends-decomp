# Tasks

## Règle moteur moderne

Toute décision suit cette règle : le jeu et les features s'implémentent comme dans un moteur de jeu moderne (Unity, Unreal, Godot). On ne recrée pas le fonctionnement de la PSX ; on n'ajoute au moteur aucune exception de feature qui ne soit pas « moderne » ; on ne contourne pas les features du moteur dans la DLL gameplay (décision de l'auteur du 2026-12-22).

**Statuts :** ⏳ Todo · 🚧 In progress · 🧪 Needs testing · ✅ Done · ⚠️ Blocked. Une tâche = un commit, qui met à jour ce fichier.

**Contrôles communs**, notés « contrôles » ci-dessous, avec `DBZ_LEGENDS_DATA` vers le dossier `data` du dépôt principal :
- `dotnet build custom-tools/DbzLegendsConverter/DbzLegendsConverter.slnx -m:4` ;
- `dotnet test custom-tools/DbzLegendsConverter/DbzLegendsConverter.slnx -m:4`.

**Contrôles du jeu** : `dotnet test custom-tools/DbzLegendsGame/DbzLegendsGame.Tests -m:4`, une fois ce projet présent sur la branche.

Plan approuvé par le coordinateur le 2026-12-23, sous le mandat de l'auteur.

Les branches des menus et du combat sont réunies depuis le 2026-12-23 : 2.4 et le groupe 3 sont débloqués.

## 1. Étude

- [x] ✅ 1.1 Étudier `SELECT.EXE`, `VS.EXE` et `VSEXT.B`, écrire `docs/VS_SELECT_STUDY.md` et ce plan. Validation : `openspec validate add-vs-character-select --strict`.
- [x] ✅ 1.2 Mesurer dans PCSX-Redux l'entrée de l'écran de résultat, et comparer une capture du choix des équipes aux positions de l'étude. Validation : deux relevés identiques, notés dans l'étude avec la méthode. **Fait le 2026-12-23** : deux relevés identiques, entrée de 0,6 s ; positions, tailles, pages et palettes des deux menus égales à l'étude.

## 2. Données et images du convertisseur

- [x] ✅ 2.1 Lire dans `SELECT.EXE` les tables et les positions des deux écrans (`VsSelectConstants`). Validation : contrôles ; un test par constante, et un test avec un octet modifié. **Fait le 2026-12-23** : `VsSelectConstants`, 115 tests.
- [x] ✅ 2.2 Générer les images et sprites du choix du mode et des équipes : titre, lignes, fond, panneaux, plaques, croix, 設定終了, バトルスタート et 35 portraits. Validation : contrôles ; écrans recomposés à 320×240 et regardés ; texels comparés au fichier. Dépend de 2.1. **Fait le 2026-12-23** : 6 images, 47 sprites. Trois écrans recomposés avec les fichiers générés et comparés à des captures du jeu : sur 68 300 pixels, aucun n'est à plus de 2 niveaux sur 31 (coin du logo exclu). Portrait 37 : 14 texels du menton diffèrent de `FACE.B` sur le disque même.
- [x] ✅ 2.3 Convertir la piste 5, en généralisant la recherche de la musique du menu. Validation : contrôles ; test du fichier absent et du fichier en double. **Fait le 2026-12-23** : `Audio/result-music`, jouée une fois.
- [x] ✅ 2.4 Lire `VSEXT.B` dans `PsxFormats` et générer les images du résultat. Validation : contrôles ; test d'un fichier tronqué ; « 1P », « 2P », « COM » et « WIN » regardés. **Fait le 2026-12-23** : `ResultScreenLoader`, 2 images et 5 sprites ; les quatre mots regardés.
- [x] ✅ 2.5 Générer `fighter-roster.typeddata` et la configuration par défaut. Validation : contrôles ; 38 numéros, 35 sélectionnables, ordre comparé à la table. Dépend de 2.2. **Fait le 2026-12-24** : `fighter-roster.typeddata`, schémas inscrits par le plugin ; la configuration par défaut est celle de E. Vérifié par la session : 38 numéros, 35 sélectionnables dans l'ordre de la table 0x800206CC.

## 3. Règles sans affichage

- [x] ✅ 3.1 Remplir `BattleConfiguration` depuis le mode et les six places, sans redéfinir les types de E. Validation : contrôles du jeu ; contrôleurs par mode, places vides, équipes de un à trois. **Fait le 2026-12-23** : `VsMode` et `VsBattle` ; neuf tailles d’équipes dans les trois modes.
- [x] ✅ 3.2 Écrire `TeamSelection`. Validation : contrôles du jeu ; tous les scénarios de `vs-team-select` sur les règles ; mêmes suites d'entrées à 30, 60 et 144 images par seconde. Dépend de 3.1. **Fait le 2026-12-23** : `TeamSelection` ; tous les scénarios de règles, mêmes suites d’entrées à 30, 60 et 144 images par seconde. Le clavier attend 4.1, les durées du départ 4.4.
- [x] ✅ 3.3 Tirer l'arène et lire `game.difficulty`. Validation : contrôles du jeu ; répartition à graine fixe, et les trois difficultés. Dépend de 3.1. **Fait le 2026-12-23** : tirage dans `VsBattle.Create` (8000 tirages à graine fixe, chaque arène entre 850 et 1150 fois) et `DifficultySetting`.
- [x] ✅ 3.4 Ajouter à `GameSession`, écrite par E, les passages entre les mondes, et vérifier qu'elle survit à un changement de monde. Validation : contrôles du jeu ; test avec un vrai changement de monde ; appels répétés ignorés. Écrire l'ADR « configuration du combat et session de jeu ». Dépend de 3.3. **Fait le 2026-12-23** : `GameSession`, `GameWorlds` et ADR-0016. Vérifié par la session, avec le vrai jeu et le projet généré, par un programme temporaire : 16 changements de monde, de chaque arène au menu et retour, même session à chaque fois, seconde demande de la même image ignorée. Limite : la DLL était chargée par le programme, pas par le chargeur de plugins. `VsSelect.world`, `ModeSelect.world` et `BattleResult.world` n’existent pas encore.

## 4. Écrans

- [x] ✅ 4.1 Ajouter à `game-input` les actions de menu par joueur et celles du clavier. Validation : contrôles ; test « une touche n'agit que pour un joueur ». À faire avec 4.3, son seul utilisateur. **Fait le 2026-12-24** : trois actions par joueur, `MenuActions` et `MenuInput`. Vérifié par la session : test « une touche n'agit que pour un joueur ».
- [x] ✅ 4.2 Générer `vs_mode_select` (bande `menu-band` et logo `menu-logo` compris) et sa classe, et y relier VSバトル. Validation : contrôles et contrôles du jeu ; scénarios de `vs-mode-select` ; durée aux trois cadences. Dépend de 2.2 et 3.4. **Fait le 2026-12-24** : `VsModeSelect`, sa classe et la ligne VSバトル du menu. Vérifié par la session : tests des scénarios et des durées à 30, 60 et 144 images par seconde.
- [x] ✅ 4.3 Générer `vs_team_select` (bande et logo compris) et sa classe, sans le départ. Validation : contrôles et contrôles du jeu ; scénarios joués avec deux manettes simulées. Dépend de 2.5, 3.2, 4.1 et 4.2. **Fait le 2026-12-24** : `VsTeamSelect` et sa classe. Vérifié par la session : scénarios joués avec deux manettes simulées.
- [x] ✅ 4.4 Ajouter le départ : バトルスタート, boules, extinction de la musique, une seule demande de monde. Validation : contrôles et contrôles du jeu ; durée aux trois cadences. Dépend de 4.3. **Fait le 2026-12-24** : départ de 148 images du jeu, soit 2,47 s, comparé image par image aux valeurs de `SELECT.EXE` ; la musique s'éteint pendant l'éclatement (choix du projet). Vérifié par la session, aux trois cadences.
- [x] ✅ 4.5 Générer `battle_result`, sa classe et `BattleResult.world`. Validation : contrôles et contrôles du jeu ; gagnant affiché pour chaque mode ; touche tenue. Dépend de 1.2, 2.3, 2.4 et 3.4. **Fait le 2026-12-24** : `BattleResult`, sa classe et `BattleResult.world`. Vérifié par la session : gagnant affiché pour chaque mode, touche tenue ignorée.

## 5. Intégration

- [x] ✅ 5.1 Générer `VsSelect.world` et `ModeSelect.world`. Validation : contrôles ; les deux mondes chargés avec le code du moteur. Dépend de 4.3. **Fait le 2026-12-24** : les deux mondes, avec leur écran et leur musique. Vérifié par la session : tests qui les chargent avec le code du moteur ; l'essai dans le jeu est noté en 5.4.
- [ ] ⚠️ 5.2 Relier le départ au monde de combat. Validation : contrôles du jeu ; la configuration lue par le combat est celle du choix, pour les huit arènes. Dépend de 4.4. **Bloquée** par `add-battle-teams-and-hud` et `add-battle-arena-conversion`. Côté menus, fait le 2026-12-24 : le départ demande le monde de l'arène tirée. Reste, dans `add-battle-teams-and-hud` 5.1, le mode de combat qui lit la configuration.
- [ ] ⚠️ 5.3 Relier la fin du combat et la pause à la session. Validation : contrôles du jeu ; revanche, nouveau choix et menu, chacun deux fois de suite. Dépend de 4.5, 5.1 et 5.2. **Bloquée** par `add-battle-teams-and-hud`. Côté menus, fait le 2026-12-24 : résultat, revanche et nouveau choix essayés dans le vrai jeu, la fin du combat étant demandée par le programme d'essai. Restent les appels du combat (`add-battle-teams-and-hud` 5.5 et 6.4).
- [ ] ⚠️ 5.4 Mettre à jour `docs/DBZ_LEGENDS_CONVERTER.md` et faire le parcours complet dans CasaEngine.Launcher, dans les trois modes, avec une puis deux manettes. Validation : aucune erreur au journal ; captures comparées au jeu ; `git status` sans fichier généré ; `openspec validate --all`. Dépend de 5.3. Premier essai de la session le 2026-12-24, avec le code du jeu, le projet converti et un clavier simulé, en 1P VS COM : titre, menu, mode, équipes, départ, arène, résultat 1P, revanche, résultat COM, nouveau choix (équipes gardées), retour au mode puis au menu. Images de ce parcours : vérifié par le coordinateur. Second essai de la session le 2026-12-24, avec deux manettes simulées pour le choix des équipes et le clavier simulé pour les autres menus, sans erreur au journal : COM VS COM, un combattant par équipe, la manette 2 sans effet, résultat COM ; puis 1P VS 2P, un combattant contre trois, les deux joueurs en même temps, confirmation reprise par le joueur 2, résultat 2P, revanche, résultat 1P, retour au menu. La configuration demandée au combat est celle du choix. La fin du combat est demandée par le programme d'essai. Restent CasaEngine.Launcher même, de vraies manettes, les menus conduits à la manette et la mise à jour du guide.
- [ ] ⚠️ 5.5 Relecture indépendante et corrections. Validation : contrôles et contrôles du jeu. Dépend de 5.4.
- [ ] ⚠️ 5.6 Recette de l'auteur. Validation : accord noté ici. Dépend de 5.5.

## Points ouverts

Aucune question en attente. Réponses du coordinateur, 2026-12-23 :

- `add-ui-screen-class` est demandé à la session de `ce-ui-plans`.
- F annonce le gagnant ; E retire son panneau.
- La réunion des branches est faite (0de9936, puis e4322b7 pour les types de E).
- E écrit les types communs, sans champ de mode, et `GameSession` avec la configuration et le dernier résultat ; F y ajoute les passages entre les mondes.

## Notes de travail

- **Tests** : `testhost.exe` se figeait au lancement sur cette machine. Contournement : lancer `dotnet vstest` sur une copie de la sortie sans `testhost.exe`.
- **Clavier et écran modal** : un écran modal garde le clavier pour lui et les actions de `game-input` n'en reçoivent rien. C'est voulu par le moteur (`IUIScreen.BlocksViewsBelow`, `docs/architecture/input.md`), ce n'est pas un défaut. Un écran modal reçoit ses commandes par `ui-input` : focus, Submit, Cancel et `input_commands`. Le choix du mode et le résultat suivent cette voie. Le choix des équipes a un curseur par joueur, que `ui-input` ne distingue pas : il lit `game-input` et n'est donc pas modal. Les manettes ne passent pas par ce blocage.
