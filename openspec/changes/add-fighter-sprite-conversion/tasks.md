# Tasks

## Règle moteur moderne

Toute décision suit cette règle : le jeu et les features s'implémentent comme dans un moteur de jeu moderne (Unity, Unreal, Godot). On ne recrée pas le fonctionnement de la PSX ; on n'ajoute au moteur aucune exception de feature qui ne soit pas « moderne » ; on ne contourne pas les features du moteur dans la DLL gameplay (décision de l'auteur du 2026-12-22).

Chaque tâche cochée correspond à un commit qui inclut la mise à jour de ce fichier. L'icône donne le statut : ⏳ Todo, 🚧 In progress, 🧪 Needs testing, ✅ Done (case cochée), ⚠️ Blocked (question écrite sous la tâche, arrêt).

**Plan en attente d'approbation : aucun code avant l'accord de l'auteur** et ses réponses aux questions de `proposal.md`.

Commandes, reprises de `add-battle-arena-conversion` :

- `dotnet build custom-tools/DbzLegendsConverter/DbzLegendsConverter.slnx`
- `dotnet build custom-tools/DbzLegendsAnalyser/DbzLegendsAnalyser.slnx`
- `dotnet test` sur `DbzLegendsConverter.Tests` et `PsxFormats.Tests`

## 1. Preuves et socle

- [ ] ⏳ 1.1 Relire dans Ghidra, en lecture seule, les fonctions et les tables citées par la spec et le design. Chercher aussi un lecteur de l'entrée 13 (0x801019D8). Validation : un tableau « adresse, attendu, trouvé » sous cette tâche. Un écart passe la tâche en ⚠️. Elle demande un serveur ReVa actif et ne bloque pas les tâches 2.
- [ ] ⏳ 1.2 Dans une session PCSX-Redux, quand l'émulateur est libre, capturer un combattant immobile, au sol et en l'air, sous plusieurs angles. Relever la taille à l'écran, les pieds, l'ombre et la durée d'une boucle. Garder les captures hors de git. Validation : valeurs notées ici. Peut se faire pendant la session prévue avant le morceau 3 ; ne bloque que la tâche 4.2.
- [ ] ⚠️ 1.3 Avancer le sous-module `custom-tools/CasaEngineMonogame` jusqu'à un commit qui contient les trois changements moteur, puis recontrôler leurs formats contre le design (décisions 3 à 7). Validation : les deux builds et tous les tests passent ; l'écran titre et les arènes se chargent comme avant.
  - Bloquée par `add-billboard-animated-sprites`, `add-directional-sprite-animations` et `add-sprite-depth-offset`, non archivés. Le troisième attend l'accord de l'auteur (question 4).

## 2. Lecture du disque

- [ ] ⏳ 2.1 Écrire `FighterArchiveLoader` dans `PsxFormats` et décrire le format dans `docs/AT_FILE_FORMAT.md`, indexé dans `docs/README.md` (design, décision 1). Validation : tests sur les 36 fichiers (nombre de séquences, mêmes images dans les 5 vues, empreintes des images d'attente comparées à un décodeur écrit à part) ; tests d'un fichier tronqué et d'une image hors taille ; build de `DbzLegendsAnalyser.slnx`.
- [ ] ⏳ 2.2 Compléter `VsExeConstants` : échelle, ombre, table des vues, table des noms de fichiers, flux d'attente (design, décision 10). Validation : tests des valeurs du design, d'une instruction modifiée et d'un flux modifié.
- [ ] ⏳ 2.3 Ajouter les 36 archives et `CHR_DATA/EFF_AUTO.B` aux entrées obligatoires (`ConverterInputs`), et lire l'image de l'ombre. Validation : tests d'un fichier manquant dans chaque dossier et d'un fichier tronqué (code de sortie, message, rien d'écrit) ; empreinte de l'image de l'ombre.

## 3. Génération

- [ ] ⏳ 3.1 Écrire pour chaque fichier la planche, sa texture et ses sprites (design, décisions 2 et 9). Validation : tests des pixels relus, des origines, de la séparation entre images, et de l'absence de doublon.
- [ ] ⏳ 3.2 Écrire les 360 `.anim2d` (design, décision 3). Validation : tests des durées en secondes, de la boucle et du repère final, relus par le chargeur du moteur.
- [ ] ⚠️ 3.3 Écrire les 72 `.directionalAnim2d` (design, décision 4). Validation : test des 8 directions contre la table 0x80082E24 ; un test place la caméra à 16 angles et compare la vue choisie par le moteur à celle du jeu.
  - Bloquée par la tâche 1.3.
- [ ] ⚠️ 3.4 Écrire l'ombre partagée et les 36 mondes d'aperçu, avec le décalage de profondeur (design, décisions 5 à 8). Validation : tests des mondes relus (références résolues, échelle, mode d'orientation, décalage, ombre au sol) ; un test calcule que les pixels sous l'origine passent devant le sol sur un tour de caméra ; la cinématique passe `CutsceneValidator` ; le projet démarre sur l'écran titre.
  - Bloquée par la tâche 1.3.

## 4. Vérification

- [ ] ⚠️ 4.1 Lancer une conversion complète et ouvrir d'abord le monde de `gkn`, puis les 35 autres, dans l'éditeur, puis Play. Validation : aucune erreur de chargement, un tour complet sans clignotement ni pied coupé, temps de conversion et de chargement notés, `git status` propre. La tâche reste 🧪 tant que l'auteur n'a pas vu les personnages.
  - Bloquée par la tâche 3.4.
- [ ] ⚠️ 4.2 Comparer la taille, les vues, les durées et l'ombre aux captures de la tâche 1.2. Validation : écarts notés ici, dans la limite de la spec.
  - Bloquée par les tâches 1.2 et 4.1.

## 5. Documentation et fin

- [ ] ⏳ 5.1 Mettre à jour `docs/DBZ_LEGENDS_CONVERTER.md` (entrées, sorties, mondes d'aperçu) et enregistrer la décision 11 du design en ADR (skill `adr`). Validation : liens vérifiés, index à jour.
- [ ] ⏳ 5.2 Lancer les deux builds, tous les tests et `openspec validate --all`, puis faire vérifier le changement par l'agent `verifier`. Validation : sorties et verdict notés ici.
