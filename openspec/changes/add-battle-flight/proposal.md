# Proposal

**Statut : approuvé par l'auteur le 2026-12-23 (« OK vol, menu et sons »), avec l'option A pour les 7 questions.**

## Règle moteur moderne

Toute décision suit cette règle : le jeu et les features s'implémentent comme dans un moteur de jeu moderne (Unity, Unreal, Godot). On ne recrée pas le fonctionnement de la PSX ; on n'ajoute au moteur aucune exception de feature qui ne soit pas « moderne » ; on ne contourne pas les features du moteur dans la DLL gameplay (décision de l'auteur du 2026-12-22).

Les mots de l'auteur : « il faut implémenter le jeu et les features comme si on le faisait dans un moteur de jeu moderne (Unity, Unreal, Godot). On ne recrée pas le fonctionnement de la PSX, on ne rajoute pas au moteur d'exception de feature qui ne soit pas "moderne", et on ne contourne pas les features du moteur dans la DLL gameplay. »

Les durées sont en secondes, jamais en nombre d'images.

## Questions pour l'auteur

Réponse de l'auteur le 2026-12-23 : option A pour les 7 questions. Le plan est écrit avec ces options, sauf la question 6, remplacée par la question 11.

Le même jour, l'auteur a précisé les questions 2 et 3 dans les plans du moteur. Vol : l'esquive du moteur garde une direction fixe, et l'esquive de côté passe par l'intention de vol. Caméra : elle cadre par la taille à l'écran, pas avec la formule du jeu.

1. **Où vit le code du jeu ?** Le projet généré n'a pas encore de DLL de jeu, et le vol en demande une.
   - A (recommandée) : un projet C# dans ce dépôt, `custom-tools/DbzLegendsGame/`. Le convertisseur copie sa DLL dans le projet généré. Les menus restent sans code de jeu, comme décidé.
   - B : un autre emplacement ou un autre nom, à indiquer.
2. **D'accord pour un mode de vol dans CasaEngine, `add-character-flying-movement` ?** Le contrôleur de personnage ne sait accélérer et esquiver qu'à l'horizontale.
   - A (recommandée) : oui. C'est l'équivalent du mode « Flying » d'Unreal.
   - B : non. La DLL du jeu calcule la vitesse et appelle le déplacement du contrôleur. Ce serait contourner le moteur.
3. **D'accord pour une caméra de groupe dans CasaEngine, `add-target-group-camera` ?** Aucune caméra du moteur ne cadre deux cibles.
   - A (recommandée) : oui. C'est l'équivalent du « Target Group » de Cinemachine, dans Unity.
   - B : non. Un script du jeu pilote la caméra orbitale existante. Ça marche, mais chaque jeu devrait le réécrire.
4. **Quel décor lointain ?** En combat, la caméra recule jusqu'à 3840 unités et sort du cylindre de montagnes.
   - A (recommandée) : un panneau plat qui suit la caméra. L'horizon devient droit, aussi dans le plan d'ouverture : ton point reporté est réglé. Calcul : le pied des montagnes est à 3 lignes au plus de celui du jeu, sur 240.
   - B : un ciel panoramique. L'horizon est droit, mais les montagnes montent de 26 à 61 lignes dans les cadrages mesurés et ne changent jamais de taille.
5. **Que se passe-t-il au bord de l'arène ?** Le jeu refuse tout le pas : un recul rapide s'arrête à 435 au lieu de 480, et l'esquive basse reste figée en l'air.
   - A (recommandée) : le combattant va jusqu'au bord, et une esquive bloquée se termine tout de suite.
   - B : garder les arrêts du jeu.
6. **Quand voit-on les nuages ?** *(Remplacée par la question 11 : nuages toujours visibles.)* Le jeu les cache d'un coup quand les deux combattants sont hauts.
   - A (recommandée) : la même règle, avec un fondu de 0,25 s. Cette durée est mon choix, pas une valeur du jeu.
   - B : des nuages toujours visibles. Ils apparaîtraient aussi dans le plan d'ouverture, où le jeu n'en montre pas.
7. **Quel monde pour essayer le vol ?**
   - A (recommandée) : un monde « essai de vol », dans l'arène 4, avec `GKN` (Goku) contre `GHN` immobile. C'est le duel mesuré dans l'émulateur. On change de personnage en changeant une valeur dans l'éditeur.
   - B : un monde par personnage, soit 36.

### Questions ajoutées le 2026-12-23

L'auteur a refusé de reprendre les effets du calcul par pas de la console (« OK moderne »). Réponse de l'auteur le même jour (« OK relecture vol ») : option A pour les 7 questions ci-dessous. Le plan est écrit avec ces options.

8. **Durée d'accélération.** Le jeu monte par quarts en 4 pas. Les 0,23 s du premier plan ajoutent un demi-pas pour copier sa distance.
   - A (recommandée) : 0,20 s, soit les 4 pas écrits.
   - B : garder 0,23 s.
9. **Souplesse de la caméra de combat.** La cible rattrape la moitié de son retard en 0,05 s : c'est « la moitié à chaque pas ». L'idée est un choix, la durée vient du pas.
   - A (recommandée) : garder 0,05 s au départ, et régler à l'œil à la tâche 5.3.
   - B : fixer une autre durée maintenant.
10. **Tolérance de 0,25 s sur les doubles appuis.** Le jeu relit ses 5 derniers pas. Rien n'est encore codé.
    - A (recommandée) : ne pas la reprendre. Le double appui part dès qu'il est reconnu. Une courte tolérance sera ajoutée seulement si enchaîner après une esquive paraît dur à l'essai.
    - B : garder un double appui en mémoire 0,15 s, pour l'enchaîner après une esquive. C'est courant dans les jeux d'action.
11. **Visibilité des nuages.** Tu as choisi la règle du jeu avec un fondu (question 6). Mais elle teste la hauteur de la cible de l'ancienne caméra, qu'il faut recalculer avec une formule sans sens visible.
    - A (recommandée) : nuages toujours visibles, donc aussi pendant l'ouverture.
    - B : garder la règle recalculée.
12. **Passage après START.** Il reste en douceur. Mais le plan reprend les quatre vitesses du jeu, une par réglage de caméra.
    - A (recommandée) : un seul mouvement adouci de 4 s, du plan d'ouverture au cadrage de combat.
    - B : garder les quatre vitesses.
13. **Images perdues par le lecteur d'animation.** En vol à forte pente, le jeu saute la première image de la séquence 2. Le recul a deux rythmes, au sol et en l'air, parce qu'il garde celui de l'attente.
    - A (recommandée) : un seul rythme de recul, et la séquence 2 avec sa première image si elle est belle. À juger à l'œil.
    - B : garder ce que le jeu montre.
14. **Séquence 15.** Le vol ne la montre jamais. Elle est convertie, sans usage.
    - A (recommandée) : ne plus la convertir tant que son rôle est inconnu.
    - B : la garder.

## Why

C'est le troisième morceau du combat (`docs/CASAENGINE_BATTLE_STUDY.md`, §7). À la fin, l'auteur vole dans une arène face à un adversaire immobile, esquive et charge son ki, avec la caméra de combat du jeu.

Les coups, l'IA et les équipes s'appuient ensuite sur ces déplacements.

### Faits vérifiés

Lus dans `VS.EXE`, puis relevés pas par pas dans PCSX-Redux le 2026-12-23 : personnage 1 (`GKN`) contre personnage 4 (`GHN`), arène normale. Toutes les mesures sont égales aux valeurs du code. Le détail et les adresses sont dans l'étude (§4.3, 4.4, 4.7 et 4.10) et dans les specs.

- **Avancer et reculer** : 738 et 698 unités par seconde pour `GKN`, vitesse maximale atteinte en 0,20 s, arrêt immédiat. Chaque personnage a ses deux vitesses.
- **Esquive** : 997 unités par seconde pendant 0,752 s. Elle demande l'aura.
- **Aura** : vitesse × 1,5, contre du ki.
- **Charge du ki** : 5983 par seconde, réserve de 16000.
- **Épuisement** : 3,01 s sans pouvoir agir.
- **Limites** : ±480 en X et Z, de 0 à 768 en hauteur.
- **Caméra** : angle fixe, inclinaison 16,875°, distance de 544 à 3840 selon l'écart entre les combattants.
- **Nuages** : 80 images fixes dans le monde.

Vérifié dans le moteur, sans build ni lancement (`855a49aae`, plus la documentation des entrées de `ce-rebinding`) : contrôleur horizontal seulement, aucune caméra de groupe, une couche `Background` pour les modèles, un décalage de texture réglable par le jeu.

### Points non prouvés

- **Noms des boutons** : PROBABLES (disposition standard de la manette).
- **Autres personnages** : seul `GKN` a été mesuré. Les 37 autres vitesses viennent de la même table.
- **Passage de l'ouverture au combat** : lu dans le code, pas mesuré (tâche 1.2).
- **Mélange additif des nuages** : PROBABLE, d'après leur palette et leur mode de dessin.
- **Branche de contact du vol** : elle ne se produit pas face à un adversaire immobile. Laissée au morceau 4.

## What Changes

- **Un projet de jeu** `DbzLegendsGame`, première DLL gameplay (question 1).
- **Les données de vol** des 38 numéros de personnage, lues dans `VS.EXE` et écrites en secondes.
- **Les actions du joueur** : quatre directions, Triangle, et quatre doubles appuis.
- **Les états** : attente, avancer, reculer, esquiver, charger, épuisement ; et l'aura, limitée à la vitesse, au ki et à un éclaircissement du sprite.
- **Les séquences d'images** 2 à 6, 14 et 16, pour les 36 archives.
- **Les limites de l'arène**, sous forme de murs invisibles.
- **La caméra de combat**, et le passage du plan d'ouverture au combat après START.
- **Le décor lointain** remplacé par un panneau qui suit la caméra ; **le sol** dessiné en premier.
- **Le brouillard** refait pour être juste à toute hauteur de caméra.
- **Les nuages**, toujours visibles.
- **L'ombre** qui suit chaque combattant.
- **Un monde d'essai** (question 7).

### Dépendances dans CasaEngineMonogame

| Changement | Apport | État au 2026-12-23 |
|---|---|---|
| `add-billboard-animated-sprites` | Sprites face à la caméra | En cours |
| `add-directional-sprite-animations` | Animation selon l'angle | En cours |
| `add-sprite-depth-offset` | Pieds devant l'ombre | Accordé, en cours |
| `add-fog-color-intensity` | Brouillard qui éclaircit, matériaux sans brouillard | Plan en cours d'écriture |
| `add-runtime-input-rebinding` | Actions propres à chaque joueur | En cours |
| `add-input-sequence-recognition` | Double appui | Plan écrit, à approuver |
| `add-character-flying-movement` | Mode de vol | Plan approuvé le 2026-12-23 |
| `add-target-group-camera` | Caméra de groupe | Plan approuvé le 2026-12-23 |

Les tâches concernées restent ⚠️ tant que ces changements ne sont pas archivés. Les deux manques sont décrits dans le design (décisions 3 et 6), sans plan.

### Dépendances dans ce dépôt

- `add-battle-arena-conversion` : terminé sauf l'avis de l'auteur sur les arènes. Ce changement modifie deux de ses exigences ; il doit donc être archivé avant celui-ci.
- `add-fighter-sprite-conversion` : lecteur d'archives, planches et animations de repos terminés, fusionnés ici au commit `f42302a`.

### Hors périmètre

- Les coups, y compris le contact pendant le vol (morceau 4).
- Le changement de combattant (morceau 6).
- L'IA : l'adversaire ne bouge pas.
- Les jauges : le ki n'est pas affiché (morceau 5).
- L'aura dessinée, la poussière et les images rémanentes (morceau 7).
- Les sons et les voix (morceau 9).
- La grande arène du mode 1 et sa caméra (après le morceau 6).

## Capabilities

### New Capabilities

- `battle-flight` : déplacement d'un combattant dans l'arène, ki, commandes et caméra de combat.

### Modified Capabilities

- `battle-arena-conversion` : décor lointain et éclaircissement au loin changent ; les nuages s'ajoutent.

## Impact

- **Code** : `custom-tools/DbzLegendsGame/` (nouveau), `custom-tools/DbzLegendsConverter/`, et leurs tests.
- **Fichiers partagés avec les changements voisins** : `Program.cs`, `ProjectWriter.cs`, `VsExeConstants.cs`, `BattleArena*.cs` et le sous-module. Exécuter les changements l'un après l'autre.
- **Fusion** : `add-fighter-sprite-conversion` modifie aussi `docs/CASAENGINE_BATTLE_STUDY.md`. Un conflit simple est possible.
- **Git** : aucune ressource du jeu n'est commitée. Le projet généré reste ignoré.
