# Tasks

## Règle moteur moderne

Toute décision suit cette règle : le jeu et les features s'implémentent comme dans un moteur de jeu moderne (Unity, Unreal, Godot). On ne recrée pas le fonctionnement de la PSX ; on n'ajoute au moteur aucune exception de feature qui ne soit pas « moderne » ; on ne contourne pas les features du moteur dans la DLL gameplay (décision de l'auteur du 2026-12-22).

Chaque tâche cochée correspond à un commit qui inclut la mise à jour de ce fichier. Message en anglais, `type(area): summary`. L'icône donne le statut : ⏳ Todo, 🚧 In progress, 🧪 Needs testing, ✅ Done (case cochée), ⚠️ Blocked (question écrite sous la tâche, arrêt). Branche : `xcasadio/battle-sound-plan`.

**Plan approuvé par l'auteur le 2026-12-23**, avec les options recommandées pour ses trois questions.

Commandes :

- `dotnet build custom-tools/DbzLegendsConverter/DbzLegendsConverter.slnx`
- `dotnet build custom-tools/DbzLegendsAnalyser/DbzLegendsAnalyser.slnx`
- `dotnet test` sur `DbzLegendsConverter.Tests` et `PsxFormats.Tests`

Aucun fichier audio du jeu n'entre dans Git : les tests utilisent des banques fabriquées, et ceux qui lisent le disque le trouvent par `DBZ_LEGENDS_DATA` ou `data/`, comme les tests existants.

## 1. Preuves et socle

- [x] ✅ 1.1 Relire dans Ghidra, en lecture seule, les trois instructions encore à situer (hauteur des répliques, volume des bruitages, volume de musique), et l'effet des contrôles 98/99 de valeurs 15 et 16.
  - Fait (2026-12-23) : le tableau du design est complet. Les contrôles 15 et 16 sont sans effet : `ContDataEntry` 0x8007003C sort avant de les appliquer (0x8007010C à 0x80070144). Les quatre états sauvegardés le confirment : la réverbération reste celle de l'initialisation (type 2, profondeur 5) alors que la séquence 8 demande 30.
  - Trouvé en plus dans ces états : les registres sonores donnent la hauteur, le volume et l'enveloppe de chaque voix. Ils servent de référence aux tests.
  - Validation : le tableau du design est complet, et chaque valeur a une seule adresse. Commit : `docs(openspec): …`.
- [x] ✅ 1.2 Ajouter les valeurs du son à `VsExeConstants`, avec le contrôle des instructions.
  - Fait (2026-12-23) dans un fichier à part, `BattleSoundConstants.cs` : d'autres sessions modifient `VsExeConstants.cs`.
  - Validation : build du convertisseur ; `DbzLegendsConverter.Tests` avec le vrai `VS.EXE` et avec une instruction modifiée. Commit : `feat(converter): …`.

## 2. Lecteurs dans PsxFormats

- [x] ✅ 2.1 `VabLoader` : en-tête, programmes, tons, tailles, positions des échantillons.
  - Relevé en plus : le ton de six répliques (902 à 907) désigne un échantillon absent de leur banque. Le jeu ignore ce ton ; la lecture l'accepte.
  - Validation : build de l'analyseur ; `PsxFormats.Tests` sur une banque fabriquée, une banque tronquée, puis les nombres de banques et de tons des cinq fichiers du disque. Commit : `feat(psxformats): …`.
- [x] ✅ 2.2 `AdpcmDecoder` : décodage, fin et début de boucle.
  - Les arrondis suivent `PsxSpu` du moteur, contrôlé par des captures de console (ADR-0084 du moteur).
  - Validation : build ; `PsxFormats.Tests` sur les cinq filtres, une boucle, une fin anticipée ; sur le disque, moins de 10 points saturés dans `ABTL.B`, `ATB.B` et `CHSE.B`. Commit : `feat(psxformats): …`.
- [x] ✅ 2.3 `SeqLoader` : événements, tempo, points de boucle.
  - Validation : build ; `PsxFormats.Tests` sur une séquence fabriquée et sur les 19 du disque, comparées aux durées et aux débuts de boucle de l'étude. Commit : `feat(psxformats): …`.

## 3. Bruitages et voix

- [x] ✅ 3.1 Calculer la fréquence, appliquer l'enveloppe, placer la boucle, doubler les fréquences sous 8000 Hz.
  - Deux précisions : un son sous 8000 Hz est doublé autant de fois qu'il faut (3898 Hz devient 15592 Hz). 59 boucles commencent par un filtre ADPCM : leur premier tour diffère des suivants, donc le fichier répète un tour suivant, comme la console.
  - Validation : build ; tests sur la fréquence de sons connus (11025 Hz pour le premier ton d'`ATB.B`, 11671 Hz pour le quatrième), le bruitage 11 qui s'éteint, et une boucle avec attaque. Commit : `feat(converter): …`.
- [x] ✅ 3.2 Écrire les `.wav` et les `.sound` d'`ABTL.B`, `ATB.B` et `CHSE.B`, avec le partage des fichiers identiques. Rendre ces fichiers obligatoires dans `ConverterInputs`.
  - Validation : build ; tests : 506 assets, 351 fichiers, volumes et bus attendus, relecture par le moteur ; message clair si un fichier manque. Commit : `feat(converter): …`.
- [x] ✅ 3.3 Écrire les 1643 répliques de `CR.B`, dont les 7 plus longues.
  - Validation : build ; tests sur le nombre, la fréquence et les répliques 1161, 1279 et 1642. Commit : `feat(converter): …`.

## 4. Musique

- [x] ✅ 4.1 Écrire le séquenceur et le rendu hors temps réel avec `PsxSpu`.
  - Contrôle avec le jeu : les volumes gauche et droit calculés pour deux notes de la séquence 8 sont exactement ceux des registres sonores des états sauvegardés.
  - Validation : build ; tests sur une séquence et une banque fabriquées : hauteur, durée, position, boucle, absence de saturation. Commit : `feat(converter): …`.
- [x] ✅ 4.2 Rendre les 19 séquences et écrire leurs assets en flux, avec leur début de boucle.
  - Le raccord est exact par construction : un tour dure un nombre entier de points. Une musique sans boucle s'arrête quand le son passe sous 8 sur 32768 ; l'arrondi de la réverbération laisse un reste de 2 qui ne s'éteint jamais.
  - Validation : build ; tests : 19 assets, durées de l'étude à 1 % près, niveau continu au raccord de la boucle, deux conversions identiques. Commit : `feat(converter): …`.
- [x] ✅ 4.3 Comparer à l'émulateur, quand il est libre : durée d'une boucle de la séquence 8, et capture de quelques secondes de musique et de bruitages. Aucune capture dans Git.
  - Mesure (2026-12-23) : deux captures de PCSX-Redux depuis l'état 5, avec l'interpolation gaussienne de la console.
  - Durée : la musique du jeu va 0,17 % plus lentement que le fichier, soit 56,20 s pour une boucle au lieu de 56,10 s. La mesure vient du décalage sur 33 s de musique : une super attaque relance la séquence avant la fin de chaque boucle.
  - Volume et timbre de la musique (fichier moins jeu) : 0,1 à 0,4 dB jusqu'à 3150 Hz, 0,5 dB jusqu'à 5000 Hz, 1,1 dB jusqu'à 8000 Hz, 1,6 dB au plus au-delà. Le fichier est à peine plus brillant.
  - Bruitages et voix : le volume est le bon dans les graves (0,50 pour 0,50 attendu ; 0,45 pour 0,44). Les aigus sont plus clairs que dans le jeu : pour un son à 11025 Hz, la console baisse 2500 Hz de 3 dB, 3500 Hz de 5 dB et 4750 Hz de 10 dB. **L'écart est audible.** Question 4 de la proposition.
  - Validation : écart de durée et de volume noté sous cette tâche ; au-delà de 1 % de durée, ⚠️ et question à l'auteur. Commit : `docs(openspec): …`.

## 5. Documentation

- [x] ✅ 5.1 Mettre à jour `docs/DBZ_LEGENDS_CONVERTER.md` : entrées, dossiers, noms, écoute dans l'éditeur, limite des boucles.
  - Validation : relecture ; chaque chemin cité existe dans un projet généré. Commit : `docs(converter): …`.
- [x] ✅ 5.2 Écrire l'ADR « Battle music is rendered to audio files at conversion time », avec le skill `adr` et le prochain numéro libre sur toutes les branches.
  - Validation : ADR indexé dans `docs/decisions/README.md`. Commit : `docs(decisions): …`.

## 6. Contrôles finaux

- [x] ✅ 6.1 Convertir le vrai disque dans un dossier ignoré, ouvrir le projet dans l'éditeur, et relever la taille totale et le temps d'ouverture. Vérifier que le projet démarre toujours sur l'écran titre.
  - Fait (2026-12-23) : conversion en 51 s, 334 Mo, 4276 entrées au catalogue, deux conversions identiques pour `Sounds/`. L'éditeur s'ouvre en 9 à 10 s avec les sons et en 11 à 13 s sans : pas de ralentissement mesurable. Il affiche la forme d'onde de la séquence 8 et de la réplique 1161. Le lanceur démarre sur l'écran titre. Tests : 298 pour le convertisseur, 63 pour `PsxFormats`, tous réussis. `DbzLegendsAnalyser.slnx` ne se construit pas en entier dans ce worktree : `DbzLegendsRemaster` copie des fichiers de `data/`, absents ici ; `PsxFormats` et ses tests se construisent.
  - Validation : builds, tests, `openspec validate --all` ; aucun fichier de jeu dans `git status`. Commit : `docs(openspec): …`.
- [x] ✅ 6.2 Écoute par l'auteur dans l'éditeur : bruitages 1, 11 et 18, deux voix de coups, un son de super attaque en boucle, les répliques 0 et 1161, les musiques 2, 8 et 16.
  - À ouvrir dans `projects/DbzLegends/DbzLegends.json`, dossier `Sounds/` : `Cues/battle-cue-01`, `Cues/battle-cue-11` (s'éteint seul), `Cues/battle-cue-18` (boucle), `FighterVoices/fighter-bank-01-tone-1`, `FighterVoices/fighter-bank-29-tone-7`, `SuperAttacks/scene-05-tone-1` (boucle à 8,0 s), `VoiceClips/voice-clip-0000`, `VoiceClips/voice-clip-1161` (49,6 s), `Music/sequence-02`, `Music/sequence-08` (boucle à 1 min 52), `Music/sequence-16`.
  - Fait (2026-12-23) : l'auteur a répondu « sons OK » après avoir ouvert les fichiers `.wav`. Cette écoute ne couvre pas les boucles des bruitages : voir 6.3.
  - Validation : accord de l'auteur. Commit : `docs(openspec): …`.
- [ ] ⚠️ 6.3 Faire écouter à l'auteur les boucles des bruitages, dans l'éditeur : `Cues/battle-cue-18` et `SuperAttacks/scene-05-tone-1`.
  - Écoute validée : l'auteur a répondu « boucle OK, musiques OK » le 2026-12-23.
  - Bloquée : il ne reste que l'archivage du changement CasaEngine `add-resident-sound-loop-start`, puis l'avancée du sous-module sur le commit qui le contient.
  - Moteur : le changement CasaEngine `add-resident-sound-loop-start` est fait, mais ni archivé, ni poussé. Le sous-module pointe sur son commit local `e823e3449` (branche `xcasadio/sound-loop-start-plan`) : un clone neuf ne le trouvera pas avant qu'il soit poussé. Après l'archivage, avancer le sous-module sur le commit fusionné.
  - Valeurs (2026-12-23) : le projet reconverti a 91 sons courts en boucle, 4 dans `Cues` et 87 dans `SuperAttacks`. Les 91 `loop_start_sample` sont justes, recalculés depuis les drapeaux de boucle des échantillons du disque. `battle-cue-18` : 112 (tour de 0,417 s). `scene-05-tone-1` : 88480 (attaque de 8,03 s, tour de 2,316 s). `battle-cue-11` boucle sur le disque mais s'éteint seul : il est joué une fois.
  - Raccord, mesuré avec le mixeur logiciel du moteur sur au moins trois reprises : même signal que la boucle écrite à la main, à 4·10⁻⁶ du pic près, pour les 91 sons. Aucun trou ; le pas entre deux échantillons à la reprise reste sous le plus grand pas du reste de la boucle (0,006 contre 0,049 pour `battle-cue-18`, 0,016 contre 0,177 pour `scene-05-tone-1`). Contrôle négatif : avec une reprise au début du fichier, l'écart monte à 0,42 et 0,81.
  - Écart connu du moteur, à la première entrée dans la boucle seulement : un échantillon ou deux sont interpolés avec la fin de la boucle, au plus 4 % du pic (0,3 % pour `battle-cue-18`, rien pour `scene-05-tone-1`).
  - Écoute : depuis la racine de ce worktree, une commande par son, puis **Play** et **Stop** dans l'onglet du son :
    - `custom-tools/CasaEngineMonogame/CasaEngine.Editor/bin/Debug/net9.0-windows/CasaEngine.Editor.exe --project "$PWD/projects/DbzLegends/DbzLegends.json" --open-asset Sounds/Cues/battle-cue-18.sound`
    - la même, avec `--open-asset Sounds/SuperAttacks/scene-05-tone-1.sound`.
  - Validation : la boucle reprend après l'attaque, sans coupure audible ; accord de l'auteur. Commit : `docs(openspec): …`.
- [x] ✅ 6.4 Relecture indépendante, puis correction de ce qui est confirmé.
  - Fait (2026-12-23) : deux défauts importants, confirmés puis corrigés.
  - Musique : quand les 17 voix étaient prises, une note qui démarrait pouvait perdre sa voix au profit d'une autre note du même instant. Le jeu compte une note neuve comme la plus forte (0x80067AE8, lu par 0x80067320) ; le rendu fait maintenant de même. Les musiques 2, 3, 5, 8, 9, 10, 13 et 15 changent, avec la même durée. La capture de la tâche 4.3 couvre le début de la musique 8, avant la première note perdue (37,8 s) : elle donne les mêmes écarts qu'avant et ne contrôle pas cette correction.
  - Refus : un fichier de sons abîmé pouvait arrêter le convertisseur après l'écriture d'une partie du projet. Les blocs sont maintenant contrôlés à la lecture et la musique est rendue avant la première écriture. Le message nomme le fichier et la banque ou la séquence.
  - Tests ajoutés ou resserrés : voix toutes prises (échoue sans la correction), fichiers abîmés, fréquence des voix de coups dans le projet, volume de la musique, fin des musiques sans boucle, numéro de chaque séquence.
  - Validation : 305 tests du convertisseur et 63 de `PsxFormats`, réussis. Commit : `fix(converter): …`.
- [x] ✅ 6.5 Réécoute par l'auteur des musiques changées par la tâche 6.4 : `Music/sequence-08` (après 37 s), `Music/sequence-02` et `Music/sequence-15`, la plus changée.
  - Son accord « sons OK » du 2026-12-23 portait sur les fichiers d'avant la correction.
  - Fait (2026-12-23) : musiques 15, 8 et 2 réécoutées après la correction ; l'auteur a répondu « boucle OK, musiques OK ».
  - Validation : accord de l'auteur. Commit : `docs(openspec): …`.
