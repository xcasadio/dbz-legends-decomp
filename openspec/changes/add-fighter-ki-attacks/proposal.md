# Proposal

**Statut : plan écrit le 2026-12-23, à relire par le coordinateur. Aucun code n'est écrit avant son accord.**

## Règle moteur moderne

Toute décision suit cette règle : le jeu et les features s'implémentent comme dans un moteur de jeu moderne (Unity, Unreal, Godot). On ne recrée pas le fonctionnement de la PSX ; on n'ajoute au moteur aucune exception de feature qui ne soit pas « moderne » ; on ne contourne pas les features du moteur dans la DLL gameplay (décision de l'auteur du 2026-12-22).

Les mots de l'auteur : « il faut implémenter le jeu et les features comme si on le faisait dans un moteur de jeu moderne (Unity, Unreal, Godot). On ne recrée pas le fonctionnement de la PSX, on ne rajoute pas au moteur d'exception de feature qui ne soit pas "moderne", et on ne contourne pas les features du moteur dans la DLL gameplay. »

Les durées sont en secondes. Aucun délai ne vient seulement de l'ordre d'exécution ou de la cadence de la console. Le résultat est le même à 30, 60 et 144 images par seconde.

Mandat de l'auteur du 2026-12-23 : « continue de maniere autonome pour faire completement le mode VS. C'est a dire le combat complet avec tous les personnages, les combinaison et les attaque lorsque la jauge est pleine et l'ia. Il faudra aussi le menu de selection des personnages ».

## Why

C'est la partie B du mode VS. Un combattant sait voler, mais il ne tire pas, son aura ne se voit pas, et aucun coup ne fait d'étincelle. Ce changement ajoute le tir de ki et les effets visuels du combat, pour les 38 numéros de personnage.

### Faits prouvés

Lus dans `VS.EXE`, dans les 36 archives de personnages et dans `EFF_AUTO.B`. Un pas du jeu dure 0,0501 s.

- **Un seul ordre tire des projectiles : Carré (0x21).** Les 46 premiers flux d'animation sont les mêmes dans les 36 archives. Les flux propres à un personnage n'ajoutent aucun projectile.
- **Tous les personnages tirent la même boule**, à la même vitesse. Seuls changent le nombre de tirs, le coût en ki, la puissance et la position de la main.
- **Les attaques 0x23 à 0x28 sont des attaques au corps à corps.** Elles n'ont pas de projectile. Leurs coups appartiennent à la partie A ; leurs effets sont ici.
- **Il n'y a pas de duel de projectiles.** Une boule n'entre jamais dans les listes de collision, donc deux boules se traversent.
- **Une boule est déviée** au hasard par une cible qui a son aura ou qui donne un coup simple.
- **Le second projectile** (flux 16) n'est créé que par les scènes. Il appartient à la partie D.
- **Les images** des effets sont dans `EFF_AUTO.B`. Celle de l'aura et ses 10 palettes sont dans `VS.EXE`.
- **La rémanence** existe seulement dans la variante de contre des attaques 0x26 à 0x28 et dans l'état 0x2A.

### Points probables ou inconnus

- **PROBABLE : un coup normal ne baisse pas la santé.** Il pousse la jauge POWER BALANCE (0x8004E108). Aucune autre écriture de la santé n'a été trouvée dans la transcription. À confirmer avec les parties A et D.
- **PROBABLE : l'effet 14 est la poussière du sol.** Son image le montre ; ses conditions exactes dans les états de déplacement ne sont pas toutes lues.
- **INCONNU** : l'usage des effets 1 et 13, et le rôle du petit modèle d'aura à 8 faces.
- **INCONNU** : ce que devient une salve quand le ki manque avant la fin.

## Décisions prises sous le mandat

Chaque choix est expliqué dans le design, au numéro indiqué.

1. **Un seul tir de ki, réglé par des données** (1). C'est ce que fait le jeu.
2. **La déviation au hasard est gardée** (3). C'est une règle du jeu, avec une graine pour les tests.
3. **Pas de duel de projectiles** (3). Le jeu n'en a pas.
4. **La cadence de tir est gardée : 19,94 boules par seconde** (2). Elle fixe la durée et la force d'une salve. Le code la compte en temps.
5. **Le ki est payé par boule** (2). Le jeu paie un pas de plus à la fin, quand rien ne part. Ce pas n'est pas repris.
6. **Une salve commencée va au bout**, et le ki s'arrête à zéro (2). L'épuisement de `add-battle-flight` suit.
7. **La boule choisit son image selon l'angle de vue horizontal** (4). Un tir très incliné garde l'image horizontale.
8. **La fumée, les étincelles et les éclairs sont des `.vfx`. La flamme de charge, la lueur et la rémanence sont des sprites animés. L'aura est un modèle** (5 à 7).
9. **L'aura grandit et tourne en continu** (6). Ses impulsions au hasard sont gardées, calculées en temps.
10. **La rémanence naît tous les 0,05 s et s'efface en 0,25 s** (7). La couleur baisse de façon continue, pas par paliers.
11. **Les effets 1, 13 et 16 ne sont pas convertis ici** (8). Les deux premiers n'ont pas d'usage trouvé ; le dernier appartient à la partie D.

Aucune question ne reste pour l'auteur.

## What Changes

- **Conversion** des réglages du tir, par personnage et communs, en `.typeddata`.
- **Conversion** des images des effets, avec leurs `.particle` et leurs `.vfx`.
- **Conversion** de l'aura : modèles, texture, 10 couleurs, tailles par personnage.
- **Tir de ki** : charge, salve, visée, vol, collision, déviation, impact.
- **Affichage** de l'aura, de la flamme et des éclairs de charge, de la lueur de la main, des étincelles, de la poussière et de la rémanence.
- **Signaux** de touche et de charge pour les parties A, C, D et E.

### Dépendances dans ce dépôt

| Changement | Ce que B en attend |
|---|---|
| `add-battle-flight` | Position, ki, aura allumée, charge, limites de l'arène |
| `add-fighter-sprite-conversion` | Planches, échelle, vues par direction |
| `add-fighter-melee-combat` (A) | États, ordres, volumes de corps, événements des coups et des animations, réaction et garde |
| `add-battle-teams-and-hud` (E) | Camp de chaque combattant, cible, jauge POWER BALANCE |

Les contrats sont dans le design (décision 9). Une tâche qui en dépend reste ⚠️ jusque-là.

### Dépendances dans CasaEngineMonogame

Manques lus dans `D:/development/repo/ce-union` (`b0c683740`). Aucun changement n'est encore écrit pour eux.

| Changement proposé | Manque | Autres moteurs | Bloque |
|---|---|---|---|
| `add-animated-sprite-blending` | `AnimatedSpriteComponent` ne sait pas se mélanger, ni en alpha ni en additif. `StaticSpriteComponent` a déjà `BlendMode` et `Translucent`. | Unity : matériau du `SpriteRenderer`. Unreal : matériau translucide ou additif d'un flipbook Paper2D. Godot : `modulate` et mode de mélange du matériau d'`AnimatedSprite3D`. | Flamme, lueur, rémanence |
| `add-particle-texture-filter` | Les particules sont toujours lissées (`SamplerState.LinearClamp`). | Unity : mode de filtrage de la texture. Unreal : réglage de la texture. Godot : `texture_filter` du matériau. | Rien : les pixels sont seulement plus flous |

### Hors périmètre

- Les coups, la garde, les réactions, les dégâts et les sons d'animation (A).
- Le choix du moment du tir par l'IA (C).
- Les scènes de jauge pleine, leurs projectiles et leurs dégâts (D).
- La jauge POWER BALANCE et l'affichage à l'écran (E).

## Capabilities

### New Capabilities

- `fighter-ki-attacks` : charge, salve, visée, vol, collision et déviation du tir de ki.
- `battle-effects-conversion` : réglages, images et modèles des effets, lus dans les fichiers du jeu.
- `battle-effects-display` : aura, charge, étincelles, poussière et rémanence pendant le combat.

### Modified Capabilities

Aucune.

## Impact

- **Convertisseur** : nouveaux fichiers à côté de `BattleFlightConstants.cs` ; `ConverterInputs` lit déjà `EFF_AUTO.B`.
- **Lecteur de formats** : `PsxFormats/EffectPictureLoader.cs` lira aussi la seconde image.
- **DLL du jeu** : `DbzLegendsGame/Battle/`, plus deux schémas dans `BattleData`.
- **Tests** : `DbzLegendsConverter.Tests`, `PsxFormats.Tests`, `DbzLegendsGame.Tests`.
- Aucune nouvelle dépendance. Rien de `data/` n'est commité.
