# Tasks

## Règle moteur moderne

Toute décision suit cette règle : le jeu et les features s'implémentent comme dans un moteur de jeu moderne (Unity, Unreal, Godot). On ne recrée pas le fonctionnement de la PSX ; on n'ajoute au moteur aucune exception de feature qui ne soit pas « moderne » ; on ne contourne pas les features du moteur dans la DLL gameplay (décision de l'auteur du 2026-12-22).

**Statuts :** ⏳ Todo · 🚧 In progress · 🧪 Needs testing · ✅ Done · ⚠️ Blocked. Une tâche = un commit, qui met à jour ce fichier.

**Contrôles communs**, notés « contrôles » ci-dessous, avec `DBZ_LEGENDS_DATA` vers le dossier `data` du dépôt principal :
- `dotnet build custom-tools/DbzLegendsConverter/DbzLegendsConverter.slnx -m:4` ;
- `dotnet test custom-tools/DbzLegendsConverter/DbzLegendsConverter.slnx -m:4`.

**Contrôles du jeu** : `dotnet test custom-tools/DbzLegendsGame/DbzLegendsGame.Tests -m:4`, une fois ce projet présent sur la branche.

Plan approuvé par le coordinateur le 2026-12-23, sous le mandat de l'auteur.

**Peuvent commencer tout de suite** : 1.2, 2.1, 2.2 et 2.3.

## 1. Étude

- [x] ✅ 1.1 Étudier `SELECT.EXE`, `VS.EXE` et `VSEXT.B`, écrire `docs/VS_SELECT_STUDY.md` et ce plan. Validation : `openspec validate add-vs-character-select --strict`.
- [ ] ⏳ 1.2 Mesurer dans PCSX-Redux l'entrée de l'écran de résultat, et comparer une capture du choix des équipes aux positions de l'étude. Validation : deux relevés identiques, notés dans l'étude avec la méthode.

## 2. Données et images du convertisseur

- [ ] ⏳ 2.1 Lire dans `SELECT.EXE` les tables et les positions des deux écrans (`VsSelectConstants`). Validation : contrôles ; un test par constante, et un test avec un octet modifié.
- [ ] ⏳ 2.2 Générer les images et sprites du choix du mode et des équipes : titre, lignes, fond, panneaux, plaques, croix, 設定終了, バトルスタート et 35 portraits. Validation : contrôles ; écrans recomposés à 320×240 et regardés ; texels comparés au fichier. Dépend de 2.1.
- [ ] ⏳ 2.3 Convertir la piste 5, en généralisant la recherche de la musique du menu. Validation : contrôles ; test du fichier absent et du fichier en double.
- [ ] ⚠️ 2.4 Lire `VSEXT.B` dans `PsxFormats` et générer les images du résultat. Validation : contrôles ; test d'un fichier tronqué ; « 1P », « 2P », « COM » et « WIN » regardés. **Bloquée** : `StgTxLoader` et `SpriteGroupPart` sont sur les branches du combat.
- [ ] ⚠️ 2.5 Générer `fighter-roster.typeddata` et la configuration par défaut. Validation : contrôles ; 38 numéros, 35 sélectionnables, ordre comparé à la table. Dépend de 2.2. **Bloquée** par `add-plugin-data-schema-registration` et la réunion des branches.

## 3. Règles sans affichage

Tout le groupe est bloqué par la réunion des branches des menus et du combat, en cours dans `vs-mode` : la DLL du jeu n'est pas sur cette branche. Le coordinateur dira quand la fusionner.

- [ ] ⚠️ 3.1 Remplir `BattleConfiguration` depuis le mode et les six places, sans redéfinir les types de E. Validation : contrôles du jeu ; contrôleurs par mode, places vides, équipes de un à trois. **Bloquée** aussi par la tâche 3.1 de `add-battle-teams-and-hud`.
- [ ] ⚠️ 3.2 Écrire `TeamSelection`. Validation : contrôles du jeu ; tous les scénarios de `vs-team-select` sur les règles ; mêmes suites d'entrées à 30, 60 et 144 images par seconde. Dépend de 3.1.
- [ ] ⚠️ 3.3 Tirer l'arène et lire `game.difficulty`. Validation : contrôles du jeu ; répartition à graine fixe, et les trois difficultés. Dépend de 3.1.
- [ ] ⚠️ 3.4 Écrire `GameSession` et vérifier qu'elle survit à un changement de monde. Validation : contrôles du jeu ; test avec un vrai changement de monde ; appels répétés ignorés. Écrire l'ADR « configuration du combat et session de jeu ». Dépend de 3.3.

## 4. Écrans

- [ ] ⚠️ 4.1 Ajouter à `game-input` les actions de menu par joueur et celles du clavier. Validation : contrôles ; test « une touche n'agit que pour un joueur ». **Bloquée** par la réunion des branches, qui touche le même fichier.
- [ ] ⚠️ 4.2 Générer `vs_mode_select` et sa classe, et y relier VSバトル. Validation : contrôles et contrôles du jeu ; scénarios de `vs-mode-select` ; durée aux trois cadences. Dépend de 2.2 et 3.4. **Bloquée** par `add-ui-screen-class` et `add-ui-screen-open-parameters`.
- [ ] ⚠️ 4.3 Générer `vs_team_select` et sa classe, sans le départ. Validation : contrôles et contrôles du jeu ; scénarios joués avec deux manettes simulées. Dépend de 2.5, 3.2, 4.1 et 4.2.
- [ ] ⚠️ 4.4 Ajouter le départ : バトルスタート, boules, extinction de la musique, une seule demande de monde. Validation : contrôles et contrôles du jeu ; durée aux trois cadences. Dépend de 4.3.
- [ ] ⚠️ 4.5 Générer `battle_result`, sa classe et `BattleResult.world`. Validation : contrôles et contrôles du jeu ; gagnant affiché pour chaque mode ; touche tenue. Dépend de 1.2, 2.3, 2.4 et 3.4. **Bloquée** par `add-ui-screen-class`.

## 5. Intégration

- [ ] ⚠️ 5.1 Générer `VsSelect.world` et `ModeSelect.world`. Validation : contrôles ; les deux mondes chargés avec le code du moteur. Dépend de 4.3.
- [ ] ⚠️ 5.2 Relier le départ au monde de combat. Validation : contrôles du jeu ; la configuration lue par le combat est celle du choix, pour les huit arènes. Dépend de 4.4. **Bloquée** par `add-battle-teams-and-hud` et `add-battle-arena-conversion`.
- [ ] ⚠️ 5.3 Relier la fin du combat et la pause à la session. Validation : contrôles du jeu ; revanche, nouveau choix et menu, chacun deux fois de suite. Dépend de 4.5, 5.1 et 5.2. **Bloquée** par `add-battle-teams-and-hud`.
- [ ] ⚠️ 5.4 Mettre à jour `docs/DBZ_LEGENDS_CONVERTER.md` et faire le parcours complet dans CasaEngine.Launcher, dans les trois modes, avec une puis deux manettes. Validation : aucune erreur au journal ; captures comparées au jeu ; `git status` sans fichier généré ; `openspec validate --all`. Dépend de 5.3.
- [ ] ⚠️ 5.5 Relecture indépendante et corrections. Validation : contrôles et contrôles du jeu. Dépend de 5.4.
- [ ] ⚠️ 5.6 Recette de l'auteur. Validation : accord noté ici. Dépend de 5.5.

## Points ouverts

Aucune question en attente. Réponses du coordinateur, 2026-12-23 :

- `add-ui-screen-class` est demandé à la session de `ce-ui-plans`.
- F annonce le gagnant ; E retire son panneau.
- La réunion des branches est en cours dans `vs-mode`. Elle libère 2.4 et le groupe 3.
- E écrit les types communs, sans champ de mode ; F garde `GameSession`.

## Reprise après l'arrêt du 2026-12-23

Le PC a été redémarré pendant 1.2, 2.1 et 2.2. Aucune de ces tâches n'est cochée.

- **1.2, mesures faites, étude à écrire.** Deux relevés identiques de l'écran de résultat (`0x800313F4`), lancés aux images 5 et 48 après la sauvegarde 3, dans PCSX-Redux sans fenêtre : un pas toutes les 3 images verticales, soit 0,05 s. Écart vertical 128 → 0 par pas de 16 px et échelle 4096 → 0 par pas de 512, en 8 pas (0,4 s). Teinte 128 → 0 par pas de 16, du cinquième au douzième pas (0,6 s en tout). Le choix du mode et celui des équipes ont été relevés dans le tableau de sprites `0x800654EC` ; reste à comparer ces valeurs à l'étude et à y écrire la méthode. Scripts et relevés : `%TEMP%/vs-select-f/emu`.
- **2.1, code écrit.** `VsSelectConstantsTests` : 115 réussis. Restent les contrôles complets.
- **2.2, code écrit.** `VsSelectSourceTests` : 24 réussis, 1 échec. `Each_portrait_is_the_face_the_battle_shows_for_the_same_number` trouve une différence pour le numéro 37 ; cause inconnue, à étudier avant toute correction. Reste à recomposer les écrans et à les regarder.
- **2.3, pas commencée.**
- **Contrat de session, à reporter dans `design.md` §6, `proposal.md` et 3.4** : `GameSession` est une seule classe, écrite par E avec la configuration et le dernier résultat ; F y ajoute les passages entre les mondes. `BattleSession` n'existe plus.
- **Tests** : `testhost.exe` se figeait au lancement sur cette machine. Contournement : lancer `dotnet vstest` sur une copie de la sortie sans `testhost.exe`.
