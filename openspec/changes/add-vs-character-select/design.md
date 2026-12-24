# Design

## Context

Motivation, faits et décisions F1 à F10 : `proposal.md`. Tables, positions et adresses : `docs/VS_SELECT_STUDY.md`.

État du code :

- Branche des menus : titre, menu de mode, Options, musique, réglages, `MainMenu.world`. Tous les écrans sont des `.uiscreen` écrits par le convertisseur (ADR 0002).
- Combat : `custom-tools/DbzLegendsGame`, arènes, combattants, types de E. Réuni avec les menus le 2026-12-23.
- Moteur : `ce-union`, à `e0cd0e080`.

## Goals / Non-Goals

**Goals :**
- Aller de VSバトル au combat, et en revenir, sans perdre les équipes.
- Garder les règles du choix hors de l'affichage, pour les tester à toute cadence.
- Donner aux parties C et E un contrat stable.

**Non-Goals :**
- Ajouter un écran d'arène, des noms, des sons ou un déblocage.
- Changer les menus déjà faits, sauf la ligne VSバトル.

## Decisions

### 1. Images et mise en page en données, règles en code

Les quatre écrans sont des `.uiscreen` générés. Trois ont besoin d'une petite classe dans la DLL du jeu :

| Écran | Classe | Ce que la donnée ne sait pas faire |
|---|---|---|
| `vs_mode_select` | `VsModeSelectScreen` | choisir la ligne de départ selon la manette 2, retenir le mode |
| `vs_team_select` | `VsTeamSelectScreen` | deux curseurs, doublons, validation |
| `battle_result` | `BattleResultScreen` | montrer le gagnant, lancer la revanche |

Le menu de mode reste entièrement en données : VSバトル reçoit une commande `open_screen`.

*Règle moderne* : c'est la séparation habituelle entre un Widget Blueprint et sa classe parente.
*Écarté* : écrire toutes les règles en données. Il faudrait des conditions, des compteurs et un focus par joueur dans le format d'écran.

### 2. L'écran nomme sa classe : `add-ui-screen-class`

Aujourd'hui, une commande en données ne peut pas ouvrir ces classes. Contrat attendu du moteur :

- un champ facultatif de l'enveloppe nomme la classe, trouvée comme `mode_class_name` ;
- la classe dérive de `DataDrivenScreen`, garde animations et commandes, et lit les paramètres d'ouverture ;
- une classe absente ou d'un autre type fait échouer le chargement, avec un message qui la nomme ;
- l'éditeur affiche l'écran sans exécuter la classe.

*Écarté* : un monde à part dont le script empile l'écran. La musique reprendrait au début, et le mode n'arriverait pas. Ce serait un contournement.

### 3. Les règles du choix : `TeamSelection`

Une classe sans affichage ni moteur. Elle reçoit la liste des personnages, le mode, et à chaque mise à jour les commandes des deux joueurs et le temps écoulé. Elle expose les six places, le curseur et l'état de chaque ligne, et un résultat : en cours, quitté ou terminé.

- Les commandes du joueur 1 passent avant celles du joueur 2. Une demande simultanée du même personnage a donc toujours la même issue.
- La répétition compte en secondes. Une longue image peut donner plusieurs pas ; aucun n'est perdu.
- L'écran lit l'état et l'affiche. Il ne décide de rien.

### 4. Entrées par joueur

`game-input` reçoit des actions de menu fixes, non réassignables : quatre directions, valider, annuler. Le moteur copie déjà ces actions par joueur (`PlayerInputMappings`).

Une touche de clavier presse l'action de tous les joueurs. Le clavier a donc ses propres actions, lues pour un seul joueur (F9).

*Limite* : cette règle vaut pour le menu. En combat, le clavier suit `add-battle-flight`.
*Manque du moteur, non bloquant* : un focus d'interface par joueur, comme le `MultiplayerEventSystem` de Unity. Les curseurs de cet écran sont des données du jeu, pas un focus.

### 5. Liste des personnages : `fighter-roster.typeddata`

Une entrée par combattant : numéro, sélectionnable ou non, sprite du portrait. L'ordre du fichier est celui du jeu ; 11, 19 et 38 sont à la fin. Un déblocage futur s'ajoutera dans un filtre au-dessus de cette liste, sans changer l'écran.

### 6. Configuration, résultat et session

Contrat commun, fixé par le coordinateur le 2026-12-23. **E écrit ces types**, F et C les utilisent. Espace de noms `DbzLegendsGame.Battle.Contracts` :

```csharp
public enum BattleController { Player1, Player2, Ai }
public enum BattleDifficulty { Normal, Super, Potara }
public enum BattleSide { Team1, Team2 }
public sealed record BattleTeam(BattleController Controller, IReadOnlyList<int> Fighters);
public sealed record BattleConfiguration(BattleTeam Team1, BattleTeam Team2, int Arena, BattleDifficulty Difficulty);
public sealed record BattleResult(BattleSide Winner, BattleConfiguration Configuration);
```

