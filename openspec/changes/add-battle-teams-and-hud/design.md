# Design

## Context

Les motifs, les preuves et les choix M1 à M12 sont dans `proposal.md`. Les comportements attendus sont dans les specs.

État du dépôt au commit `d845392` :

- `DbzLegendsGame` contient `FighterFlight`, `FighterEnergy` et `FlightOrders`. Ces classes n'ont pas d'affichage et se testent sans monde.
- Le combattant posé dans un monde n'existe pas encore : il attend le moteur (`add-battle-flight`, tâche 5.1).
- `PsxFormats` a `LzssDecompressor` et `PsxImageDecoder`. Le découpage de `FACE.B` et d'`OV_CHR_A.B` est seulement dans l'analyseur (`FACE_B_View.cs`, `OV_CHR_A_View.cs`).
- Le sous-module du moteur n'a pas encore les changements nécessaires au combat.

## Goals / Non-Goals

**Goals**

- Tester toutes les règles d'un combat sans monde, sans manette et sans les parties A, C, D et F.
- Un seul endroit décide du déroulement : le `GameplayMode`.
- Un affichage qui lit l'état du combat et ne décide de rien.

**Non-Goals**

- Un moteur de règles général pour d'autres jeux.
- Une copie des tampons et des compteurs de la console.

## Decisions

### 1. Des règles pures, pilotées par un `GameplayMode`

| Classe (`DbzLegendsGame.Battle`) | Rôle |
|---|---|
| `BattleRoster` | équipes, places, combattant actif, cibles, vaincus |
| `PowerBalance` | valeur, multiplicateurs, gel, jauge pleine |
| `BattleFlow` | phases et leurs durées, K.-O., victoire, départage |
| `BattleGameplayMode : GameplayMode` | relie les trois au monde, aux manettes, à la caméra et au son |

`BattleFlow` utilise `FiniteStateMachine` du moteur, comme `FighterFlight`. Ses phases sont `Opening`, `Entering`, `Fighting`, `KnockOut`, `SuperAttack` et `Finished`. La pause n'est pas une phase : `BattlePause` arrête le temps, et le mode ne fait plus rien.

`EvaluateResult()` reste à `Running` jusqu'à la fin, puis rend `Success`. Le gagnant est dans `BattleResult`, car `GameplayResult` ne connaît que réussite ou échec.

*Écarté* : les règles dans un script posé sur une entité. Le moteur a un type prévu pour les règles d'un monde.

Règle moderne : équivalent du `GameMode` d'Unreal.

### 2. Le temps dans une mise à jour

Une mise à jour peut contenir plusieurs instants utiles. Chaque événement porte donc son instant, et `BattleFlow` traite les événements dans l'ordre du temps. Les fins de phase sont calculées à leur instant exact, comme la fin du ki dans `FighterEnergy`. Le temps restant passe à la phase suivante.

**K.-O. simultanés.** Le premier K.-O. ouvre une fenêtre de 0,05 s, pendant laquelle les combattants agissent encore. La suspension commence à la fin de cette fenêtre. Les 3,21 s comptent depuis le premier K.-O.

*Écarté* : comparer les K.-O. d'une même mise à jour. À 30 images par seconde, deux coups à 20 ms d'écart seraient simultanés ; à 144, non.

### 3. Équipes et joueurs

- `BattleConfiguration` contient deux `BattleTeam` (un à trois numéros de personnage, et `Player1`, `Player2` ou `Ai`), l'arène et la difficulté. Les trois sortes de combat en découlent. Il n'y a pas de numéro de mode. Contrat commun avec C et F, fixé par le coordinateur le 2026-12-23.
- `BattleConfiguration.Create` contrôle les valeurs : pas d'équipe vide, pas de personnage en double, arène existante.
- Un combattant est désigné par sa place, de 0 à 5 : 0 à 2 pour l'équipe 1, 3 à 5 pour l'équipe 2.
- Un `PlayerController` par joueur humain possède le combattant actif. Un changement appelle `Possess` sur le nouveau combattant, puis donne l'ancien à un `AIController`.
- `World.CreateLocalPlayerController` ne crée des manettes que pour un pion par défaut. `BattleGameplayMode` crée donc les siennes, avec `new PlayerInput(controller, inputComponent)` : c'est l'usage décrit par la documentation du moteur.

**Touches.** Quatre actions s'ajoutent au `.buttonsMapping` du combat, avec une touche de clavier chacune :

| Action | Bouton | Effet |
|---|---|---|
| `LeftTeamNext` | L1 | suivant dans l'équipe de gauche |
| `LeftTeamPrevious` | L2 | précédent dans l'équipe de gauche |
| `RightTeamNext` | R1 | suivant dans l'équipe de droite |
| `RightTeamPrevious` | R2 | précédent dans l'équipe de droite |

« Suivant » veut dire combattant actif dans sa propre équipe, et cible dans l'autre. Le même fichier sert aux deux joueurs, et chacun pourra changer ses boutons.

