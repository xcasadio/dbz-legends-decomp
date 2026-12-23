# Tasks

## Règle moteur moderne

Toute décision suit cette règle : le jeu et les features s'implémentent comme dans un moteur de jeu moderne (Unity, Unreal, Godot). On ne recrée pas le fonctionnement de la PSX ; on n'ajoute au moteur aucune exception de feature qui ne soit pas « moderne » ; on ne contourne pas les features du moteur dans la DLL gameplay (décision de l'auteur du 2026-12-22).

Chaque tâche cochée correspond à un commit `type(area): summary` qui inclut la mise à jour de ce fichier. Statuts : ⏳ Todo, 🚧 In progress, 🧪 Needs testing, ✅ Done (case cochée), ⚠️ Blocked (raison écrite sous la tâche).

**Plan à relire par le coordinateur.** Après son accord, les groupes 1 à 3 peuvent commencer tout de suite. Les groupes 4 et 5 attendent une autre partie ou le moteur.

Commandes :

- `dotnet build custom-tools/DbzLegendsConverter/DbzLegendsConverter.slnx -m:4`
- `dotnet build custom-tools/DbzLegendsAnalyser/DbzLegendsAnalyser.slnx -m:4`
- `dotnet test` sur `DbzLegendsConverter.Tests`, `PsxFormats.Tests` et `DbzLegendsGame.Tests`

## 1. Preuves qui manquent

- [ ] ⏳ 1.1 Relire dans Ghidra, en lecture seule, les adresses citées par les specs, plus quatre points : rôle du modèle d'aura à 8 faces, nombre exact de sommets et de faces des trois modèles, conditions de l'effet 14 dans les états 0x02 à 0x11 et 0x2A, écritures de la santé par un coup normal. Validation : un tableau « adresse, attendu, trouvé » sous cette tâche. Un écart passe la tâche en ⚠️.
- [ ] ⏳ 1.2 Mesurer dans PCSX-Redux, sous le verrou `%TEMP%/pcsx-redux.lock` : une salve complète, une salve sans assez de ki, une boule déviée. Validation : place de la boule, ki et nombre de boules à chaque pas, notés ici ; captures hors de git.

## 2. Conversion

- [ ] ⏳ 2.1 Lire et contrôler les valeurs du tir et de l'aura dans `KiAttackConstants.cs`, sur le modèle de `BattleFlightConstants.cs`. Validation : tests des personnages 1, 3, 21 et 34 du design, et d'une instruction modifiée.
- [ ] ⏳ 2.2 Ajouter `KiAttackSettings` et `FighterKiAttackTable` à la DLL du jeu, les enregistrer dans `BattleData` et les écrire en `.typeddata`. Validation : test d'écriture puis de relecture pour les 38 numéros.
- [ ] ⏳ 2.3 Étendre `EffectPictureLoader` à la seconde image et aux cinq palettes d'`EFF_AUTO.B`. Validation : tests avec des données fabriquées, et l'image de l'ombre inchangée.
- [ ] ⏳ 2.4 Lire les suites, les groupes et les délais des effets dans `VS.EXE`, et assembler une planche par effet. Validation : tests du nombre d'images, des tailles, des morceaux assemblés et de la transparence ; planches comparées à l'œil aux images du jeu.
- [ ] ⏳ 2.5 Écrire les `.particle` et les `.vfx` des effets courts, avec les deux versions du coup fort. Validation : `VisualEffectAsset.Validate()` sans erreur dans un test, et ouverture dans l'éditeur.
- [ ] ⏳ 2.6 Écrire les `.anim2d` de la boule (directionnelle), de la flamme et de la lueur. Validation : tests des durées, des directions et de l'origine.
- [ ] ⏳ 2.7 Écrire les modèles, la texture et les 10 matériaux de l'aura. Dépend de 1.1. Validation : tests du nombre de faces et des couleurs, et ouverture dans l'éditeur.
- [ ] ⏳ 2.8 Mettre à jour `docs/DBZ_LEGENDS_CONVERTER.md` et écrire l'ADR des trois familles d'effets. Validation : l'index des ADR la cite et `openspec validate add-fighter-ki-attacks --strict` passe.

## 3. Règles sans affichage

- [ ] ⏳ 3.1 Écrire `KiBlastVolley` : charge, nombre de boules, cadence, dispersion, coût. Validation : tests des specs « Charge », « Nombre », « Cadence », « Coût » et « Dispersion » à 30, 60 et 144 images par seconde.
- [ ] ⏳ 3.2 Écrire `KiBlastProjectile` : vol, durée de vie, filtre des cibles, déviation avec graine. La recherche de contact est une interface. Validation : tests des specs « Vol », « Impact », « Déviation » et « Boules qui se croisent », sans moteur physique.
- [ ] ⏳ 3.3 Brancher la recherche de contact sur `PhysicsWorld.ShapeSweep`. Validation : test avec un vrai monde physique, une cible et un sol, à 10 et 144 images par seconde.
- [ ] ⏳ 3.4 Écrire les courbes de l'aura : apparition, disparition, rotation, impulsion. Validation : tests contre les valeurs du jeu calculées pas à pas, et résultat égal aux trois fréquences.

## 4. Affichage

- [ ] ⏳ 4.1 Écrire `FighterAuraView` et un monde d'essai avec les 10 couleurs et les deux formes. Dépend de 2.7 et 3.4. Validation : captures de l'essai comparées au jeu.
- [ ] ⏳ 4.2 Écrire la réserve de boules et leur affichage directionnel. Dépend de 2.6 et 3.3. Validation : essai avec 180 boules, temps de calcul noté ici, aucune allocation pendant le vol.
- [ ] ⏳ 4.3 Jouer les effets courts avec `CutsceneDirector.PlayEffect`, avec leur place au hasard et `StopAll`. Dépend de 2.5. Validation : test qui joue chaque effet et vérifie qu'il ne reste aucune entité à la fin.
- [ ] ⚠️ 4.4 Afficher la flamme de charge et la lueur de la main. Validation : captures comparées au jeu.
  - Bloquée par `add-animated-sprite-blending` (CasaEngineMonogame), pas encore écrit.
- [ ] ⚠️ 4.5 Afficher la rémanence avec une réserve de 5 sprites par combattant. Validation : test des naissances et des fins, puis captures.
  - Bloquée par `add-animated-sprite-blending` (CasaEngineMonogame), pas encore écrit.

## 5. Intégration au combat

- [ ] ⚠️ 5.1 Brancher la salve sur l'état de tir, et les réponses des cibles (touchée, déviée, traversée). Validation : test d'une salve complète entre deux combattants, ki compris.
  - Bloquée par `add-fighter-melee-combat` : états, volumes de corps, réponse des cibles.
- [ ] ⚠️ 5.2 Envoyer `KiBlastHit` et jouer les étincelles de `HitLanded`. Validation : test de chaque sorte de coup, garde comprise.
  - Bloquée par `add-fighter-melee-combat` : événements des coups.
- [ ] ⚠️ 5.3 Brancher la fumée, la poussière, les traits de vitesse, l'impulsion d'aura et la rémanence sur les événements d'animation. Validation : test de chaque événement et de la règle du sol.
  - Bloquée par `add-fighter-melee-combat` : événements d'animation. La rémanence attend aussi 4.5.
- [ ] ⚠️ 5.4 Lire le camp et la cible des six combattants, et vider les effets au début d'une scène. Validation : test à trois contre trois, sans tir contre son camp.
  - Bloquée par `add-battle-teams-and-hud`.
- [ ] ⚠️ 5.5 Essai complet à 30, 60 et 144 images par seconde, avec les 38 numéros. Validation : liste des numéros vus, captures hors de git, temps de calcul noté ici.
  - Bloquée par 5.1 à 5.4.
