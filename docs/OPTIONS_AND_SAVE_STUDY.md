# Menu Options et sauvegarde : étude

Étude du 2026-12-23, en lecture seule, pour le changement OpenSpec `add-options-menu-and-saves`.

- `S` désigne `custom-tools/DbzLegendsAnalyser/DbzLegendsRemaster`, `CE` le moteur CasaEngine (checkout `ce-anim-writer`, commit `43e516fb8`).
- Niveaux de preuve : **CERTAIN** (lu dans le code désassemblé, les octets ou l'image), **PROBABLE** (déduit), **INCONNU**.
- Sans autre mention, les adresses sont dans SELECT.EXE.

## Reprise

- **Fait** : étude ; images `USAGI.B` lues ; cadence et piste mesurées ; réponses de l'auteur (option A partout, 2026-12-23) reportées dans le changement OpenSpec.
- **En cours** : rien.
- **Prochaine étape** : accord de l'auteur sur les quatre changements CasaEngine du §5, rédigés dans la branche `xcasadio/options-engine-plans` de CasaEngine. Dans ce dépôt, les tâches 2.1 à 2.3 peuvent commencer.
- **À relire dans Ghidra** (serveur indisponible le 2026-12-23) : rien de bloquant. Les mesures de ce jour viennent de l'émulateur, des octets du disque et du code C# déjà porté.

## 1. Le menu Options

### 1.1 Entrée et sortie

| Constat | Preuve | Niveau |
|---|---|---|
| Le menu de mode a 3 entrées, ou 4 quand le bit `0x2` de `0x801FF018` est posé. Options est toujours la dernière. | `RunModeMenu @ 0x800283A0` ; `main @ 0x8003045C`, `S/SELECT_EXE/SELECT_EXE_exe.cs:240-305` | CERTAIN |
| Croix quitte Options et ramène au menu de mode. Rien n'est sauvegardé ni annulé à la sortie : chaque changement est déjà appliqué. | `RunOptionsScreen @ 0x800315C0` (test `0x40`, puis `UnwindOptionsScreen @ 0x8002BCBC`) | CERTAIN |
| La ligne choisie est gardée d'une visite à l'autre. | `g_OptionsCursor @ 0x80055B0C`, jamais remis à zéro dans la fonction | CERTAIN |

### 1.2 Les quatre lignes

Textes lus sur l'image `SUB/USAGI.B` (page `0x0B`, palette `(0x170,0x1FB)`), croisés avec les `u`/`v` écrits par le code. Titre : オプション.

| Ligne | Valeurs | Stockage | Gauche / droite | Rond | Défaut |
|---|---|---|---|---|---|
| 音楽 (musique) | ステレオ, モノラル | u16 `0x801FF01E` : 0 stéréo, sinon mono | bascule | ouvre le test sonore, seulement si le bit `0x4` de `0x801FF018` est posé | stéréo |
| 難易度 (difficulté) | ノーマル, スーパー, ポタラ | u16 `0x801FF01C` : 0, 1, 2 | −1 / +1, en boucle | rien | ノーマル |
| 操作設定 (touches) | 1P, 2P | `0x80055B10`, non sauvegardé | bascule ; 2P seulement si la manette 2 répond | ouvre l'écran des touches du joueur choisi | 1P |
| 設定 | セーブ, ロード | `0x80055B14`, non sauvegardé | bascule | lance la sauvegarde ou le chargement | セーブ |

Preuves : `RunOptionsScreen @ 0x800315C0` ; valeurs par défaut dans `SLPS_003.55`, `FUN_8002165C` (`S/SLPS_003_55/SLPS_003_55_exe.cs:565`). **CERTAIN**.

### 1.3 Navigation

- Haut et bas changent de ligne, en boucle. Les manettes 1 et 2 agissent toutes les deux (`FUN_80026208(3) @ 0x80026208`). **CERTAIN**.
- Une direction agit à l'appui, puis se répète au 14e tour de boucle, puis tous les 5 tours. Rond et Croix n'agissent qu'une fois par appui. **CERTAIN** en tours de boucle.
- Ligne choisie à la teinte `0x80` (normale), les autres à `0x40` (moitié). **CERTAIN**.

### 1.4 Cadence

Un tour de boucle appelle `DrawFrame @ 0x800344A4`, qui finit par un seul `VSync(0)` (`S/SELECT_EXE/FrameStep.cs`). **Mesuré le 2026-12-23** dans PCSX-Redux : un tour par balayage, sans exception, pendant toutes les animations. La cadence est donc celle du balayage, 59,826 images/s. **CERTAIN** pour un tour par balayage. 59,826 Hz est la valeur NTSC de psx-spx, déjà retenue pour l'écran titre ; l'émulateur, lui, compte 564 400 cycles par balayage, soit 60,009 Hz (écart de 0,3 %, non retenu).

| Durée | Balayages | Secondes à 59,826 Hz | Mesure |
|---|---|---|---|
| Entrée de l'écran Options | 32 | 0,535 | deux relevés, 32 et 32 |
| Sortie de l'écran Options | 32 | 0,535 | un relevé |
| Entrée de l'écran des touches | 36 | 0,602 | deux relevés, 36 et 36 |
| Sortie de l'écran des touches | 34 | 0,568 | un relevé |
| Échange de deux touches | 15 + 15 | 0,251 + 0,251 | un relevé |
| Délai avant répétition / intervalle | 13 / 5 | 0,217 / 0,084 | lu dans le code, non mesuré |

L'entrée de l'écran des touches ne dure pas 46 images, comme une première lecture l'avait donné : le compteur avance de 2 pendant 21 tours, puis de 4 (`BuildButtonConfigScreen @ 0x8002C048`).

**Méthode.** Émulateur lancé en `-no-ui -dynarec`, avec une copie privée de la configuration et des cartes. Un script Lua charge le point de sauvegarde 4 (écran titre), puis navigue au pad. À chaque balayage (`GPU::Vsync`), il copie `GsSPRITE_ARRAY_800654ec` ; une durée est le nombre de balayages où les sprites changent. Aucun point de sauvegarde n'a été écrit, et les fichiers de l'émulateur sont identiques avant et après (51 empreintes SHA-256).

### 1.5 Image et animation

- Fond : deux morceaux de `USAGI.B` (pages `0x10` et `0x12`, palette `(0,0x1F0)`), posés à x −160 et +96 depuis le centre, y −120. Lignes et valeurs : page `0x0B`. `BuildOptionsScreen @ 0x8002B2DC`, `S/SELECT_EXE/OptionsScreen.cs:87-470`. **CERTAIN**.
- Entrée : pendant 11 images, le titre et les quatre libellés montent du bas en s'élargissant de 0,9 à 1 ; pendant les 21 suivantes, les valeurs glissent de la gauche de 8 pixels par image, sur 168 pixels. Sortie en 32 images, avec d'autres courbes (`UnwindOptionsScreen @ 0x8002BCBC`). **CERTAIN**.
- Positions finales depuis le centre (160,120) : titre y −88 ; libellés x −88, y −48, −16, 16, 48 ; valeurs y −56, −24, 8, 40. Surbrillance de la difficulté : x −40, 28, 93, largeur 64, 56, 56 (octets `0x80055A50`, `0x80055A60`). **CERTAIN**.
- `USAGI.B` est décrit par une table de 19 entrées, `0x8004F380`, dont 18 sont chargées (`LoadUSAGI_B @ 0x80030908`). Lecteur : `UsagiBLoader`, dans `PsxFormats`, partagé par le viewer et le convertisseur.

### 1.6 Sons

- **Aucun effet sonore** dans Options : `PlaySoundEffect @ 0x80025088` n'a que deux appels, tous deux dans `RunSoundTestMenu` (`0x8002703C`, `0x80027108`). **CERTAIN** (références directes).
- La musique du menu est une piste du CD, index 3 de la table du disque (`FUN_800258F0(10,3)`, appelé par `LoadUSAGI_B`), jouée en boucle. **CERTAIN**. L'index 3 est la piste 3 du disque : l'entrée 3 de la table lue en mémoire (`0x80055CEC + 12`) vaut 17:40, et la piste 3 commence à 17:40:73 d'après le `.cue`. **CERTAIN**.
- Le fichier est celui de `data/tracks/` qui finit par `(1).wav` : ses échantillons sont identiques, à l'octet, à la piste 3 du disque (44,1 kHz, stéréo, 16 bits, 67,2 s). Le fichier sans numéro est la piste 2, et `(n).wav` est la piste n + 2. **CERTAIN**.

## 2. Effets des options dans le jeu

### 2.1 Musique (stéréo ou mono)

- `InitializeCdAudio @ 0x80025658` : stéréo, mélange CD `7F 08 7F 08` et `SsSetStereo` ; mono, `3F 3F 3F 3F` et `SsSetMono`. **CERTAIN**.
- Changer l'option **ne change pas le son tout de suite**. `RunOptionsScreen` n'appelle rien après l'écriture, et `InitializeCdAudio` n'a que trois appelants : `LoadUSAGI_B`, `RunSoundTestScreen`, `InitializeSoundSystem`. L'autre lecteur, `FUN_80025A34`, dépend de `0x80055CE8`, que Ghidra ne voit écrit nulle part dans SELECT.EXE. **PROBABLE**.
- TITLE, DEMO, VS, SP et GAME lisent aussi `0x801FF01E` (balayage des instructions des neuf exécutables). **CERTAIN**.

### 2.2 Difficulté

Lue 8 fois dans VS.EXE, et autant dans TITLE, SP et GAME. Effets lus dans VS.EXE, **CERTAIN** pour les valeurs :

| Effet | ノーマル | スーパー | ポタラ | Preuve |
|---|---|---|---|---|
| Bonus en points de pourcentage au premier tirage de l'IA, sous conditions | +10 | +15 | +20 | `RollAiState1cChance @ 0x80025B10`, `S/VS_EXE/FighterAi.cs:1488` |
| Seuil, en %, d'autres tirages de l'IA | 30 | 40 | 50 | même fonction et `SelectAiFighterCommand @ 0x80023890` |
| Bonus au tirage de `FUN_80025F38`, sous conditions | +25 | +35 | +45 | `S/VS_EXE/FighterCombat.cs:379` |
| `FUN_80025F38` échoue d'office si la jauge de ki est sous `0x10` (cas général) | non | oui | oui | même fonction |
| Décalage d'identifiant par personnage | 0 | 37 | 74 | `InitSlotRecords @ 0x800594B4`, `S/VS_EXE/BattleManager.cs:5055` |

`AddSlotGaugeContribution @ 0x8004E108` lit aussi la difficulté ; son effet n'a pas été étudié. Le sens en jeu du décalage de 37 est **INCONNU**. Le combat est hors périmètre.

### 2.3 Touches

- Deux tables de 14 masques, `0x801FF020` (1P) et `0x801FF03C` (2P). La position dans la table est le bouton physique, la valeur est l'action. Preuve : boucle de `0x80061800` (VS.EXE), `S/VS_EXE/PadInput.cs`. **CERTAIN**.
- 11 boutons sont réglables. Droite, Gauche et Start ne le sont pas. Ordre des lignes : octets `0x8002062C` = `6 7 0 1 2 3 12 13 10 11 8`. Actions : `PadMaskToButtonIndex @ 0x800343A4` et image. **CERTAIN** :

| Bouton (ordre de l'écran) | Action par défaut | Traduction de travail |
|---|---|---|
| Haut | 追尾 | poursuite |
| Bas | 間合 | distance |
| Rond | 近距離攻撃 | attaque de près |
| Carré | 遠距離攻撃 | attaque à distance |
| Triangle | 気溜め | charge du ki |
| Croix | 防御 | garde |
| L1 | PCセレクト(正) | choix du personnage, sens normal |
| L2 | PCセレクト(逆) | choix du personnage, sens inverse |
| R1 | 目標セレクト(正) | choix de la cible, sens normal |
| R2 | 目標セレクト(逆) | choix de la cible, sens inverse |
| Select | 画面切り換え | changement de vue |

- `FUN_80028B38 @ 0x80028B38` : Rond prend une ligne ; le curseur passe alors seul à la ligne suivante, et saute la ligne prise quand on navigue. Rond sur une autre **échange** leurs actions et écrit la table aussitôt. Il n'y a donc jamais de doublon ni d'action perdue. Croix relâche la ligne prise et y ramène le curseur, ou quitte si aucune n'est prise. Pas de « valeurs par défaut ». Seule la manette du joueur réglé agit. **CERTAIN**.

### 2.4 Déblocages (`0x801FF018`)

| Bit | Posé quand | Effet | Preuve |
|---|---|---|---|
| `0x1` | au démarrage | testé seulement dans une copie morte après la sauvegarde (`FUN_80031C8C`) | `SLPS_003.55` `0x800216F4` |
| `0x2` | l'étape 8 du mode histoire est atteinte | mode SP visible au menu | VS.EXE `FUN_80029A98`, écriture `0x80029CC0` |
| `0x4` | l'étape 30 du mode SP est atteinte avec un temps total < 468 000 et un compteur (`0x801FF016`) < 11 | test sonore ouvert | VS.EXE `FUN_8002C504`, écriture `0x8002C92C` |
| `0x8`, `0x10`, `0x20` | en partant vers ENDING.EXE | choix des scènes de fin ; chaque bit est effacé quand sa scène est jouée | VS.EXE `RunExitToExecutableTask @ 0x80031B5C` ; ENDING.EXE `main @ 0x800113A4` |

**CERTAIN** pour les conditions. 468 000 vaut 6 h 30 à 20 unités par seconde : **PROBABLE**. Le sens du compteur `0x801FF016` est **INCONNU**.

### 2.5 Test sonore

`RunSoundTestScreen @ 0x80026420`, 5 lignes : musique du CD (0 à 15), BGM (0 à 18), effets (0 à 21), voix (0 à 1642), sortie. Rond joue, Croix arrête ; on sort par la dernière ligne. **CERTAIN**.

## 3. Sauvegarde et chargement

### 3.1 Contenu utile

| Enregistrement | Contenu | Taille | Écrit par le menu Options |
|---|---|---|---|
| 0 | déblocages, difficulté, stéréo/mono, touches 1P et 2P | 64 octets | toujours |
| 1 à 3 | trois emplacements du mode histoire (`0x801FF200`) | 8 octets chacun | seulement si le fichier n'existait pas |
| 4 à 6 | trois emplacements du mode SP (`0x801FF218`) | 16 octets chacun | idem |

- Preuve : `RunSaveWriteFlow @ 0x800218D4` (états `0xC` et `0xD`). **CERTAIN**.
- Bornes : difficulté 0 à 2, audio 0 ou 1, touches = permutation des 14 masques. Le jeu ne contrôle qu'une somme XOR, pas ces bornes.
- Dans les emplacements : bit 0 « existe », bit 1 « présélectionné » (`S/SELECT_EXE/ModeBranches.cs:63-75`). Le mode SP y ajoute deux entiers et deux u16 restaurés vers `0x801FF00C..0x801FF016` (étape, temps, compteurs). Ces emplacements sont écrits par les écrans de fin de combat, hors périmètre.
- L'en-tête, les icônes et les blocs de la carte mémoire ne sont pas repris.

### 3.2 Quand

- Au démarrage de SELECT.EXE, `main` appelle `RunSaveLoadFlow @ 0x80021618`. Sans fichier : rien n'est affiché. **CERTAIN**.
- Depuis Options, à la demande. Charger ne lit **que** l'enregistrement 0. **CERTAIN**.
- À l'entrée des modes histoire et SP, `LoadSaveRecords @ 0x800213B8` lit les emplacements. **CERTAIN**.

### 3.3 Messages

`ShowCardMessage @ 0x80027A58`, texte blanc sur l'écran figé et assombri. Textes lus sur la page `0x1F`. **CERTAIN**.

| N° | Texte | Cas |
|---|---|---|
| 5 | セーブ中 | sauvegarde lancée, montré au moins 30 balayages (0,50 s) avant l'écriture |
| 1 | ロード中 | chargement lancé, 14 balayages (0,23 s) |
| 2 | カードがありません, 中止=×ボタン | carte absente |
| 3 | DBZ用のファイルがありません, 中止=×ボタン | pas de fichier, **ou** enregistrement illisible |
| 6 | フォーマットされてません… フォーマットしますか？ はい=○ いいえ=× | carte non formatée |
| 7 | フォーマットに失敗しました | échec du formatage |
| 8 | 空き容量が足りません | plus de place |
| 9 | セーブに失敗しました | échec d'écriture |
| 4 | ロードに失敗しました | **jamais affiché** : aucun des 11 appels ne passe 4 |
| 10 | アクセス中 | **jamais affiché** |

Aucune confirmation avant d'écraser, aucun message de réussite. **CERTAIN** (tous les états de `RunSaveWriteFlow`).

## 4. Ce que CasaEngine offre

| Besoin | État | Preuve (`CE`) |
|---|---|---|
| Écran 320×240 en données, focus, boucle verticale, curseur de ligne, annulation | suffit | `docs/engine/data-driven-screens.md` (`focus_wrap`, `focus_markers`, `cancel_command`) |
| Entrées, glissements, échelles, fondus en secondes | suffit | actions `animate`, `wait_animations`, `play_animation` ; spec `ui-screen-animations` |
| Répétition d'une direction (délai, intervalle) | suffit | `CasaEngine/Framework/Input/ButtonsMapping.cs:14-20` |
| Musique en boucle | suffit | `docs/engine/audio-system.md` §3 (`is_looped`, `is_streaming`) |
| Fichiers de sauvegarde : emplacements, contrôle d'intégrité, version, erreurs typées | suffit, en code C# seulement | `CasaEngine/Framework/SaveGames/SaveGameService.cs` |
| Réglages du joueur déclarés et gardés | **manque** | aucun type de ce genre dans le code ; `docs/engine/audio-system-design-notes.md` : « Today the bus settings are not saved » |
| Lier une ligne d'écran à un réglage, sauver ou charger depuis un écran, réagir au résultat | **manque** | les 10 actions de `UIScreenCommandData.cs:56-65` ; spec `ui-screen-commands`, « Exécution ordonnée sans condition » |
| Modèle de vue sur un écran en données | **manque** ; il faut une sous-classe de `XamlUIScreenBase` dans la DLL, qui perd les champs de données | ADR-0038, ADR-0078 ; `CasaEngine/Framework/UI/DataDrivenScreen.cs:48` (`sealed`) |
| Changer une touche en jeu et la garder, par joueur | **manque** | `CasaEngine/Framework/Input/InputMapping.cs` : lu depuis l'asset, sans couche joueur ni écriture à l'exécution |
| Sortie mono | **manque** | aucun réglage ni effet dans `CasaEngine/Framework/Audio` |

## 5. Changements CasaEngine proposés

Rédigés le 2026-12-23 dans la branche `xcasadio/options-engine-plans` de CasaEngine ; l'auteur les a approuvés le même jour. Un cinquième, `add-ui-input-for-every-gamepad`, laisse les manettes 1 et 2 piloter les menus (Q12 de `proposal.md`).

| Identifiant | Résumé |
|---|---|
| `add-user-settings` | Réglages du joueur déclarés par le projet (nom, type, valeurs permises, défaut), lus au démarrage, modifiables, enregistrés à part des parties, avec résultat typé (réussi, absent, corrompu, erreur disque). |
| `add-ui-screen-settings-binding` | Dans un `.uiscreen` : sélecteur lié à un réglage, ligne active selon une condition déclarée (manette présente, réglage), actions « enregistrer » et « recharger » avec une commande par résultat ; dernière ligne choisie gardée pendant la session (`default_focus` est fixe). |
| `add-runtime-input-rebinding` | Couche de touches du joueur au-dessus d'un `.buttonsMapping`, par joueur, avec échange de deux affectations, retour aux défauts et enregistrement par `add-user-settings`. |
| `add-audio-mono-output` | Réglage du mixeur qui replie la sortie en mono, sans changer le niveau perçu. |

## 6. Noms proposés pour Ghidra

Rien n'a été modifié dans Ghidra. Propositions pour SELECT.EXE : `FUN_80031C8C` → `RunOptionsSaveOrLoad`, `FUN_800276D8` → `RunCardOperation`, `FUN_80028B38` → `RunButtonConfigMenu`, `FUN_80026208` → `ReadPadWithDebounce`, `DAT_80055B10` → `g_OptionsPadIndex`, `DAT_80055B14` → `g_OptionsSaveOrLoad`, `DAT_801FF01C` → `g_Difficulty` (nom déjà pris dans VS.EXE), `DAT_801FF01E` → `g_AudioMono`.

## 7. Ce qui reste INCONNU

- Le sens en jeu du décalage de 37 par difficulté, l'effet de la difficulté dans `AddSlotGaugeContribution`, et le compteur `0x801FF016`.
- L'usage des textes 効果音, パット表示, ある et ない, présents sur l'image et absents des quatre lignes.
