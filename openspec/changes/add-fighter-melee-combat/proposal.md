# Proposal

**Statut : approuvé le 2026-12-23 par le coordinateur, sous le mandat « mode VS complet » de l'auteur : décisions M1 à M12 et M14. M13 est retirée, parce que `add-battle-sound-conversion` a déjà converti les sons.**

## Règle moteur moderne

Toute décision suit cette règle : le jeu et les features s'implémentent comme dans un moteur de jeu moderne (Unity, Unreal, Godot). On ne recrée pas le fonctionnement de la PSX ; on n'ajoute au moteur aucune exception de feature qui ne soit pas « moderne » ; on ne contourne pas les features du moteur dans la DLL gameplay (décision de l'auteur du 2026-12-22).

Les mots de l'auteur : « il faut implémenter le jeu et les features comme si on le faisait dans un moteur de jeu moderne (Unity, Unreal, Godot). On ne recrée pas le fonctionnement de la PSX, on ne rajoute pas au moteur d'exception de feature qui ne soit pas "moderne", et on ne contourne pas les features du moteur dans la DLL gameplay. »

Les durées sont en secondes, jamais en nombre d'images. Aucun interpréteur des flux de la console n'entre dans le jeu : le convertisseur les traduit en animations, en événements et en données d'attaque.

## Why

C'est la partie A du mode VS. À la fin, un combattant frappe, garde, contre, enchaîne et subit, avec les 38 personnages. Les attaques de ki (B), l'IA (C), les super attaques (D) et les équipes (E) attendent ses données et ses contrats.

### Faits vérifiés

Le détail, les adresses et les niveaux de preuve sont dans `docs/FIGHTER_MELEE_COMBAT.md`. Les tableaux des 38 personnages sont dans `docs/FIGHTER_MELEE_TABLES.md`, produits par `custom-tools/scripts/fighter_melee_tables.py`. Lu dans `VS.EXE` et les 36 archives, puis mesuré pas par pas dans PCSX-Redux le 2026-12-23, personnage 1 contre personnage 4.

- **Tous les personnages ont les mêmes attaques** : mêmes durées, mêmes déplacements, même portée. Les 36 archives désignent les mêmes flux. Un personnage diffère par ses images, ses coûts en ki, son apport à la jauge, ses vitesses et ses voix.
- **Le corps à corps n'enlève pas de santé.** Les coups remplissent POWER BALANCE. Seule la fin d'une super attaque baisse la santé, donc un K.-O. vient toujours d'une scène.
- Onze attaques et suites : deux coups légers, trois lourds (haut, bas, retrait), trois rafales, la poursuite, le contre et l'appel d'un coéquipier.
- Le compteur commence à 2, compte les attaques enchaînées et revient à 0 après 1,05 s.

### Points non prouvés

- Noms des boutons : PROBABLES.
- Lien entre un personnage et sa banque de voix : INCONNU (tâche 1.2).
- Rôle des états 0x15, 0x1B, 0x2B à 0x2D et 0x2E et suivants : INCONNU. Aucun ordre ni aucun coup lu ne les demande.
- Contacts d'une rafale en cercle : mesurés sur 34 pas, calculés au-delà.

## What Changes

- **Un document de référence et ses tableaux générés**, déjà écrits avec ce plan.
- **Des données d'attaque** communes et par personnage, en secondes et en unités par seconde.
- **Les animations** des séquences 8, 9, 13 et 17 à 25 des 36 archives, avec leurs événements de voix et de poussière.
- **Le lien entre un personnage et sa banque de voix**, et l'usage des sons déjà convertis par `add-battle-sound-conversion`.
- **Les règles** dans `DbzLegendsGame` : coups, touches, garde, contre, réactions, enchaînements, étourdissement, compteur, K.-O.
- **Les contrats publics** pour B, C, D et E : ordres, état lisible, événements, santé.
- **Un monde d'essai**, à deux joueurs ou contre un adversaire immobile.

### Décisions prises sous le mandat

Chaque ligne est un choix non évident. Le coordinateur peut en renverser un.

| # | Choix | Raison |
|---|---|---|
| M1 | Les coups n'enlèvent pas de santé. | C'est la règle du jeu, prouvée. La donner à D garde un seul endroit qui blesse. |
| M2 | Un coup léger touche une fois et vaut l'attaque entière. | Le jeu refait le test à chaque pas, 6 à 9 fois, puis divise par 6. Ce sont les pas de la console. |
| M3 | Une rafale donne 50 coups, un toutes les 0,10 s. | Le jeu divise le coût et l'apport par 50, et change d'image toutes les 0,10 s. Les rafales en cercle y touchent environ 75 fois, à cause des sauts de 45° : cet écart n'est pas repris. |
| M4 | L'attaquant tourne ou se balance d'un mouvement continu. | Les sauts viennent du calcul par pas. Rayon et durée du tour sont gardés. |
| M5 | Le recalage devant l'adversaire devient un déplacement rapide de 0,05 s au plus, avec collisions. | C'est le « Motion Warping » d'Unreal. Le jeu téléporte. |
| M6 | Le contre du joueur : la direction du coup, puis Croix, ou les deux ensemble, dans les 0,25 s avant l'impact. | Règle du jeu, 5 pas. Mesuré le 2026-12-23 : Croix puis la direction ne contre pas. |
| M7 | L'IA contre par le même ordre que le joueur, tiré une seule fois par attaque. | Une seule source d'ordres. La chance et son bonus restent ceux du jeu. |
| M8 | Un combattant poursuivi ou enchaîné ne peut que s'échapper. | Règle explicite du jeu ; sans elle, l'enchaînement ne tient pas. |
| M9 | Projeté vers le bas, il tombe jusqu'au sol, quelle que soit la hauteur, puis rebondit deux fois et reste 2,06 s à terre. La chute a une vitesse de départ et une gravité. | Mesuré : 28, 56, 84… unités par pas jusqu'au sol, depuis 700 comme depuis 200. Corrigé le 2026-12-23, avec l'accord du coordinateur. |
| M10 | L'archive `BU` a la même portée dans toutes les vues. | Dans le jeu, un segment manque dans deux vues : le coup dépendrait de la caméra. |
| M11 | Deux coups au même instant touchent tous les deux. | Dans le jeu, l'ordre des tâches choisit le gagnant. |
| M12 | L'apport n'est pas arrondi. | Le jeu tronque à chaque contact : 78 au lieu de 79,92. |
| M15 | Quatre règles suivent les mesures du 2026-12-23 et non la première lecture : les limites de l'arène arrêtent une projection sans étourdir ; l'échappée dure 0,30 s, couvre 300 unités et allume l'aura ; un projectile contre l'aura est dévié, sans apport ; un coup gardé repousse de 20 unités en 0,10 s. | La mesure l'emporte sur la première lecture du code. |
| M16 | Une poursuite dure au moins 0,05 s. | À l'instant du coup, l'adversaire est encore proche : sans ce minimum, la poursuite finirait avant de commencer. |
| M14 | Un ordre donné pendant une attaque n'est pas gardé, sauf pour les suites prévues. | Même choix que l'auteur pour le vol (question 10). |

Aucune question ne reste ouverte pour l'auteur.

### Dépendances dans CasaEngineMonogame

Aucun manque nouveau n'a été trouvé. Les tâches concernées restent ⚠️ tant que ces changements ne sont pas archivés.

| Changement | Apport |
|---|---|
| `add-character-flying-movement` | Déplacements des attaques et des projections |
| `add-input-sequence-recognition` | Double appui, suite, demi-tour, appuis répétés |
| `add-runtime-input-rebinding` | Actions propres à chaque joueur |
| `add-directional-sprite-animations`, `add-billboard-animated-sprites`, `add-sprite-depth-offset` | Affichage des combattants |
| `add-target-group-camera` | Caméra du monde d'essai |

### Dépendances dans ce dépôt

- `add-fighter-sprite-conversion` : lecteur d'archives et planches, terminés.
- `add-battle-sound-conversion` : lecteur VAB, bruitages `battle-cue-01` à `battle-cue-22` et 203 voix de coups, terminés.
- `add-battle-flight` : règles du vol et du ki, terminées. Son script de combattant (5.1) et ses commandes (5.2) sont attendus par les groupes 5 et 6.

### Ce que les autres parties attendent d'ici

- **B** : l'ordre de tir et sa charge, la règle de touche d'un projectile, les événements de poussière et d'images rémanentes.
- **C** : la source d'ordres, la vue de la situation, la règle de chance du contre.
- **D** : la santé et la façon de la baisser, l'arrêt du combat pendant une scène.
- **E** : les événements, l'apport à la jauge, le K.-O., le verrou de cible, l'appel d'un coéquipier.

### Hors périmètre

- Projectiles, aura dessinée, étincelles, images rémanentes et poussière dessinées (B).
- Décisions et profils de l'IA (C).
- Scènes de super attaque et leurs dégâts (D).
- Équipes, calcul de POWER BALANCE, affichage, victoire, musique (E).
- Choix du personnage (F).
- Mode 1 et grande arène.

## Capabilities

### New Capabilities

- `fighter-melee-data` : conversion des attaques et des animations du corps à corps, et voix de chaque personnage.
- `fighter-melee-combat` : règles du corps à corps, des ordres jusqu'au K.-O.
- `battle-combat-contracts` : ordres, situation et événements partagés entre les parties du combat.

### Modified Capabilities

Aucune.

## Impact

- **Code** : `custom-tools/DbzLegendsGame/`, `custom-tools/DbzLegendsConverter/`, `custom-tools/DbzLegendsAnalyser/PsxFormats/`, et leurs tests.
- **Fichiers partagés avec les branches B à F** : `BattleData.cs`, `Program.cs`, `ProjectWriter.cs`, `Ids.cs`. Les valeurs vont dans des fichiers à part.
- **Git** : aucune image et aucun octet de flux. Les tableaux ne contiennent que des valeurs de règles.
