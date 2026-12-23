# Proposal

**Approuvée par le coordinateur le 2026-12-23**, sous le mandat de l'auteur : F1 à F10 sont acceptées.

## Règle moteur moderne

Toute décision suit cette règle : le jeu et les features s'implémentent comme dans un moteur de jeu moderne (Unity, Unreal, Godot). On ne recrée pas le fonctionnement de la PSX ; on n'ajoute au moteur aucune exception de feature qui ne soit pas « moderne » ; on ne contourne pas les features du moteur dans la DLL gameplay (décision de l'auteur du 2026-12-22).

Texte de l'auteur : « il faut implémenter le jeu et les features comme si on le faisait dans un moteur de jeu moderne (Unity, Unreal, Godot). On ne recrée pas le fonctionnement de la PSX, on ne rajoute pas au moteur d'exception de feature qui ne soit pas "moderne", et on ne contourne pas les features du moteur dans la DLL gameplay. »

Les durées sont en secondes. Le résultat est le même à 30, 60 et 144 images par seconde.

## Why

La ligne VSバトル du menu de mode ne mène nulle part. Il manque le choix du mode, celui des équipes, le départ vers le combat et le retour. C'est la partie F du mandat de l'auteur du 2026-12-23 (faire tout le mode VS sans validation plan par plan).

## Faits vérifiés

Détails, tables et adresses : `docs/VS_SELECT_STUDY.md`, écrite avec ce plan.

| Fait | Preuve | Niveau |
|---|---|---|
| Trois modes : 1P VS 2P, 1P VS COM, COM VS COM. Sans deuxième manette, 1P VS COM est choisi d'avance, mais 1P VS 2P reste possible | `SELECT.EXE` 0x80030EF8 | CERTAIN |
| Deux équipes de **un à trois** personnages, sur un seul écran. **Aucun doublon**, ni dans une équipe ni entre les deux | 0x80031E98 | CERTAIN |
| À deux joueurs, chacun remplit sa ligne en même temps. Sinon, le joueur 1 remplit les deux : **il choisit l'équipe de l'IA** | 0x80031E98 | CERTAIN |
| Aucun nom affiché, aucun son joué. La musique du menu continue | 0x80031E98 ; appelants de 0x80025088 | CERTAIN |
| 35 personnages dans la liste, 38 en combat. Il manque 11, 19 et 38, qui ont **le même visage** que 10, 9 et 13 | 0x800206CC, 0x80083320, octets de `FACE.B` | CERTAIN |
| La liste s'allonge avec 0x801FF002, la progression du mode histoire | 0x80055A68 et les écritures de la valeur | CERTAIN |
| L'arène est **toujours la quatrième** : le tirage part d'une valeur fixe | `VS.EXE` 0x800621AC, 0x800623EC ; deux sauvegardes d'état | CERTAIN |
| Après le combat, un écran montre « 1P WIN », « 2P WIN » ou « COM WIN », avec la piste 5. START ramène au **titre**. Pas de revanche | 0x800578E0, 0x80029200, 0x800313F4 ; `VSEXT.B` décodé et regardé | CERTAIN |

## Points non prouvés

- **PROBABLE** : l'entrée des mots de l'écran de résultat dure environ 0,2 s. Sa cadence n'a pas été mesurée (tâche 1.2).
- **INCONNU** : où les autres modes du jeu utilisent les entrées 11, 19 et 38. Sans effet ici.
- **Non vérifié** : aucun autre tirage ne passe entre le départ du hasard et le choix de l'arène. Le résultat concorde avec les sauvegardes d'état.
- **Hypothèse** : une classe de la DLL peut garder un service pendant un changement de monde par `CasaEngineGame.Services`. La tâche 3.4 le vérifie.

## Décisions prises sous le mandat

| N° | Décision | Raison |
|---|---|---|
| F1 | Les 35 personnages sont toujours disponibles | Demande de l'auteur. Le palier vient du mode histoire, qui n'existe pas encore |
| F2 | 11, 19 et 38 restent dans les données, marqués non sélectionnables | Le jeu ne les propose pas. Leur visage double une autre entrée : le joueur ne pourrait pas les distinguer |
| F3 | L'arène est tirée au hasard parmi les huit quand les équipes sont validées. Aucun écran n'est ajouté | Le jeu veut un tirage, et tombe toujours sur la même arène faute de vraie source de hasard |
| F4 | Pas de doublon ; équipes de un à trois | Règle du jeu |
| F5 | Pas de nom ni de son ajouté | Le jeu n'en a pas. Les noms ne sont pas prouvés, et un son serait inventé |
| F6 | L'écran de résultat du jeu est converti. Il propose ensuite « REMATCH », « FIGHTER SELECT » et « MODE SELECT » | Le jeu a l'image, mais ramène au titre. La demande prévoit reprise, nouveau choix et menu. Les deux premiers textes sont ceux de la partie E |
| F7 | Une revanche garde les équipes et l'arène | Accord avec la partie E |
| F8 | « FIGHTER SELECT » rouvre le choix avec les équipes du dernier combat | Le jeu garde déjà les places d'une visite à l'autre |
| F9 | Le clavier dirige le premier joueur sans manette, ou le joueur 1 si tous en ont une | Un PC peut n'avoir qu'une manette. Deux joueurs restent alors possibles dans le menu |
| F10 | La musique s'éteint pendant le dernier temps de la transition (1,64 s) | Le jeu la coupe net juste avant de charger. Une coupure sèche vient du chargement de la console |

Aucune question ne reste pour l'auteur.

## What Changes

- **Choix du mode** : écran converti, ouvert par la ligne VSバトル.
- **Choix des équipes** : écran converti, deux curseurs indépendants, règles dans une classe sans affichage.
- **Liste des personnages** en données : 38 entrées, 35 sélectionnables, dans l'ordre du jeu.
- **Session de jeu** : garde la configuration et le résultat, dont E écrit les types.
- **Départ** : boules de cristal, tirage de l'arène, passage au monde de combat.
- **Retour** : écran de résultat et sa musique, puis revanche, nouveau choix ou menu de mode.

## Dépendances

### Dans ce dépôt

| Changement | Ce que F attend | Tâches |
|---|---|---|
| **Réunion des branches des menus et du combat** | `custom-tools/DbzLegendsGame` n'existe pas sur la branche des menus. Un essai de fusion avec `xcasadio/vs-mode` donne six fichiers en conflit : `Program.cs`, `ProjectWriter.cs`, `PsxExecutable.cs` et trois documents | 3.x à 5.x |
| E `add-battle-teams-and-hud` | **écrit les types de configuration et de résultat** (sa tâche 3.1), lit la configuration, signale la fin et le gagnant | 3.x, 5.2, 5.3 |
| `add-battle-arena-conversion` | les huit arènes | 5.2 |
| `add-options-menu-and-saves` | réglage `game.difficulty` | présent sur cette branche |

**Partage avec E, tranché par le coordinateur le 2026-12-23.** E s'arrête au signal de fin, avec un `BattleResult`, et retire son panneau de fin (M7). F montre l'écran « WIN » et les choix. Le menu de pause reste à E et appelle les fonctions de `GameSession`.

### CasaEngineMonogame

| Besoin | Changement | État au 2026-12-23 |
|---|---|---|
| Valeurs passées à l'ouverture d'un écran | `add-ui-screen-open-parameters` | en cours |
| Schémas de données inscrits par le plugin | `add-plugin-data-schema-registration` | non archivé |
| Toutes les manettes dans les menus | `add-ui-input-for-every-gamepad` | non archivé |
| **Classe de jeu nommée par un écran** | **`add-ui-screen-class`** | **demandé à la session de `ce-ui-plans`, bloquant** |
| Session de jeu qui survit au changement de monde | à étudier | manque, non bloquant |

**Le manque bloquant.** `open_screen` crée toujours un `DataDrivenScreen`, qui est scellé (`GameManager.cs`, `CreateDataDrivenScreen`). Un écran en données ne peut donc ni ouvrir un écran piloté par du code, ni prévenir le jeu d'un choix. Le changement permettrait à un `.uiscreen` de nommer une classe, trouvée comme `mode_class_name` d'un `GameplayModeAsset`. Cette classe dériverait de `DataDrivenScreen` et recevrait les paramètres d'ouverture. Équivalents, de connaissance générale, à citer par leur page officielle dans le changement moteur : classe parente d'un Widget Blueprint (Unreal), script de la racine d'une scène (Godot), `MonoBehaviour` à côté d'un `UIDocument` (Unity).

**Le manque non bloquant.** Le moteur n'a pas d'équivalent de la *Game Instance* d'Unreal ou d'un *autoload* de Godot. La DLL peut inscrire un service au démarrage si l'hypothèse ci-dessus est vraie.

`add-ui-animation-step-easing` n'est pas nécessaire.

## Capabilities

### New Capabilities

- `vs-mode-select` : choix du mode VS.
- `vs-team-select` : liste des personnages, choix des deux équipes et départ.
- `battle-configuration` : comment les menus remplissent la configuration, et le tirage de l'arène.
- `battle-result-return` : résultat rendu, écran de résultat et suites.

### Modified Capabilities

Aucune. La ligne VSバトル est décrite par `vs-mode-select`.

## Impact

- `custom-tools/DbzLegendsAnalyser/PsxFormats` : lecteur de `VSEXT.B`, sur la base des lecteurs existants.
- `custom-tools/DbzLegendsConverter` : constantes, images, données, écrans, deux mondes, et les actions de menu dans `game-input`.
- `custom-tools/DbzLegendsGame` : règles, session et classes d'écran.
- `docs/` : étude, documentation du convertisseur, une ADR.

### Hors périmètre

- Équipes en combat, pause, victoire, musique du combat (E) ; IA (C).
- Déblocage par le mode histoire, et modes du jeu autres que VS.
- Écran de choix de l'arène, noms des personnages, annonces.
- Grande arène du mode 1P VS COM : l'auteur l'a placée après le morceau 6 du combat. Le mode se déduit des deux contrôleurs de la configuration.
