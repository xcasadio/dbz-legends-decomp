# Tasks

## Règle moteur moderne

Toute décision suit cette règle : le jeu et les features s'implémentent comme dans un moteur de jeu moderne (Unity, Unreal, Godot). On ne recrée pas le fonctionnement de la PSX ; on n'ajoute au moteur aucune exception de feature qui ne soit pas « moderne » ; on ne contourne pas les features du moteur dans la DLL gameplay (décision de l'auteur du 2026-12-22).

Chaque tâche cochée correspond à un commit `type(area): summary` qui inclut la mise à jour de ce fichier. Statuts : ⏳ Todo, 🚧 In progress, 🧪 Needs testing, ✅ Done (case cochée), ⚠️ Blocked (raison écrite sous la tâche).

**Plan approuvé par le coordinateur le 2026-12-23**, sous le mandat de l'auteur : groupes 1 à 3, puis 4.1 à 4.3. Le reste des groupes 4 et 5 attend une autre partie ou le moteur.

Commandes :

- `dotnet build custom-tools/DbzLegendsConverter/DbzLegendsConverter.slnx -m:4`
- `dotnet build custom-tools/DbzLegendsAnalyser/DbzLegendsAnalyser.slnx -m:4`
- `dotnet test` sur `DbzLegendsConverter.Tests`, `PsxFormats.Tests` et `DbzLegendsGame.Tests`

## 1. Preuves qui manquent

- [x] ✅ 1.1 Relire les adresses citées par les specs, plus quatre points : rôle du modèle d'aura à 8 faces, nombre exact de sommets et de faces des trois modèles, conditions de l'effet 14 dans les états 0x02 à 0x11 et 0x2A, écritures de la santé par un coup normal. Validation : un tableau « adresse, attendu, trouvé » sous cette tâche. Un écart passe la tâche en ⚠️.
  - Lecture faite dans les octets de `VS.EXE` et des archives, instruction par instruction, sans passer par Ghidra : c'est la source que Ghidra affiche. Niveau : CERTAIN pour chaque ligne.

  | Adresse | Attendu | Trouvé |
  |---|---|---|
  | 0x8004BF50 | charge de 40 pas, boules = table × charge / 40, au moins 1 | identique : 0x29 à 0x8004BFAC, 0x28 à 0x8004BFBC, division à 0x8004C01C |
  | 0x800835CB | boules : 20, 30, 10, 25 pour 1, 3, 21, 34 | 20, 30, 10, 25 |
  | 0x80083968, colonne 1 | ki : 16, 12, 14, 12, × 100 / 8 | identique : × 100 à 0x8004A34C, / 8 à 0x8004A3B8 |
  | 0x800835E4, colonne 1 | puissance : 1, 1, 1, 3 | 1, 1, 1, 3 |
  | 0x8004E3E4 | jauge = arrondi de (puissance × 111 / 5) × 6 | × (7 × 16 − 1) à 0x8004E3E8, / 5 à 0x8004E48C, × 6 à 0x8004E4D0 ; 132 mesuré pour 1 |
  | flux 3, 0x80021A1C | 32 par pas, 40 pas | identique (vitesse posée par 0x800432B0) |
  | flux 0x21, 0x80104D68 | dispersion 0, ±10, puis ±20 et ±10 | identique : seuils 10 et 20 ; un troisième seuil à 30 donne les mêmes valeurs que 20 |
  | 0x80042F74, 0x80082C8A | trois décalages de main, deux octets signés | identique : 0 à plat, 1 vers le haut, 2 vers le bas selon l'angle de visée |
  | 0x80042AFC | déviation de −135° à +135° sur deux angles | reste de la division par 3072, moins 1536, sur 4096 pour un tour |
  | 0x8004EE48 | intouchable, puis déviée, puis touchée | identique |
  | 0x800340A8 | couchée pour les états 0x02 à 0x0A, 0x1C et 0x2A ; debout sinon | identique |
  | 0x800340A8 | rotation de 0xA0 par pas, 280° par seconde | identique |
  | 0x800326AC | aura couchée : apparition en 3 pas | identique ; agrandie de 500, 1000, 1500 / 4096, puis à sa taille |
  | 0x80032C24 | aura debout : apparition en 3 pas | **écart** : visible dès le premier pas, avec une impulsion de 7 pas (0,35 s) |
  | 0x80033564, 0x800338E0 | disparition en 10 pas | 10 pas, mais la couleur arrive à zéro au 8e (0,40 s) |
  | 0x80026784, 0x80026888 | rémanence : 5 au plus, compte à rebours de 5 | identique |
  | 0x800817D8 | couleur 1 pour le personnage 3, 9 pour le 4 | 1 et 9 |

  - **Modèle à 8 faces** (0x80080B88) : c'est la traînée de l'aura couchée. Quatre lames croisées partent du combattant et s'étirent vers l'arrière, de 1000 unités avant l'échelle. `UpdateFighterAura` la dessine à la place, à la rotation et à la largeur de l'aura couchée, à partir du 4e pas. Sa longueur part de 200 / 4096 et gagne 500 / 4096 par pas, jusqu'à celle de l'aura. Une seule couleur de la palette (texel 0, 0), avec un dégradé dans les sommets. La tâche 2.7 la convertit donc.
  - **Modèles** : traînée 15 sommets et 8 faces (0x80080ADC, 0x80080B38) ; couchée 62 et 40 (0x80080D24, 0x80080B94) ; debout 62 et 40 (0x80081034, 0x80080EA4). Un en-tête = nombre de faces, adresse des sommets, adresse des faces. Une face = 4 numéros de sommet, puis 1 pour un triangle ou 0 pour un quadrilatère. L'erreur de lecture notée dans l'étude venait de l'ordre des deux adresses.
  - **Effet 14, la poussière** : né à chaque pas de la boucle d'animation d'un déplacement (flux 0x801023E0, boucle de 2 pas ; relu par `add-fighter-melee-combat`, qui corrige « toutes les 2 images » écrit d'abord ici ; aucune mesure) (états 0x02 à 0x11) si l'état d'avant était déjà un déplacement (0x02 à 0x09, octet +0x16B), si la direction est à 45° au plus de l'horizontale, et si le combattant est au sol (y = 0). État 0x2A : pas 1 et 2, au sol. État 0x17 (au sol après une chute) : pas 2 et 3.
  - **Santé** : `VS.EXE` écrit la santé (contexte + 0x15B2) à 7 endroits : départ à 1600 (0x80059650), limites 1600 et 0 (0x8005A64C, 0x8005A660), KO (0x8005A7C4), fin d'une scène (0x80036BB4, 0x80036BF4, 0x80036C28, table 0x80082264). Aucun coup et aucune boule. Mesure sur 40 s : 71 ajouts à la jauge, dont 8 boules, et 1600 de santé pour les deux combattants à chaque image.
  - Conséquence de l'écart : la spec de l'aura est précisée (apparition de chaque forme, traînée). Rien d'autre ne change.
- [x] ✅ 1.2 Mesurer dans PCSX-Redux, sous le verrou `%TEMP%/pcsx-redux.lock` : une salve complète, une salve sans assez de ki, une boule déviée. Validation : place de la boule, ki et nombre de boules à chaque pas, notés ici ; captures hors de git.
  - Personnage 1 en (982, 0, 0), qui vise le personnage 4 en (482, 0, 0). Carré tenu 45 pas. Valeurs lues dans la mémoire une fois par pas.

  | Pas après le relâchement | Ki, salve complète | Ki, départ à 1000 | Boules parties | Première boule |
  |---|---|---|---|---|
  | 1 | 15800 | 800 | 1 | (952, −45, 0) |
  | 2 | 15600 | 600 | 2 | (920, −45, −1) |
  | 5 | 15000 | 0 | 5 | (824, −45, −4) |
  | 10 | 14000 | 0 | 10 | (664, −45, −9) |
  | 20 | 12000 | 0 | 20 | (344, −45, −19) |
  | 22 | 11600 | 0 | 20 | (280, −45, −21) |

  - **Salve complète** : la charge s'arrête à 40, puis 20 boules, une par pas, à 200 de ki. Le jeu paie encore 2 pas sans boule : défaut non repris (décision 10).
  - **Sans assez de ki** : la salve va au bout, le ki s'arrête à 0. Ensuite, l'état d'épuisement 0x20 commence. C'est le choix du plan : il est confirmé.
  - **Vol** : 32 unités par pas, tout droit. La boule est vue 39 pas et a disparu au 40e.
  - **Départ** : 30 unités devant le personnage 1 et 45 au-dessus du sol ; 21 et 30 pour le personnage 4.
  - **Boule déviée** (aura allumée) : au contact, à x = 472, la boule 1 repart avec les deux angles changés : (473, −73, −32), (474, −101, −49), (475, −129, −66). Même vitesse, même durée de vie, et la jauge ne bouge pas.
  - **Coup pendant la charge** : un tireur touché quitte l'état de tir. La salve est perdue, aucune boule ne part.
  - **Jauge** : 132 par boule qui touche, santé inchangée à 1600.

## 2. Conversion

- [x] ✅ 2.1 Lire et contrôler les valeurs du tir et de l'aura dans `KiAttackConstants.cs`, sur le modèle de `BattleFlightConstants.cs`. Validation : tests des personnages 1, 3, 21 et 34 du design, et d'une instruction modifiée.
  - Repères lus dans `VS.EXE`, prêts pour `KiAttackConstants.cs` (aucun code écrit) :
    - Tir : 0x8004BFAC (limite 0x29), 0x8004BFBC (charge 0x28), 0x8004C058 (minimum 1), 0x8004A3A0 (colonne 1 du ki), 0x8004E12C (colonne 1 de la puissance), 0x8004343C (vitesse 0x20), 0x800434E8 (échelle ajoutée 0x200), 0x80042B14 (déviation −0x600, reste par 0xC00 à 0x80042B18). Durée de vie : fin du flux 3, 0x80021AC4 (40).
    - Dispersion : bloc 0x80104D68 à 0x80104E37 ; seuils à 0x80104D72 et 0x80104D86.
    - Main : place du premier morceau des séquences 10 (à plat), 11 (vers le bas, visée de 0x100 à 0x800) et 12 (vers le haut, de 0x800 à 0xE00), plus les paires 0, 2 et 1 de 0x80082C8A. Vérifié : (30, 45) pour le personnage 1 et (21, 30) pour le 4, comme en 1.2.
    - Aura : 0x80034588 (rotation −0xA0), 0x800346B4 (traînée +0x1F4), 0x800342B8 et 0x80034360 (traînée 200 au départ), 0x800342B0 (3 pas), 0x800343F0 (10 pas), 0x80032C30 (échelle 0x11F4), 0x80032C40 (1000), 0x80032C4C (600), 0x80033380 (−300), 0x800341DC et 0x80034214 (700), 0x8003424C (300), hasard modulo 600. Disparition : 400 par pas en plus (couchée), 400 et 200 en moins (debout), couleur −0x10 depuis 0x80.
- [x] ✅ 2.2 Ajouter `KiAttackSettings` et `FighterKiAttackTable` à la DLL du jeu, les enregistrer dans `BattleData` et les écrire en `.typeddata`. Validation : test d'écriture puis de relecture pour les 38 numéros.
- [x] ✅ 2.3 Étendre `EffectPictureLoader` à la seconde image et aux cinq palettes d'`EFF_AUTO.B`. Validation : tests avec des données fabriquées, et l'image de l'ombre inchangée.
- [x] ✅ 2.4 Lire les suites, les groupes et les délais des effets dans `VS.EXE`, et assembler une planche par effet. Validation : tests du nombre d'images, des tailles, des morceaux assemblés et de la transparence ; planches comparées à l'œil aux images du jeu.
  - **Suite de chaque effet** : le jeu choisit la suite et avance d'une image dans le même pas (`StepAnimStream` 0x800539D0). Les images montrées sont donc relues en rejouant chaque flux, et le convertisseur contrôle le flux entier.
  - **Écarts avec l'étude** : la flamme boucle sur ses trois dernières images ; la boule et la poussière changent de suite selon la vue, pas de forme selon la direction ; les éclairs et les traits de vitesse sont opaques. Design et spec corrigés.
  - Planches regardées une par une.
- [ ] 🧪 2.5 Écrire les `.particle` et les `.vfx` des effets courts, avec les deux versions du coup fort. Validation : `VisualEffectAsset.Validate()` sans erreur dans un test, et ouverture dans l'éditeur.
  - 17 effets : le coup fort et la poussière vue de côté ont une version droite et une version gauche. Profondeur : 4 unités vers la caméra, une place de la table de tri du jeu.
  - Reste à faire : ouverture dans l'éditeur.
- [x] ✅ 2.6 Écrire les `.anim2d` de la boule (directionnelle), de la flamme et de la lueur. Validation : tests des durées, des directions et de l'origine.
  - La flamme a une animation de début (5 images), puis une boucle. La lueur est écrite sans mélange additif : la clé `blend_mode` arrive avec le moteur 7b5ee9699 (tâche 4.4).
  - Même commit que 2.5 : les deux tâches partagent `BattleEffectWriter.cs`.
- [ ] 🧪 2.7 Écrire les modèles, la texture et les 10 matériaux de l'aura. Dépend de 1.1. Validation : tests du nombre de faces et des couleurs, et ouverture dans l'éditeur.
  - La forme debout est écrite déjà dressée : le jeu la tourne d'un quart de tour au dessin.
  - Reste à faire : ouverture dans l'éditeur.
- [x] ✅ 2.8 Mettre à jour `docs/DBZ_LEGENDS_CONVERTER.md` et écrire l'ADR des trois familles d'effets. Validation : l'index des ADR la cite et `openspec validate add-fighter-ki-attacks --strict` passe.
  - ADR-0014. `openspec validate --strict` : valide.

## 3. Règles sans affichage

- [x] ✅ 3.1 Écrire `KiBlastVolley` : charge, nombre de boules, cadence, dispersion, coût. Validation : tests des specs « Charge », « Nombre », « Cadence », « Coût » et « Dispersion » à 30, 60 et 144 images par seconde.
  - Tests aux trois fréquences ; la suite `DbzLegendsGame.Tests` passe (138 tests, tâches 3.1 à 3.4 ensemble).
- [x] ✅ 3.2 Écrire `KiBlastProjectile` : vol, durée de vie, filtre des cibles, déviation avec graine. La recherche de contact est une interface. Validation : tests des specs « Vol », « Impact », « Déviation » et « Boules qui se croisent », sans moteur physique.
  - Un coup passe par `IHitResolver` (contrat commun) : il n'y a pas d'événement `KiBlastHit`.
- [x] ✅ 3.3 Brancher la recherche de contact sur `PhysicsWorld.ShapeSweep`. Validation : test avec un vrai monde physique, une cible et un sol, à 10 et 144 images par seconde.
  - Remplacé en 5.1 par `KiBlastBodyContacts` : le volume physique est centré sur les pieds, donc une boule passait au-dessus (design, décision 3).
- [x] ✅ 3.4 Écrire les courbes de l'aura : apparition, disparition, rotation, impulsion. Validation : tests contre les valeurs du jeu calculées pas à pas, et résultat égal aux trois fréquences.
  - Les valeurs suivent le temps écoulé depuis le dernier changement.

## 4. Affichage

- [ ] 🧪 4.1 Écrire `FighterAuraView` et un monde d'essai avec les 10 couleurs et les deux formes. Dépend de 2.7 et 3.4. Validation : captures de l'essai comparées au jeu.
  - Vérifié par la session le 2026-12-24 : monde `ki-attacks.json` (les dix couleurs l'une après l'autre, debout et couchée) et aura des combattants dans `fighter-flight.json`.
  - Sur un sol clair, l'addition sature : le centre est blanc et la couleur ne se lit que sur les bords et la traînée.
  - Reste à faire : comparer les captures à celles du jeu.
- [x] ✅ 4.2 Écrire la réserve de boules et leur affichage directionnel. Dépend de 2.6 et 3.3. Validation : essai avec 180 boules, temps de calcul noté ici, aucune allocation pendant le vol.
  - Vérifié par la session : 180 boules en vol, 0,055 ms par mise à jour (journal du lanceur, build Debug) ; test : 0 octet alloué pendant le vol.
- [x] ✅ 4.3 Jouer les effets courts avec `CutsceneDirector.PlayEffect`, avec leur place au hasard et `StopAll`. Dépend de 2.5. Validation : test qui joue chaque effet et vérifie qu'il ne reste aucune entité à la fin.
  - Test : chaque effet se joue et ne laisse aucune entité. Effets vus à l'écran par la session.
- [ ] 🧪 4.4 Afficher la flamme de charge et la lueur de la main. Validation : captures comparées au jeu.
  - Moteur 5b7a9894d. Vérifié par la session dans `fighter-flight.json` : flamme et étincelles de charge, lueur à la main pendant le tir.
  - Reste à faire : comparer les captures à celles du jeu.
- [ ] 🧪 4.5 Afficher la rémanence avec une réserve de 5 sprites par combattant. Validation : test des naissances et des fins, puis captures.
  - Test des naissances et des fins. Vérifié par la session avec un déclencheur temporaire, non committé : trois ou quatre images derrière le combattant, qui s'éteignent.
  - Vérifié par la session avec le vrai déclencheur (tâche 5.3), dans `battle.json` : images d'une poursuite, qui pâlissent puis s'éteignent.
  - Reste à faire : comparer les captures à celles du jeu.

## 5. Intégration au combat

- [x] ✅ 5.1 Brancher la salve sur l'état de tir, et les réponses des cibles (touchée, déviée, traversée). Validation : test d'une salve complète entre deux combattants, ki compris.
  - `BattleKi` porte les salves, les boules et les auras du combat ; `BattleGameplayMode` la crée, l'appelle à chaque pas et la libère.
  - Test : du bouton à la jauge, ki compris, à 30, 60 et 144 images par seconde ; une cible avec aura dévie les boules.
  - **Défaut trouvé et corrigé** : le volume physique est centré sur les pieds, donc aucune boule ne touchait (design, décision 3).
- [x] ✅ 5.2 Faire passer les coups par le vrai `IHitResolver` et jouer les étincelles de `HitLanded`. Validation : test de chaque sorte de coup, garde comprise.
  - Test : une étincelle par sorte de coup, garde comprise. Une boule gardée joue l'effet 2, pas l'impact.
- [x] ✅ 5.3 Brancher la fumée, la poussière, les traits de vitesse, l'impulsion d'aura et la rémanence sur les événements d'animation. Validation : test de chaque événement et de la règle du sol.
  - Écrite par la session de `add-fighter-melee-combat` (`FighterEffects`), sur décision du coordinateur. `BattleKi` lui offre `Effects`, `PulseAura` et `SetLeavesImages` ; `BattleGameplayMode` la crée, l'appelle à chaque pas et la libère.
  - Tests de chaque effet et de la règle du sol : `FighterEffectsTests`. Vérifié par la session dans `battle.json` le 2026-12-24 : fumée des attaques et des chutes, poussière, traits de vitesse, impulsion d'aura et rémanence.
  - **Défaut trouvé et corrigé** : loin du centre de l'arène, l'aura, la flamme, la lueur, les boules et la rémanence n'étaient plus dessinées. Le moteur prend un modèle ou un sprite animé pour un décor fixe et le cherche là où il est entré dans le monde ; `MovingEntity` déclare ces entités mobiles.
- [x] ✅ 5.4 Lire le camp et la cible des six combattants, et vider les effets au début d'une scène. Validation : test à trois contre trois, sans tir contre son camp.
  - Test à trois contre trois : personne ne touche son camp, les boules suivent la cible du moment, une scène commence sans boule, effet ni aura.
- [x] ✅ 5.5 Essai complet à 30, 60 et 144 images par seconde, avec les 38 numéros. Validation : liste des numéros vus, captures hors de git, temps de calcul noté ici.
  - Tests automatiques, `FighterKiBattleTests` : les 38 numéros donnent un coup léger, chargent, allument leur aura à sa hauteur, tirent le bon nombre de boules et touchent, à 30, 60 et 144 images par seconde chacun.
  - Vérifié par la session le 2026-12-24, numéros vus : 1 à 38, tous. Chacun seul face à un adversaire immobile (charge, aura, salve, coup léger), puis en équipe de trois face à l'IA. À l'écran, chaque numéro est vu à une ou deux des trois cadences ; seuls les tests couvrent les trois pour tous. Aucun personnage sans tir, sans aura, mal placé ou en erreur.
  - Temps de calcul du ki à trois contre trois, à 144 images par seconde, en build Debug : 0,009 ms par image en médiane, 0,056 ms au pire en moyenne sur une seconde. Mesuré avec une trace temporaire, non committée ; les cadences de 30, 60 et 144 sont tenues.
  - La chute vers 44 images par seconde vue pendant l'essai ne vient pas du jeu : une autre fenêtre avait pris le premier plan, et MonoGame dort 20 ms par image quand la fenêtre est inactive (`Game.InactiveSleepTime`). Mesuré le 2026-12-24 à trois contre trois : fenêtre active, 144 images par seconde du plan d'ouverture au combat, sur quatre lancements à froid et quatre redémarrages dans la même partie, avec 1,1 à 2,5 ms de mise à jour et de dessin par image ; fenêtre inactive, 22,5 ms par image, dont 20,7 ms de sommeil. Au premier combat d'un lancement, la compilation des méthodes et le premier chargement allongent quelques images isolées, 32 ms au pire une fois passées les deux premières secondes de chargement, avant l'entrée des combattants ; elles ont disparu au redémarrage.
  - **Défaut trouvé et corrigé** : aucune pose de tir n'était convertie, donc tous gardaient leur pose de repos en chargeant et en tirant. Poses `shoot-level`, `shoot-low` et `shoot-high`, lues dans l'état 0x21 (0x80104C70).
  - ⚠️ **Attend l'auteur** : le commit a9544e7, seul en tête de `xcasadio/vs-ki`, arrondit la montée d'une boule vers le haut par paliers de 1/32 du chemin. Il reproduit une mesure du jeu, mais ce palier vient du calcul en nombres entiers de la PSX. Il n'est pas fusionné ; la suite est dans `xcasadio/vs-ki-hits`, qui part du commit précédent.
  - **Part des boules qui touchent**, mesurée dans l'émulateur le 2026-12-24 et vérifiée par la session : charge pleine, adversaire immobile à la même hauteur, tirage au hasard différent à chaque salve. Le jeu : 20 salves par ligne pour le numéro 1, au milieu d'une case du terrain (z = 256), et 12 pour les 27 et 32, à z = 0. Nous : 40 salves.

    | Numéro | Distance | Jeu | Nous | Nous avec a9544e7 |
    |---|---|---|---|---|
    | 1 | 320 | 214 sur 400 (54 %) | 78 % | 51 % |
    | 1 | 160 | 306 sur 400 (77 %) | 84 % | 77 % |
    | 27 | 320 | 0 sur 120 | 10 % | 0,8 % |
    | 27 | 160 | 1 sur 120 | 10 % | 1,0 % |
    | 32 | 320 | 0 sur 180 | 8 % | 0,5 % |
    | 32 | 160 | 1 sur 180 | 3 % | 1,0 % |

    L'écart qui reste pour le numéro 1 vient donc de la montée des boules, et de rien d'autre de connu.
  - **Boules qui traversent un adversaire déjà touché, point fermé, rien à appliquer.** C'est un défaut du jeu à la limite z = 0 du terrain, où les premières mesures ont été faites. 0x800438C0 replie les coordonnées sur 16 bits : quand la boule est à z négatif, ne va pas vers les z positifs, et que la cible est à z positif, la cible est cherchée 65536 unités plus loin et la boule passe. Le cas inverse existe aussi, et le même calcul est fait en x. L'adversaire touché recule en dérivant de quelques unités, donc il change de côté après la première touche.
    - Relevé de 1200 boules, avec la position et l'état de la cible au passage. À z = 256 et 320 unités, la géométrie seule explique 398 boules sur 400 ; à z = 0, la géométrie et le repliement en expliquent 394 sur 400, et la part des touches tombe à 121 sur 400 (30 %).
    - Éliminé par ce relevé : un temps mort après une touche (194 des 214 touches à z = 256 portent sur une cible déjà dans l'état 0x16), une seule touche par pas ou par salve (jusqu'à 16 par salve), une boîte changée par la pose (`StepFighterAnimAndProximity`, appel à 0x80047708, remet toujours la boîte 0x80101BA4). Les cases de 512 unités sont hors de cause : elles ne servent qu'à la liste du décor, pas à celle des combattants.
