# Design

## Context

Voir `proposal.md` pour le but. Le vol existe déjà sans affichage : `FighterFlight` reçoit des ordres et une situation, et rend un déplacement. L'IA suit le même modèle. Elle ne connaît ni entité, ni sprite, ni manette.

## Goals / Non-Goals

**Goals:**

- Une IA qu'on comprend en lisant ses règles, et qu'on règle en changeant des données.
- Les mêmes fréquences de choix que le jeu dans les situations typiques.
- Le début du travail sans attendre les autres parties.

**Non-Goals:**

- Rejouer la même suite de tirages que la console.
- Simuler des boutons : l'IA donne des intentions, pas des appuis.
- Un éditeur d'IA.

## Tables

Toutes les tables ont six variantes, de 0 à 5. Chances en %, seuils de ki en centaines, durées en pas dans `VS.EXE` et en secondes dans les données.

| Table | Rôle | Contenu |
|---|---|---|
| 0x80080204 | Défense | délai avant d'esquiver, chance d'esquiver, chance de contrer |
| 0x8008021C | Repos | délai de réaction |
| 0x80080234 | Aura | quatre paires « seuil de ki, chance de couper » : touché, en attaque, en mouvement, au repos |
| 0x8008024C | Proche (< 48) | seuil de ki bas, recul, aura au recul, garde, délai avant une ruée, chances des ruées 0x25, 0x23, 0x24, puis choix : 0x28, 0x26, 0x27, coup, tir, avancer, reculer ; durée de charge du tir, durée minimale d'un déplacement |
| 0x80080264 | Moyenne (< 96) | seuil, recul, aura, garde, puis choix : 0x28, 0x26, 0x27, tir, avancer, reculer ; les deux durées |
| 0x8008027C | Lointaine (< 512) | seuil, charger, puis choix : tir, avancer, reculer ; les deux durées ; ki et chance pour l'aura |
| 0x80080294 | Très lointaine | comme la lointaine |
| 0x800802AC | Continuer | chance selon la longueur de l'enchaînement, de 1 à 9 |
| 0x800802C4 | Suite | six lignes, une par attaque précédente ; colonnes 0x28, 0x26, 0x27, 0x25, 0x23, le reste pour 0x24 |

Le reste d'un choix, quand la somme est sous 100, veut dire « ne rien faire » : le délai de réaction repart.

Le profil d'alerte (0x80080A38) a la même forme. Il réduit les délais, esquive toujours, garde à 80 % et continue toujours ses enchaînements.

## Decisions

### 1. Une machine à états, avec des règles de choix en fonctions pures

`FighterAi` utilise `FiniteStateMachine<T>` du moteur, comme `FighterFlight`. Ses états :

| État | L'IA y décide |
|---|---|
| Repos | quoi faire, après le délai de réaction |
| Déplacement | de continuer ou de changer, après la durée minimale |
| Garde | de la quitter, après 0,5 s |
| Recul pour charger, Charge | d'attendre 1,0 s, puis la réserve pleine |
| Attaque | de relâcher un tir, d'enchaîner, de poursuivre |
| Touché | d'esquiver |

Les choix eux-mêmes sont des fonctions sans état : profil, situation et tirage en entrée, intention en sortie. Les tests statistiques les appellent directement.

- Écarté : l'arbre de comportement du moteur, inutilisable (voir `proposal.md`). En écrire un dans la DLL contournerait le moteur.
- Écarté : traduire `SelectAiFighterCommand` avec ses drapeaux et ses compteurs. C'est le fonctionnement de la console.

Règle moderne : une IA de combat est une machine à états alimentée par des données, comme avec un `StateTree` d'Unreal.

### 2. Les profils sont des données typées

Trois schémas dans `BattleData` : `dbz-legends.fighter-ai-profiles`, `dbz-legends.fighter-ai-variants` et `dbz-legends.fighter-ai-settings`.

- **Profils** : 114 entrées « difficulté, personnage », avec un numéro de variante par table.
- **Variantes** : les neuf tables et le profil d'alerte, avec des champs nommés.
- **Réglages** : distances 48, 96 et 512, écart de hauteur 25, ki minimal d'esquive 2000, fréquence de réflexion, mémoire, alerte et bonus par difficulté.

Garder les variantes à part, au lieu de les recopier dans 114 profils, permet de régler un caractère à un seul endroit.

Règle moderne : l'équilibrage se fait dans des fichiers de données, comme des `ScriptableObject` ou des `DataTable`.

### 3. Les profils sont rangés par 38

Entrée = difficulté × 38 + personnage − 1. Le jeu calcule difficulté × 37 + personnage − 1 (0x80059504), donc décale les profils en Super et en Potara.

La comparaison des profils d'une difficulté à l'autre désigne 38 : 8 identiques sur 37 vers Super et 8 vers Potara, contre 0 avec 37. L'écart moyen entre profils est aussi deux fois plus petit.

- Écarté : garder le décalage. Un personnage prendrait le caractère de son voisin, sans raison visible.
- Pour l'essai : la valeur est une seule constante du convertisseur. Revenir à 37 ne demande qu'une nouvelle conversion.

