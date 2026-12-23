# Tasks

## Règle moteur moderne

Toute décision suit cette règle : le jeu et les features s'implémentent comme dans un moteur de jeu moderne (Unity, Unreal, Godot). On ne recrée pas le fonctionnement de la PSX ; on n'ajoute au moteur aucune exception de feature qui ne soit pas « moderne » ; on ne contourne pas les features du moteur dans la DLL gameplay (décision de l'auteur du 2026-12-22).

**Statuts :** ⏳ Todo · 🚧 In progress · 🧪 Needs testing · ✅ Done · ⚠️ Blocked. Une tâche = un commit, qui met à jour ce fichier.

**Contrôles communs**, notés « contrôles » ci-dessous :
- `dotnet build custom-tools/DbzLegendsConverter/DbzLegendsConverter.slnx` ;
- `dotnet test custom-tools/DbzLegendsConverter/DbzLegendsConverter.slnx`.

Plan approuvé par l'auteur le 2026-12-23, option A pour les six questions.

## 1. Décisions et mesures

- [x] ✅ 1.1 Reporter les réponses de l'auteur (Q1 à Q6) dans `proposal.md`, `design.md`, la spec et ce fichier ; corriger `docs/translation.md`, qui comptait モードセレクト parmi les entrées. Validation : `openspec validate add-mode-select-menu --strict`. **Fait le 2026-12-23**.
- [x] ✅ 1.2 Mesurer l'entrée, la cadence, la sortie vers Options et la musique dans PCSX-Redux, et les noter dans l'étude avec la méthode. Validation : deux relevés identiques de l'entrée. **Fait le 2026-12-23**, avec l'étude : 108 balayages dans les deux relevés, aucun écart avec le code porté sur les 108 images ; logo et bande visibles dans Options (étude, §8).

## 2. Constantes et images

- [x] ✅ 2.1 Lire dans SELECT.EXE les constantes du menu de mode (`ModeSelectConstants`) : positions, tailles, pas, tables des étoiles et de sinus, paramètres des boules, sortie et retour, avec contrôle d'instruction. Validation : contrôles ; un test par constante, et un test avec un octet modifié. **Fait le 2026-12-23** : fichier à part, avec le même contrôle d'instruction que `SelectExeConstants`, parce que d'autres sessions modifient ce dernier.
- [x] ✅ 2.2 Générer les images et sprites du menu : titre, trois lignes, plaque vide, panneau, trois portraits, bande, logo, boule et étoiles, éclair compris s'il n'est pas une couleur unie. Validation : contrôles ; texels comparés au viewer ; écran au repos recomposé à 320×240 et comparé aux positions de l'étude. **Fait le 2026-12-23** : cinq images et 14 sprites ; le panneau, la bande et le logo viennent de l'image `menu-sheet` d'Options. L'éclair est blanc uni : pas d'image. L'écran recomposé avec les fichiers générés est identique aux captures de l'émulateur sur les 41 452 pixels du menu, hors boules, avec Zキャンペーン puis avec オプション choisie.

## 3. Écrans et passages

- [x] ✅ 3.1 Générer `mode_select.uiscreen` : lignes, navigation, portraits, entrée complète et boules. Validation : contrôles ; l'écran se charge avec le code du moteur ; un test compare les positions à celles du jeu à des instants choisis, un autre la durée à 30, 60 et 144 images/s ; scénarios de navigation ; aucune boule visible à la reprise ; taille des fichiers notée. Dépend de 1.1, 2.1, 2.2. **Fait le 2026-12-23** : tests de l'entrée image par image contre les positions du jeu, de la durée à 30, 60 et 144 images/s, de la navigation, et des boules sur deux tours de boucle. `mode_select.uiscreen` fait 182 Ko (1 274 clés pour les sept boules), le XAML 17 Ko.
- [x] ✅ 3.2 Générer la sortie vers Options et `mode_select_return.uiscreen`, et y faire revenir Options. Validation : contrôles ; scénarios « Aller », « Retour » et « Aller et retour répétés ». Dépend de 3.1. **Fait le 2026-12-23** : la ligne オプション ouvre Options après 0,535 s ; Options revient sur `ModeSelectReturn`, ligne オプション. Branche `xcasadio/options-menu-saves` fusionnée à e19b01e avant la tâche.
- [x] ✅ 3.3 Générer `MainMenu.world` (caméra, musique, cinématique de démarrage), y envoyer Start, faire recommencer le titre après son délai, et retirer le lien provisoire vers Options. Mettre à jour `docs/DBZ_LEGENDS_CONVERTER.md`. Validation : contrôles ; un test relit le monde, le son et la cinématique ; un test vérifie que le titre n'ouvre plus Options et qu'un seul écran titre reste après le délai. Dépend de 3.2. **Fait le 2026-12-23** : `MainMenu.world`, `Cutscenes/main-menu-start.cutscene` et deux commandes sur le titre (`Exit`, `Restart`) ; un test passe deux fois le délai du titre et retrouve un seul écran.

## 4. Intégration

- [x] ✅ 4.1 Conversion complète et parcours dans CasaEngine.Launcher : titre, menu, Options, retour, délai du titre. Validation : aucune erreur au journal ; captures du menu comparées à une capture du jeu faite avec la méthode du §8 de l'étude ; `git status` sans fichier généré ; `openspec validate --all`. Dépend de 3.3. **Fait le 2026-12-23** : parcours titre, menu, Options, retour sans erreur ni avertissement au journal ; le titre recommence seul après 21,3 s. Deux défauts vus dans le lanceur et corrigés, avec un test chacun : l'entrée se terminait aussitôt après `change_world` (`design.md`, risques), et une bande noire restait à gauche pendant le glissement. Branche `xcasadio/options-menu-saves` fusionnée à 1bfad0f, puis 5022f78 (documentation). L'éclair n'a pas été capturé dans le lanceur : il est vérifié par les tests seulement.
- [x] ✅ 4.2 Recette de l'auteur dans CasaEngine : entrée, navigation, musique et sa boucle, aller et retour d'Options. Validation : accord de l'auteur noté ici. Dépend de 4.1. **Fait le 2026-12-23** : l'auteur a répondu « menu OK » après l'essai demandé dans le Launcher : entrée animée avec l'éclair blanc, navigation et portraits, musique continue dans Options, plusieurs allers et retours avec Options.
- [ ] 🧪 4.3 Avancer le sous-module CasaEngineMonogame jusqu'à la correction de la première image d'interface d'un nouveau monde, puis retirer du convertisseur l'attente du fondu avant l'entrée. Validation : contrôles ; l'entrée se joue en entier dans CasaEngine.Launcher après `change_world`. **Reste à faire** : le sous-module est à `e0cd0e080`, qui contient la correction, l'attente est retirée et les contrôles passent ; il reste à regarder les captures de l'entrée dans CasaEngine.Launcher.
- [x] ✅ 4.4 Relecture indépendante (agent `general-purpose`, Opus) et corrections. Validation : contrôles. **Fait le 2026-12-23** : rien de grave sur les fichiers du disque. Corrigé : une trajectoire de boules ou un pas de bande inutilisable est refusé avant toute écriture, avec un message ; l'écart des plaques est lu dans SELECT.EXE ; la page du panneau et la place des plaques sont contrôlées ; deux tests trop faibles sont corrigés, et deux ajoutés (répétition d'une direction tenue, Start sans effet).
- [x] ✅ 4.5 Remplacer les quatre paliers de l'éclair par un fondu continu de même durée (décision de l'auteur, « OK audit », 2026-12-23). Validation : contrôles ; test de l'opacité à chaque quart d'image ; captures dans CasaEngine.Launcher. **Fait le 2026-12-23** : dans le lanceur, la lumière moyenne descend de 239 à 37 par pas réguliers en environ 0,13 s, et découvre le menu au repos.
- [x] ✅ 4.6 Retirer de l'écran titre les retards d'une frame venus de l'ordre d'exécution de la console (décision de l'auteur, « OK audit », 2026-12-23). Validation : contrôles ; durées et enchaînement testés. **Fait le 2026-12-23** : vérifiés dans `UpdateTitleScreen @ 0x80021E28` (états 0 à 4) avant d'être retirés : la frame d'initialisation avant les glissements, et la frame entre le dernier clignotement et le fondu de sortie. Preuves dans la décision 8 de `add-casaengine-project-converter`.
- [x] ✅ 4.7 Garder entières les images de l'écran titre et du menu, sauf défaut visible (décision de l'auteur, « OK audit », 2026-12-23). Validation : contrôles ; chaque sprite testé, critère testé avec contrôles négatifs ; captures avant et après regardées. **Fait le 2026-12-23** : 11 sprites du titre regardés ; seul le trait blanc à droite des deux moitiés gauches du copyright reste retiré. Les images du menu étaient déjà entières. Preuves : décision 11 de `add-casaengine-project-converter`, décision 13 de ce changement.

## Points ouverts

- 4.3 : la correction du moteur est là et l'attente du fondu est retirée ; il reste le constat dans le Launcher.
- Q1 à Q6 sont tranchées (`proposal.md`).

## Workflow follow-up

- Manette 2 dans ce menu : vérifiée avec la tâche 6.3 de `add-options-menu-and-saves` (`add-ui-input-for-every-gamepad`, CasaEngine).
- Changements suivants : choix du mode VS et des combattants, choix de la partie de campagne, progression et SPバトル, démonstration du titre.
- `openspec archive add-mode-select-menu` après la tâche 4.3 et la fusion.
