# Tasks

## Règle moteur moderne

Toute décision suit cette règle : le jeu et les features s'implémentent comme dans un moteur de jeu moderne (Unity, Unreal, Godot). On ne recrée pas le fonctionnement de la PSX ; on n'ajoute au moteur aucune exception de feature qui ne soit pas « moderne » ; on ne contourne pas les features du moteur dans la DLL gameplay (décision de l'auteur du 2026-12-22).

Chaque tâche cochée correspond à un commit qui inclut la mise à jour de ce fichier. L'icône donne le statut : ⏳ Todo, 🚧 In progress, 🧪 Needs testing, ✅ Done (case cochée), ⚠️ Blocked (question écrite sous la tâche, arrêt).

**Plan approuvé par l'auteur le 2026-12-23 (« OK vol, menu et sons »), option A pour les 7 questions.** Les tâches 1.1, 1.2, 2.1 à 2.3 et 3.1 à 3.3 n'attendent pas le moteur. ADR réservées : 0007 et 0008.

Commandes :

- `dotnet build custom-tools/DbzLegendsConverter/DbzLegendsConverter.slnx`
- `dotnet build custom-tools/DbzLegendsAnalyser/DbzLegendsAnalyser.slnx`
- `dotnet test` sur `DbzLegendsConverter.Tests`, `PsxFormats.Tests` et, dès la tâche 3.1, `DbzLegendsGame.Tests`

## 1. Preuves et socle

- [ ] ⏳ 1.1 Relire dans Ghidra, en lecture seule, les adresses citées par les specs et pas encore relues le 2026-12-23. Validation : un tableau « adresse, attendu, trouvé » sous cette tâche. Un écart passe la tâche en ⚠️.
- [ ] ⏳ 1.2 Mesurer dans PCSX-Redux, sous le verrou `%TEMP%/pcsx-redux.lock`, ce qui manque. Validation : valeurs notées ici, captures hors de git.
  - Après START, en mode 0 : hauteur, inclinaison, distance et angle à chaque pas, jusqu'au cadrage de combat.
  - Sens de Droite et Gauche à l'écran, pour chacun des deux camps.
  - Vitesses d'un second personnage, le plus lent en avant (numéro 25, 31 par pas).
  - Cadence réelle avec deux auras allumées : images de l'écran par pas de jeu.
- [ ] ⚠️ 1.3 Avancer le sous-module `custom-tools/CasaEngineMonogame` jusqu'à un commit qui contient les changements moteur, puis recontrôler les API du design. Vérifier que le brouillard agit dans la couche `Background` et que la couleur d'un sprite animé peut doubler. Validation : builds et tests passent ; écran titre, arènes et personnages se chargent comme avant.
  - Bloquée par `add-billboard-animated-sprites`, `add-directional-sprite-animations`, `add-sprite-depth-offset`, `add-fog-color-intensity`, `add-runtime-input-rebinding`, `add-input-sequence-recognition`, `add-character-flying-movement` et `add-target-group-camera`. Les plans des deux derniers sont en cours d'écriture.

## 2. Données et images

- [ ] ⏳ 2.1 Compléter `VsExeConstants` : vitesses, coût de l'aura, esquive, charge, limites, positions, caméra, nuages (design, décisions 2, 6 et 10). Validation : tests des valeurs du design pour les personnages 1 et 25, et d'une instruction modifiée.
- [ ] ⏳ 2.2 Convertir les séquences 2 à 6 et 14 à 16 des 36 archives (design, décision 11). Validation : tests des durées en secondes et du nombre d'images ; volume et temps de conversion notés ici.
- [ ] ⏳ 2.3 Lire et écrire l'image des nuages des 8 arènes. Validation : test des tailles, 96×32 ou 88×40 ; empreintes comparées à un décodeur écrit à part.

## 3. Règles du vol, sans affichage

- [ ] ⏳ 3.1 Créer `custom-tools/DbzLegendsGame/` et ses tests, les types de données et la copie de la DLL par le convertisseur (design, décisions 1 et 2). Validation : builds ; le projet généré se charge avec la DLL ; les données se relisent.
- [ ] ⏳ 3.2 Écrire le ki, l'aura, la charge et l'épuisement (specs du même nom). Validation : tests des durées et des coûts à 30, 60 et 144 images par seconde.
- [ ] ⏳ 3.3 Écrire les états et la direction voulue : avancer, reculer, esquiver (design, décisions 3 et 4). Validation : tests contre les trajectoires mesurées du design, à 30, 60 et 144 images par seconde.

## 4. Décor de combat

- [ ] ⚠️ 4.1 Remplacer le cylindre par le panneau qui suit la caméra, et mettre sol et panneau dans la couche `Background` (design, décision 8). Validation : tests de la place, de l'horizon droit, du défilement et de la largeur en 16:9 ; comparaison du plan d'ouverture avant et après.
  - Bloquée par la tâche 1.3.
- [ ] ⚠️ 4.2 Refaire le brouillard des 8 arènes (design, décision 9). Validation : test de l'éclaircissement à 100 et 1000 unités de haut ; écarts de couleur avec les captures du jeu notés ici.
  - Bloquée par la tâche 1.3.
- [ ] ⚠️ 4.3 Ajouter les 80 nuages et leur visibilité (design, décision 10). Validation : tests des places et de la règle ; comparaison avec une capture du jeu.
  - Bloquée par la tâche 1.3.

## 5. Vol dans l'arène

- [ ] ⚠️ 5.1 Écrire le combattant : contrôleur en mode vol, animations, ombre et limites (design, décisions 3, 7 et 11). Validation : tests dans un monde sans affichage, trajectoires et limites comprises.
  - Bloquée par la tâche 1.3.
- [ ] ⚠️ 5.2 Écrire les actions du joueur et les doubles appuis (design, décision 5). Validation : tests des appuis simulés, dont deux appuis trop espacés et l'esquive sans aura.
  - Bloquée par la tâche 1.3.
- [ ] ⚠️ 5.3 Écrire la caméra de combat et le passage après START (design, décision 6). Validation : tests des cinq cadrages mesurés, et de la présence des deux combattants dans l'image pour une grille de positions, en 4:3 et 16:9.
  - Bloquée par les tâches 1.2 et 1.3.
- [ ] ⚠️ 5.4 Écrire le monde d'essai (question 7). Validation : test du monde relu, références résolues ; le projet démarre sur l'écran titre.
  - Bloquée par les tâches 4.1 à 5.3.

## 6. Vérification et fin

- [ ] ⚠️ 6.1 Lancer une conversion complète et essayer le monde dans l'éditeur, puis Play : avancer, reculer, quatre esquives, charge, aura, épuisement, bords. Validation : journal sans erreur, `git status` propre, écarts avec les captures notés ici. La tâche reste 🧪 tant que l'auteur n'a pas essayé le vol.
  - Bloquée par la tâche 5.4.
- [ ] ⏳ 6.2 Mettre à jour `docs/DBZ_LEGENDS_CONVERTER.md`, et enregistrer en ADR la DLL de jeu et le décor qui suit la caméra (skill `adr`). Validation : liens vérifiés, index à jour.
- [ ] ⏳ 6.3 Lancer les builds, tous les tests et `openspec validate --all`, puis faire vérifier le changement par l'agent `verifier`. Validation : sorties et verdict notés ici.