Règle moderne : on garde l'intention des auteurs du jeu, pas une erreur d'indice.

### 4. L'IA réfléchit toutes les 0,05 seconde

Le jeu tire à chaque pas pendant un déplacement. La part des tirs et des coups dépend donc de cette fréquence. Elle devient `DecisionIntervalSeconds`, 0,05 s, comptée sur le temps écoulé.

Les délais de réaction et les durées minimales sont des minuteries en secondes, sans rapport avec cet intervalle.

Au repos, si rien ne se passe pendant 2,0 s, l'IA décide de nouveau. Le jeu a la même sécurité, en 40 pas.

Une avance choisie au contact n'est pas dans ce cas. Dans le jeu, le combattant entre dans l'état 2, son script constate dans le même pas que le but est atteint et remet l'état 0. L'entrée dans l'état 2 a relancé les compteurs : le choix suivant vient après le délai de réaction. L'IA fait de même quand le combat accepte l'avance (`CanGoForward`) et que l'état ne change pas. La règle de vol n'est pas touchée : rester sur place quand le but est atteint est juste.

- Écarté : décider à chaque image. L'IA serait plus agressive à 144 images par seconde.

Règle moderne : c'est l'intervalle d'un service de Behavior Tree dans Unreal.

### 5. Le délai avant de poursuivre est tiré une fois

Quand une projection ou une ruée a touché, le jeu tire à chaque pas, avec une chance qui monte de 1 % par pas. Cela donne un délai de 0,56 s en moyenne (calcul sur 100 000 tirages). L'IA tire ce délai une seule fois : `0,45 s × √(−2 ln u)`, avec `u` entre 0 et 1. La moyenne et la forme sont les mêmes, sans dépendre d'un pas.

En alerte, le délai est court et fixe : 0,2 s après une projection, 0,8 s après une ruée.

Règle moderne : un délai aléatoire se tire au départ de la minuterie.

### 6. Toutes les IA suivent les mêmes règles

Dans le jeu, le contre (0x8004E758) et la suite d'une poursuite (0x8004B9CC) interrogent la manette pour tout combattant actif, même dirigé par l'IA. Son historique est vide : l'adversaire principal ne contre donc jamais. Ses coéquipiers, eux, le peuvent.

Ici, « dirigé par un joueur » et « combattant actif » sont deux informations séparées. L'IA répond toujours pour les combattants qu'elle dirige.

Conséquence : l'adversaire actif est un peu plus fort que dans le jeu. À juger à l'essai.

Règle moderne : un contrôleur, joueur ou IA, répond pour son personnage, comme un `PlayerController` et un `AIController`.

### 7. La mémoire appartient à l'IA

Chaque IA garde les huit dernières actions de sa cible et les huit dernières façons dont elle a été touchée. Trois répétitions mènent à l'alerte :

- touchée par un projectile, 6 fois sur 8 ;
- coups de la cible, 5 fois sur 8 ;
- projections de la cible, 5 fois sur 8.

Les déplacements de la cible ne comptent pas comme des actions. La mémoire concernée est effacée quand l'IA passe en alerte ; sinon, elle tire de nouveau à la prochaine occasion. Pour les projections, le jeu efface la mauvaise mémoire ; ce n'est pas repris.

Face à des projections répétées, la chance de passer en alerte remplace aussi celle d'esquiver, comme dans le jeu (0x80025D1C).

Une IA oublie sa cible quand elle en change. Les combattants du jeu, eux, gardent l'historique de tous.

En Super et en Potara, et toujours en alerte, l'IA ne contre pas un attaquant dont le ki est presque nul (moins de 16 sur 16000), comme dans le jeu.

Le bonus contre les attaques répétées vise tout combattant dirigé par un joueur. Le jeu le réserve au combattant actif de l'équipe A, donc au joueur 1, et le donne aussi en démonstration.

Le compte à rebours de l'alerte s'arrête pendant que l'IA est touchée ou charge, comme dans le jeu.

Règle moderne : une IA a sa propre perception ; elle ne lit pas les compteurs d'un autre.

### 8. L'esquive part vers le haut, la gauche ou la droite

Le jeu prévoit une esquive vers le bas pour un combattant haut placé. Mais il compare une hauteur, négative vers le haut, à +128 : le test ne réussit jamais (0x80025DF8). Le comportement joué est donc trois directions à chances égales. Il est gardé.

Ajouter la quatrième direction inventerait un équilibre que personne n'a vu.

Règle moderne : la direction est un choix de l'IA, exécuté par l'esquive normale du combattant.

### 9. La difficulté arrive par la configuration du combat

`FighterAi` reçoit la difficulté à sa création. L'écran de sélection la prend dans le réglage `game.difficulty` (`normal`, `super`, `potara`) et la place dans la configuration du combat. L'IA ne lit aucun réglage elle-même.

Règle moderne : les dépendances sont données, pas cherchées ; un essai peut ainsi choisir sa difficulté.