- La création passe par une méthode qui contrôle les valeurs. L'égalité compare le contenu des équipes.
- Le mode n'est pas un champ : il se déduit des deux contrôleurs. Deux sources ne peuvent donc pas se contredire.
- `GameSession` est une seule classe (`DbzLegendsGame.Battle`). E l'écrit avec la configuration et le dernier résultat ; F y ajoute les passages entre les mondes.

`GameSession` vit autant que le jeu, comme la *Game Instance* d'Unreal :

| Membre | Appelé par | Effet |
|---|---|---|
| `Configuration` | E, C | configuration en cours, ou celle par défaut |
| `StartBattle(configuration)` | choix des équipes | retient la configuration, demande le monde de l'arène |
| `EndBattle(result)` | E, après le dernier K.-O. | retient le résultat, demande le monde de résultat |
| `Rematch()` | résultat, pause de E | relance la même configuration |
| `ReturnToFighterSelect()` | résultat, pause de E | demande `VsSelect.world` |
| `ReturnToModeSelect()` | résultat | demande `ModeSelect.world` |

La session garde aussi le dernier mode et les six places. Elle n'est pas enregistrée sur le disque. Un appel répété pendant un changement de monde est ignoré.

Le hasard entre par un `System.Random` donné à la création, pour des tests reproductibles.

### 7. Mondes

| Monde | Contenu | Écran ouvert au démarrage |
|---|---|---|
| `MainMenu.world` | existant | titre |
| `VsSelect.world` | caméra, musique du menu | `vs_team_select` |
| `ModeSelect.world` | caméra, musique du menu | retour du menu de mode, ligne VSバトル |
| `BattleResult.world` | caméra, piste 5 | `battle_result` |

L'aller se fait dans `MainMenu.world`, donc sans coupure de la musique. Les deux mondes de retour ne servent qu'après un combat. Chacun ouvre son écran par sa cinématique de démarrage, comme `MainMenu.world`.

Le nom du monde de combat d'une arène est donné par une seule fonction de la DLL. Il s'écrit avec le séparateur du catalogue du moteur (`Arenas\arena-1.world`) : avec « / », le monde n'est pas trouvé.

### 8. Durées

| Animation | Images du jeu | Secondes |
|---|---|---|
| Entrée et retour du choix du mode | 32 | 0,535 |
| Lignes qui rétrécissent, panneaux qui grandissent | 10 | 0,167 |
| Plaques | 16 | 0,267 |
| Portraits | 12 | 0,201 |
| 設定終了 | 4 | 0,067 |
| バトルスタート | 22 | 0,368 |
| Boules : attente, réunion, attente, agrandissement | 1, 30, 3, puis 92 | 2,106 en tout |
| Départ entier | 148 | 2,474 |

Les fondus sont continus, comme l'éclair du menu de mode. Le choix de la case active change aussitôt, sans fondu. Aucune attente ne vient du chargement de la console.

Les boules réutilisent les images et la table des sinus du menu de mode. Leur trajet est celui de `FUN_8002cc04` (`VsDepartureMotion`). La musique s'éteint pendant l'agrandissement.

### 9. Lecture des fichiers

- `VsSelectConstants` lit les tables et les positions de `SELECT.EXE`, avec le même contrôle d'instruction que `ModeSelectConstants`. Fichier à part, pour éviter les conflits.
- `VSEXT.B` a la même forme que les fichiers d'arène. Son lecteur va dans `PsxFormats` et reprend `StgTxLoader` et `SpriteGroupPart`, déjà présents.
- La piste 5 est le fichier de `data/tracks/` qui finit par `(3).wav`. La recherche de la musique du menu est généralisée.
- Rien de `data/` ni du projet généré n'entre dans git.

### 10. Texte des suites

Les trois choix du résultat sont du texte, avec la police par défaut de l'interface du moteur : E n'a pas encore choisi de police. Aucune image du jeu ne les contient. L'écran garde le fond et les mots du jeu.

## Risks / Trade-offs

- **[`add-ui-screen-class` tarde]** → règles, données, images, configuration et session avancent sans lui. Seuls les écrans attendent.
- **[Un service ne survit pas au changement de monde]** → tâche 3.4 passée en ⚠️, et le manque « session de jeu » devient bloquant. Pas de variable statique pour le cacher.
- **[Deux joueurs avec une seule manette]** → le menu marche avec le clavier ; en combat, le clavier peut agir pour les deux joueurs. Signalé à `add-battle-flight`.
- **[Conflits dans `Program.cs` et `ProjectWriter.cs`]** → tout le code nouveau va dans des fichiers neufs ; ces deux fichiers reçoivent quelques lignes.