*Écarté* : des actions `NextFighter` et `NextTarget` avec deux jeux de touches. `PlayerInputMapping` donne une copie du même fichier à chaque joueur.

### 4. POWER BALANCE

`Add(team, amount)` compte les combattants non vaincus des deux équipes, multiplie, ajoute et limite. Le calcul est en `float`. Le jeu tronque à l'entier à chaque pas ; cette perte n'est pas reprise.

Le montant vient de A, qui lit la table 0x800835E4. E ne multiplie que selon le nombre de combattants.

Quand la jauge est pleine, `PowerBalance` garde l'équipe gagnante. `BattleFlow` lance la super attaque dès que la phase est `Fighting`, donc après un K.-O. en cours.

### 5. Contrats avec les autres parties

Contrat commun du coordinateur, 2026-12-23. A écrit les événements du combat, dans `DbzLegendsGame/Battle/Contracts/`. E écrit la configuration, le résultat, `GameSession` et les deux événements de la super attaque. Chaque type existe une seule fois.

| Avec | Vers E | Depuis E |
|---|---|---|
| A | `FighterKnockedOut`, `GaugeContributed`, `ComboChanged`, `AttackStarted` et `AttackEnded`, `ReactionStarted` et `ReactionEnded`, `AssistRequested`, santé et ki lisibles | appels à `SetSuspended` et `ResetCombos` ; cible de chaque combattant ; choix du coéquipier d'assistance |
| C | une source d'ordres par combattant ; la cible qu'elle souhaite | quels combattants diriger, leur cible. L'IA n'est pas appelée quand le combat est suspendu |
| D | `SuperAttackFinished(time)` ; dégâts déjà appliqués à la santé de A | `SuperAttackRequested(time, attacker, target)`, une fois, combattants suspendus |
| F | `BattleConfiguration` avant le chargement du monde | `BattleResult(winner, configuration)` à la fin |

- Les événements passent par `World.GameplayEvents`, le bus du moteur.
- `FighterOrders`, écrit par A, est le seul type d'ordre. E choisit seulement quelle source est branchée.
- E déduit le visage des débuts et fins d'attaque et de réaction.
- D applique une seule fois les dégâts, le ki et les places de fin avant `SuperAttackFinished`. Le K.-O. qui peut suivre est à E. D lit START pendant sa scène.
- `FighterKnockedOut` part quand la santé arrive à 0. A joue la chute. E gère la suspension, la disparition et le remplacement.
- Sans D, `BattleGameplayMode` envoie lui-même `SuperAttackFinished` après une seconde. La tâche 5.1 de D retire ce remplaçant.

**Passage entre deux mondes.** `GameSession`, dans la DLL, garde la configuration et le dernier résultat. E écrit cette classe ; F y ajoute les passages entre les mondes. C'est l'équivalent d'un `GameInstance` d'Unreal ou d'un objet gardé entre deux scènes dans Unity. Si rien n'y est posé, le monde de combat lit `Battle/default-battle.typeddata`. On peut donc l'ouvrir seul.

Le menu de pause appellera la revanche et les retours de `GameSession`. `GameplayModeRunner.Restart` ne remet pas les entités à leur place.

### 6. Pause

`BattlePause` met en pause en trois gestes, tous fournis par le moteur :

1. `GameManager.TimeScale = 0` ;
2. `AudioService.PauseAllExceptBus("Ui")` ;
3. l'action de cinématique `OpenScreen`, qui ouvre l'écran `BattlePause`. Le moteur n'a pas encore de méthode publique pour ouvrir un écran depuis un mode de jeu : manque signalé.

L'interface reçoit le temps réel : le menu reste utilisable. `TimeScale` revient à 1 à la reprise et à la sortie du monde. Un test le contrôle, car cette valeur est globale.

Le menu est un écran modal : le moteur bloque les ordres du combat. L'écran lit START (entrée `pause` de `ui-input`), Annuler et ses trois boutons. Au clavier, Entrée valide le choix et Échap reprend. L'appui qui ferme la pause ne compte pas pour le combat tant qu'il n'est pas relâché.

### 7. Affichage

**Écrans.** `battle-hud` et `battle-pause`, chacun avec son `.uiscreen` et son `.xaml`, écrits par le convertisseur. Leur classe dérive de `DataDrivenScreen` et est nommée par `screen_class_name` (ADR-0426 du moteur). `BattleHudScreen` lit le modèle de vue du mode de jeu courant, qui implémente `IBattleHudSource`. Le mode crée ce modèle avant d'ouvrir l'écran. L'écran du combat est non modal et ne prend pas le focus, pour laisser les commandes aux combattants. Les données placent les éléments au repos, donc l'aperçu de l'éditeur montre l'affichage.

**Modèles de vue.** `BattleHudViewModel` contient six `FighterPanelViewModel`, la jauge et le bandeau. Ils lisent l'état du combat et ne notifient que les valeurs qui changent. Le suivi de la santé, l'ordre des panneaux et la durée des visages y sont calculés, avec des tests sans fenêtre.

