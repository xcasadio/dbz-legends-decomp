# Menu de choix du mode : étude

Étude du 2026-12-23, en lecture seule, pour le changement OpenSpec `add-mode-select-menu`.

- `S` désigne `custom-tools/DbzLegendsAnalyser/DbzLegendsRemaster`, `CE` le moteur CasaEngine (checkout `ce-rebinding`, commit `b2526a6a7`).
- Niveaux de preuve : **CERTAIN** (lu dans le code désassemblé ou son port C#, les octets ou l'image), **PROBABLE** (déduit), **INCONNU**.
- Sans autre mention, les adresses sont dans SELECT.EXE, et les positions sont le coin haut gauche dans l'écran de 320×240.
- Les durées en secondes valent « images / 59,826 », la cadence retenue pour Options ([OPTIONS_AND_SAVE_STUDY.md](OPTIONS_AND_SAVE_STUDY.md), §1.4). Le menu de mode avance d'une image par balayage : **mesuré** (§8).

## Reprise

- **Fait** : étude du menu ; mesures dans l'émulateur (§8) ; inventaire des écrans suivants ; menu généré et approuvé par l'auteur.
- **En cours** : rien.
- **Prochaine étape** : tâche 4.3 de `openspec/changes/add-mode-select-menu`, qui attend une correction de CasaEngine.

## 1. Ordre des écrans

```
SLPS_003.55 → MOVIE.EXE → TITLE.EXE ──Start──→ SELECT.EXE : menu de mode
                             │                    ├ Zキャンペーン → choix de la partie → DEMO.EXE → GAME.EXE
                             │                    ├ VSバトル     → choix du mode VS → choix des combattants → VS.EXE
                             │                    ├ SPバトル     → choix de la partie → SP.EXE   (si débloqué)
                             │                    └ オプション   → Options ──Croix──→ menu de mode
                             └ sans appui → démonstration, puis TITLE.EXE ou MOVIE.EXE
```

| Constat | Preuve | Niveau |
|---|---|---|
| Après Start, l'écran qui apparaît est le menu de mode. | `UpdateTitleScreen @ 0x80021E28` (TITLE.EXE), états 3 à 5, `S/TITLE_EXE/TitleScreenTask.cs:270-310` ; `main @ 0x8003045C` | CERTAIN |
| モードセレクト est le **titre** de cet écran, pas une entrée. `docs/translation.md:26` le compte parmi les « trois entrées » : c'est inexact. | bannière `0x14`, jamais choisie par `RunModeMenu @ 0x800283A0` ; image `USAGI.B` | CERTAIN |
| Sans appui sur Start pendant 401 images, le titre ne va **pas** au menu : il passe à une démonstration, dans TITLE.EXE. Start ou la fin de la démonstration recharge le titre ; plus tard, MOVIE.EXE est relancé. | `DAT_800835b4 = 2`, `S/TITLE_EXE/FrameLoop.cs:95-155` | CERTAIN |
| Avant le menu, SELECT.EXE lit la carte mémoire, sans rien afficher s'il n'y a pas de sauvegarde. | `main @ 0x8003045C`, `RunSaveLoadFlow` | CERTAIN |
| Aucun retour au titre depuis SELECT.EXE : ses trois seuls exécutables sont DEMO, VS et SP. | chaînes `cdrom:` de l'exécutable | CERTAIN |
| Après un combat, le jeu ne revient jamais au menu : VS.EXE part vers DEMO, GAME, TITLE, SP ou ENDING selon le cas. Seul TITLE.EXE lance SELECT.EXE. | `RunExitToExecutableTask @ 0x80031B5C` (VS.EXE), relu dans Ghidra | CERTAIN |

## 2. Entrées et navigation

| Ligne | Va vers | Présence |
|---|---|---|
| Zキャンペーン (campagne Z) | `RunDemoModeScreen @ 0x80030AF8` | toujours |
| VSバトル (combat VS) | `RunVsModeScreen @ 0x80030EF8` | toujours |
| SPバトル (combat SP) | `RunSpModeScreen @ 0x800310A8` | si le bit `0x2` de `0x801FF018` est posé |
| オプション (options) | `RunOptionsScreen @ 0x800315C0` | toujours, en dernier |

- Haut et Bas changent de ligne, en boucle. **Rond** valide. Croix et Start ne font rien. Les manettes 1 et 2 agissent toutes les deux. `RunModeMenu @ 0x800283A0`, `FUN_80026208(4)`. **CERTAIN**.
- Une direction tenue se répète comme dans Options : 0,217 s, puis toutes les 0,084 s. **CERTAIN** en tours de boucle.
- La ligne choisie (`g_ModeMenuCursor @ 0x80055A0C`, 14 références, toutes dans `RunModeMenu`) part de Zキャンペーン et n'est jamais remise à zéro : au retour d'Options, オプション est choisie. **CERTAIN**.
- Ligne choisie à la teinte `0x80` (normale), les autres à `0x40` (moitié). Le portrait de la ligne choisie remplace aussitôt le précédent, sans transition. **CERTAIN**.
- Aucun son de navigation : `PlaySoundEffect @ 0x80025088` n'est appelé que par le test sonore. Aucun délai d'inactivité. **CERTAIN**.

## 3. Images

Toutes viennent de `SUB/USAGI.B`, déjà lu par `UsagiBLoader`. Les positions ont été recalculées en rejouant le code porté, puis comparées à [tasks/SELECT_EXE_RENDERING.md](tasks/SELECT_EXE_RENDERING.md) : identiques. Une capture du jeu montre la même composition (§8). **CERTAIN**.

| Élément | Sprite | Page, u, v | Taille | Palette | Position au repos |
|---|---|---|---|---|---|
| Titre モードセレクト | `0x14` | `0x0A`, 0, 0 | 176×40 | `(0x170,0x1FA)` | 76, 12 |
| Lignes Z, VS, SP, Options | `0x15`–`0x18` | `0x0A`, 0, `0x28` / `0x40` / `0x58` / `0x70` | 144×24 | idem | 24, puis 72, 104, 136, 168 |
| Plaque vide d'une ligne | `0x2B`–`0x36` | `0x0A`, 0, `0xD0` | 144×24 | idem | entrée seulement |
| Panneau de marbre | `0x1D` | `0x0E`, `0x48`, `0x30` | 125×96 | `(0x100,0x1F0)` | 200, 72 |
| Portrait Zキャンペーン | `0x19` | `0x1A`, selon le palier 0 à 8 | 80×48 | `(0,0x1F5 + palier)` | 224, 96 |
| Portrait VSバトル | `0x1A` | `0x1A`, 0, `0x90` | 80×48 | `(0,0x1FD)` | 224, 96 |
| Portrait オプション | `0x1B` ou `0x1C` | `0x1A`, `0x50`, `0x90` | 80×48 | `(0,0x1FE)` | 224, 96 |
| Portrait SPバトル | `0x1B` | `0x1A`, `0xA0`, `0x90` | 80×48 | `(0,0x1FF)` | 224, 96 |
| Bande verticale DRAGON BALL Z | `0x28` | `0x0E`, 9, 0 | 59×240 | `(0x100,0x1F0)` | 40, 0 |
| Logo | `0` | `0x0E`, `0x48`, 7 | 160×40 | `(0x100,0x1F0)` | pivot (159,39) en 319, 231 ; échelle `0xFEE/0x1000` |
| Boule de cristal | 7 sprites | `0x1D`, 0, `0x78` | 71×70 | `(0,500)` | mobile, pivot (35,35) |
| Étoile de boule | 28 sprites | `0x1D`, `0x4B`, `0x7B` à `0xAB` | 9×8 | `(0,500)` | sur sa boule, pivot (4,4) |

- Sans SPバトル, il y a 3 lignes et オプション est à y 136.
- La boule n° i porte i étoiles, à des places fixes (`FUN_80033630`, table `0x80020648`).
- Du dessus vers le dessous : logo, titre, lignes, portraits, panneau, bande, boules, fond noir.
- Le palier du portrait de campagne (`0x801FF002`) est la progression la plus haute des sauvegardes ; il vaut 0 sans sauvegarde.

## 4. Animations

### 4.1 Entrée : 108 images, 1,805 s

`BuildModeMenuScreen @ 0x8002EA8C`, `S/SELECT_EXE/MenuIntro.cs`. **CERTAIN**, mesuré et comparé image par image (§8). Les temps sont donnés depuis le début de l'entrée.

| Temps | Images | Ce qui se passe |
|---|---|---|
| 0 → 0,535 s | 32 | Six bandes verticales entrent, une sur deux par le haut, les autres par le bas, 8 px par image (479 px/s). Elles couvrent l'écran. |
| 0,535 → 1,220 s | 41 | Le titre glisse de x −176 à 76, les lignes de x 320 à 24. Le panneau et le portrait descendent de 168 px jusqu'à leur place en 33 images (0,552 s). |
| 1,220 → 1,671 s | 27 | Le logo arrive en rétrécissant de 4 à 1, suivi de 10 copies décalées d'une image. |
| 1,671 → 1,805 s | 8 | Éclair : blanc plein 2 images, puis gris `0x60`, `0x40`, `0x20`, 2 images chacun. Le menu au repos apparaît d'un coup. |

- De 0,535 à 1,671 s, le mur de bandes défile sans fin, à 59 px toutes les 4 images (882 px/s) : la partie gauche part vers la droite et la partie droite vers la gauche, autour de la bande fixe à x 40.
- Des copies fixes apparaissent dans le sillage : 3 du titre (x 50, 25 et 0), 3 plaques vides par ligne (x 56, 116 et 176), 3 du panneau (y 48, 24 et 0). Elles disparaissent avec l'éclair.
- Le jeu n'efface pas l'écran pendant ces deux phases (bit 0 de `0x80055B80`). **Cela ne se voit pas** : les bandes couvrent tout l'écran à chaque image. Deux rendus, avec et sans effacement, sont identiques aux 5 images comparées (44, 60, 76, 88 et 99). Le sillage visible vient donc seulement des copies ci-dessus.

### 4.2 Au repos

- Sept boules de cristal tournent en ellipse autour du centre de l'écran, espacées de 50°, à 2° par image : un tour en 3,009 s.
- Leur rayon diminue d'un pixel par image (59,8 px/s) de 250 à environ −260, puis repart de 260 ou 312. L'ellipse passe de large à haute, ou l'inverse, à chaque passage par le centre. Le cycle établi du rayon dure 1 146 images (19,156 s).
- À chaque reprise du rayon, toutes les boules sont hors de l'écran (calculé). **CERTAIN** d'après le code.

### 4.3 Validation, Options et retour

| Moment | Images | Effet |
|---|---|---|
| Validation | 0 à environ 33 (0 à 0,55 s) ; Options commence 19 et 36 balayages après l'appui dans les deux relevés | Les boules arrêtent de tourner et s'écartent, 8 px par image, jusqu'à sortir. La durée dépend de leur position. |
| Vers Options | 32 (0,535 s) | `BuildOptionsScreen @ 0x8002B2DC` : le titre monte de 128 px, les lignes partent de 256 px à gauche, le portrait et le panneau de 128 px à droite, pendant que l'écran Options entre. |
| Retour (Croix) | 32 (0,535 s) | `UnwindOptionsScreen @ 0x8002BCBC` : chemin inverse, sans rejouer l'entrée. Les boules repartent du rayon 250. |

**CERTAIN**. Les 32 images d'entrée et de sortie d'Options sont mesurées.

### 4.4 Logo et bande dans Options

`BuildOptionsScreen` ne réinitialise que les sprites 1 à `0x13`. Le logo (sprite 0) garde donc sa place, et la bande est copiée du sprite `0x28` au sprite `0x3B`, puis remise à la sortie (`S/SELECT_EXE/SELECT_EXE_exe.cs:565-600`). Une capture d'Options au repos les montre, le logo en bas à droite et la bande à x 40, derrière les lignes. **CERTAIN**. L'écran Options généré les affiche aussi (`add-options-menu-and-saves`).

## 5. Musique

- Piste 3 du disque, en boucle, déjà générée : `Audio/menu-music.sound` (tâche 3.2 de `add-options-menu-and-saves`). Aucun écran ne la joue encore.
- Elle démarre au chargement de SELECT.EXE, avant l'entrée du menu (`LoadUSAGI_B @ 0x80030908`), et continue sans coupure dans Options et au retour. **CERTAIN**.
- Elle s'arrête quand un autre exécutable est lancé (`StopCdAudio @ 0x80025894`). **CERTAIN**.

## 6. Écrans suivants (inventaire, hors du plan)

| Écran | Contenu | Preuve |
|---|---|---|
| Campagne : choix de la partie | 4 lignes : nouvelle partie et 3 sauvegardes ; sauvegarde absente sautée. Paramètres de lancement à `0x801FF000`. | `RunDemoModeScreen @ 0x80030AF8` |
| VS : choix du mode | 3 lignes : deux joueurs, joueur contre l'IA, IA contre IA. Sans manette 2, la deuxième est présélectionnée. | `RunVsModeScreen @ 0x80030EF8` |
| VS : choix des combattants | 35 portraits de 48×48, 6 places (3 contre 3). Le nombre de personnages dépend du palier `0x801FF002`. Mode écrit à `0x801FF100`, personnages de `0x801FF102` à `0x801FF10C`. | `RunVsTeamSelect @ 0x80031E98`, tables `0x800206A8` et `0x800206CC` |
| SP : choix de la partie | 4 lignes, comme la campagne. Paramètres à `0x801FF008`. | `RunSpModeScreen @ 0x800310A8` |
| Départ vers un autre exécutable | Boules en orbite, environ 30 puis 98 images, puis arrêt de la musique. | `FUN_8002CC04` |

Les listes partagent `RunListSelect @ 0x80033D34` : Rond valide, Croix revient au menu de mode, et une carte mémoire changée relance la lecture. Entrée et sortie en 32 images. **CERTAIN** pour les règles ; ces écrans n'ont pas été recomposés.

## 7. Ce que CasaEngine offre

Tout ce que demande le menu existe déjà. Aucune feature n'est à ajouter au moteur. Un défaut y est à corriger : la première image d'interface d'un nouveau monde reçoit tout le temps écoulé depuis le lancement (tâche 4.3 du changement).

| Besoin | Feature existante | État |
|---|---|---|
| Quitter le titre pour un autre monde | action `change_world` ; le noir du fondu est gardé (`CE/CasaEngine/Framework/UI/MGUI/UIScreenCommandData.cs:73`) | suffisant |
| Ouvrir un écran à l'arrivée dans un monde, sans DLL | `startup_cutscene_asset_id` du `.world` et action `OpenScreen` d'une `.cutscene` | suffisant |
| Musique liée au menu | `SoundEmitterComponent` avec `PlayOnStart` ; elle s'arrête quand on quitte le monde | suffisant |
| Ligne claire et portrait de la ligne choisie | `focus_markers`, plusieurs par élément | suffisant |
| Navigation verticale en boucle | `focus_wrap`, `navigation_directions`, `default_focus` | suffisant |
| Entrée, sortie, boules | `ui_animations` (images clés, répétition), `animate`, `wait_animations`, `fade_screen` | suffisant |
| Retour avec une autre animation et une autre ligne | un écran n'a qu'une `on_open_command` et un `default_focus` : il faut deux écrans | contournable proprement, voir le plan |
| Ligne présente selon la progression | aucune condition dans un écran en données | à traiter avec la progression |
| Manette 2 | `add-ui-input-for-every-gamepad` | tâche 6.3 de `add-options-menu-and-saves` |

## 8. Mesures (2026-12-23)

Méthode du §1.4 de l'étude Options : PCSX-Redux en `-no-ui -dynarec`, copie privée de la configuration et des cartes, script Lua, point de sauvegarde 4 (écran titre). À chaque balayage, le script copie les sprites (`0x800654EC`, pas de 36 octets). Deux relevés. Aucun point de sauvegarde n'a été écrit, et les fichiers de l'émulateur sont identiques avant et après (15 empreintes SHA-256).

| Mesure | Relevé 1 | Relevé 2 |
|---|---|---|
| Entrée du menu, de la première image aux boules | 108 balayages | 108 balayages |
| Menu au repos : balayages sans mouvement, sur 100 | 0 | 0 |
| De l'appui sur Rond à la première image d'Options | 19 balayages (0,318 s) | 36 balayages (0,602 s) |
| Entrée d'Options | 32 balayages | 32 balayages |
| Lecture de la piste 3 demandée avant la première image du menu | 24 balayages (0,40 s) | 24 balayages (0,40 s) |
| De l'appui sur Start à la première image du menu, fondu compris | 1 165 balayages (19,5 s) | 1 164 balayages (19,5 s) |

- **Entrée comparée image par image** : visibilité, position et échelle des 80 premiers sprites, sur les 108 images du relevé 1. Aucun écart avec le code porté rejoué. Les positions et les durées du §4.1 sont donc celles du jeu.
- **Captures** du menu et d'Options au repos : même composition que le §3. Le logo et la bande sont visibles dans Options (§4.4). Au retour, オプション est bien choisie.
- Les 19,5 s avant le menu viennent surtout du chargement du disque dans l'émulateur. Elles sont notées, pas à recréer.
- La partie mesurée n'a pas le bit `0x2` de `0x801FF018` (valeur `1`) et son palier est 0 : trois lignes, comme décrit au §2.

## 9. Ce qui reste INCONNU

- L'instant exact où la musique s'entend : seule la demande de lecture est mesurée.
- Le nom japonais et l'image de chaque ligne des écrans du §6.