### 10. Contrats avec les autres parties

`FighterAi.Update(in FighterAiSituation situation, float seconds)` rend un `FighterIntent` : une action, si elle vient d'être choisie, l'aura voulue, et la direction d'une esquive. Actions : attendre, avancer, reculer, garder, charger, esquiver, frapper, tirer (tenir ou relâcher), trois projections, trois ruées, poursuivre. Les attaques portent le nom de la commande du joueur : `LaunchUp` (0x26), `LaunchDown` (0x27), `LaunchForward` (0x28), `RushForward` (0x25), `RushClockwise` (0x23), `RushCounterclockwise` (0x24).

`FighterAiOrders` implémente `IFighterOrderSource`, de A. Il traduit `FighterView` en situation et l'intention en `FighterOrders`. Il interroge l'IA à deux moments précis : `WantsToCounter`, une fois par projection de l'adversaire visé, dès que le contre est possible ; `AttackAfterChase`, une fois, quand une attaque peut suivre la poursuite. Le bonus de contre contre un joueur est déjà dans cette réponse : les règles de A ne l'ajoutent pas une seconde fois.

| Partie | L'IA lit | L'IA fournit |
|---|---|---|
| Vol | distance, écart de hauteur, ki, épuisement, esquive en cours | avancer, reculer, charger, esquiver, aura |
| A | attaque en cours, attaque réussie et fenêtre de suite, longueur de l'enchaînement, réaction subie et son auteur, action de la cible | attaques, garde, contre et attaque après une poursuite |
| B | tir en charge et son temps | tir tenu ou relâché |
| E | équipes, rang, combattant actif, KO, combat suspendu, qui est dirigé par un joueur | cible voulue, par `FighterAiTargeting` |
| F | mode, personnages, difficulté | rien |

- **Types communs** (coordinateur, 2026-12-23) : `FighterAction` et `FighterCondition` passent dans `Battle/Contracts`, écrits par A. `FighterOrders`, de A, est le seul type d'ordre : `FighterAiOrders` y convertit `FighterIntent`. `BattleDifficulty` et `BattleController` viennent de E ; en attendant, la difficulté est un nombre de 0 à 2.
- **Refus** : A valide chaque ordre, comme pour un joueur. L'IA suppose qu'il peut être refusé.
- **Cible** : l'IA propose, E applique. E garde les cibles et le combattant actif.
- **Combat suspendu** (scène, début, fin) : E n'appelle plus l'IA.

Règle moderne : le combattant reçoit des ordres sans savoir qui les donne.

### 11. Le hasard est fourni à l'IA

`FighterAi` reçoit un `System.Random`. Le combat en crée un par combattant, à partir d'une graine unique. Une chance de p % devient p % exactement ; le jeu calcule `rand() % 101 < p`, soit au plus un point d'écart.

Règle moderne : un hasard à graine rend un combat rejouable et un défaut reproductible.

### 12. Comment on prouve la fidélité

Trois niveaux :

1. **Choix isolés** : 100 000 tirages à graine fixe par variante et par situation, comparés aux tables. Tolérance : quatre écarts types, plus un point pour l'écart de la décision 11.
2. **Comportement dans le temps** : délai moyen et part des actions sur dix minutes de jeu, à 30, 60 et 144 images par seconde.
3. **Relevé dans l'émulateur** : en démonstration, on note à chaque décision la situation et l'ordre choisi. On compare ces parts à celles de l'IA, situation par situation (tâche 1.2). Le décalage par 37 est appliqué au relevé, pour comparer le même profil.

Règle moderne : un système aléatoire se teste par ses répartitions, avec une graine fixe.

### 13. Le combat sans affichage

Il vit dans les tests, pas dans la DLL : ceux du convertisseur, qui lisent les 114 profils dans `VS.EXE`. Il avance en deux temps :

- **Banc simple**, tout de suite : le vrai vol, et un combat minimal écrit pour le test (touché à portée, dégâts fixes, réactions de durée fixe). Il vérifie l'IA, pas l'équilibre.
- **Combat réel**, quand A, B et E sont là : les vraies règles remplacent le banc simple, qui est supprimé.

Une série couvre chaque personnage dans chaque difficulté, avec une limite de temps par combat. Un échec affiche la graine et les équipes, pour le rejouer.

Règle moderne : c'est un test de simulation sans affichage, comme un `Gauntlet` d'Unreal.

## Risks / Trade-offs

- **[Le rangement par 38 change la difficulté ressentie en Super et en Potara]** → Une constante à changer ; essai de l'auteur prévu (tâche 5.3).
- **[L'adversaire actif contre, ce qu'il ne fait pas dans le jeu]** → Une règle isolée ; même essai.
- **[Les parties A et E choisissent d'autres types]** → Toute la correspondance tient dans une fonction.
- **[Un test statistique échoue par malchance]** → Graine fixe : le résultat est toujours le même.
- **[Le banc simple cache un défaut du vrai combat]** → Il est supprimé dès que le vrai combat est branché.