| Élément | Moyen du moteur |
|---|---|
| santé et ki | `Image` dont la largeur suit la valeur par `RenderTransform` ; ancrée au milieu du panneau, comme dans le jeu |
| portraits, lettres, chiffres | `Image` dont la classe change le nom de sprite |
| place, taille et retournement des panneaux | `RenderTransform` écrit par la classe : les durées partent de l'état présent, donc un changement en cours de route ne saute pas |
| jauge centrale | deux images dans deux cadres qui coupent ce qui dépasse ; le cadre de l'équipe 1 glisse avec la valeur |
| jauge pleine | une copie plus claire du cadre, visible un pas sur deux |
| éclair blanc du K.-O. | `ScreenEffectService.StartFade` |

**Taille.** L'écran est écrit en pixels de 320×240 et prend toute la vue (`fill_view`), avec un facteur entier. Panneaux ancrés à gauche et à droite, jauge ancrée en bas au centre. Les écrans pilotés par les données le font déjà : `add-bound-screen-design-scale` n'est plus nécessaire.

*Écarté* : dériver de `XamlUIScreenBase` avec des liaisons. Il faudrait une échelle de conception qu'il n'a pas, et les mouvements resteraient à écrire en code.
*Écarté* : calculer l'échelle dans la DLL. Ce serait contourner le moteur.

**Valeurs de l'affichage**, à 19,942 pas par seconde :

| Valeur | Jeu | Projet |
|---|---|---|
| Place des panneaux, équipe 1 | (10, 50), (10, 90), (10, 130) ; cachés à x = −140 | identique |
| Place des panneaux, équipe 2 | (310, 50), (310, 90), (310, 130) ; cachés à x = 460 | distance au bord droit identique |
| Changement de place | 8 pas | 0,40 s |
| Taille du panneau actif | 98×24 au lieu de 64×18, en 4 pas | 0,20 s |
| Santé affichée | 20 par pas, puis 1 | 399 puis 20 par seconde |
| Visage | 8 pas | 0,40 s |
| Bandeau | 8, 64, puis 8 pas | 0,40 s, 3,21 s, 0,40 s |
| Défilement de la jauge | 1 à 8 pixels par pas | 20 à 160 pixels par seconde |
| Entrée et sortie de la jauge | 8 pixels par pas | 160 pixels par seconde |

### 8. Lecture et conversion

- `FaceLoader` et `BattleHudImageLoader` vont dans `PsxFormats`, sans dépendance à MonoGame (ADR-0001). Les deux vues de l'analyseur les utilisent, pour garder un seul découpage.
- `BattleRulesConstants` lit et contrôle les valeurs de `VS.EXE`, dans son propre fichier, comme `BattleFlightConstants`.
- `BattleHudWriter` écrit deux planches et leurs sprites. Chaque image est écrite une fois par palette utilisée : le panneau en bleu et en rouge, par exemple.
- Trois documents `.typeddata` : `battle-rules`, `battle-hud-settings` et `default-battle`.

Le dessin de tête suit le numéro du personnage, de 1 à 38. Le convertisseur contrôle ce lien avec 0x8005CBE0.

### 9. Musique

`BattleMusic` tire une séquence de 8 à 15 et la joue avec `MusicPlayer`. Les fichiers ont déjà le volume du combat (82 sur 127). Les niveaux sont donc relatifs : 1 pendant le combat, (54 / 82)² = 0,43 pendant l'ouverture. Ils sont appliqués à la piste par `FadeVolume`. Le bus `Music` reste au joueur, pour ses réglages.

Au début d'une super attaque, la piste baisse, puis se met en pause. D joue la sienne. À `SuperAttackFinished`, la musique du combat reprend.

La source de hasard est donnée à la construction, pour des tests reproductibles.

## Risks / Trade-offs

- **[Les parties A, C, D et F s'écrivent en même temps]** → contrats petits, écrits ici ; une seule tâche de branchement par partie.
- **[Deux sessions modifient `BattleData.cs`, `Ids.cs`, `Program.cs` ou le mapping]** → ajouts dans de nouveaux fichiers, et une seule ligne dans les fichiers communs.
- **[`TimeScale` à 0 laisse passer une mise à jour de durée nulle]** → test : aucun ordre, aucun événement et aucune division par zéro pendant la pause.
- **[`PauseAllExceptBus` pourrait ne pas arrêter une musique en flux]** → test à la tâche 5.3 ; sinon, `MusicPlayer.Pause` sur la piste.
- **[L'attente de 0,05 s retarde la suspension]** → un coup de plus peut toucher après un K.-O. C'est voulu : ce sont les coups échangés.
- **[Une jauge qui aide l'équipe la moins nombreuse peut surprendre]** → c'est la règle du jeu, relue dans Ghidra ; elle reste réglable dans les données.
