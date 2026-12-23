# Proposal

## Règle moteur moderne

Toute décision suit cette règle : le jeu et les features s'implémentent comme dans un moteur de jeu moderne (Unity, Unreal, Godot). On ne recrée pas le fonctionnement de la PSX ; on n'ajoute au moteur aucune exception de feature qui ne soit pas « moderne » ; on ne contourne pas les features du moteur dans la DLL gameplay (décision de l'auteur du 2026-12-22).

## Décisions de l'auteur (2026-12-23)

L'auteur a répondu « OK partout » : l'option A est retenue pour les dix questions.

| N° | Sujet | Décision |
|---|---|---|
| Q1 | Ligne 設定 | Elle reste. セーブ écrit, ロード revient à ce qui est enregistré, et les réglages sont relus au démarrage. |
| Q2 | Déblocages et progression | Séparés des réglages. Ils iront dans une sauvegarde de partie, avec un autre changement. ロード ne rend donc plus les déblocages. |
| Q3 | Logique des réglages | Dans CasaEngine, par des features génériques. Le projet généré reste sans DLL de jeu. |
| Q4 | Écran des touches | La manette seulement : les 11 boutons du jeu, l'échange, et une ligne « valeurs par défaut » ajoutée. Le clavier reste fixe. |
| Q5 | モノラル | Passe vraiment le son en mono, tout de suite, par un réglage du mixeur du moteur. |
| Q6 | Test sonore | Dans un changement à part. D'ici là, Rond sur 音楽 ne fait rien. |
| Q7 | Messages | セーブ中 (0,5 s), ロード中 (0,25 s), pas de fichier, échec de sauvegarde, échec de chargement (ロードに失敗しました). Ni confirmation avant d'écraser, ni message de réussite. |
| Q8 | Langue | Les images japonaises du jeu. |
| Q9 | Accès provisoire | La sortie de l'écran titre ouvre Options, et Croix ramène au titre, jusqu'au changement du menu de mode. |
| Q10 | Mesures | Faites dans PCSX-Redux (étude, §1.4 et §1.6). |

## Questions pour l'auteur

**Q11. Quel texte pour la ligne « valeurs par défaut » de l'écran des touches ?**
Le jeu n'a ni la ligne, ni une image pour elle. Cela ne bloque que la tâche 5.2.
- A (recommandée) : 初期設定, le terme courant en japonais, écrit avec une police libre qui a les caractères japonais, dans le style des autres lignes. La police est à valider par l'auteur, avec sa licence.
- B : une image dessinée par l'auteur.

**Q12. La manette 2 dans les menus.**
Dans le jeu, les deux manettes pilotent Options, et l'écran des touches de 2P se pilote à la manette 2. CasaEngine ne lit que la première manette pour l'interface, et le refuse au chargement sinon.
- A (recommandée) : un cinquième changement moteur, petit, qui laisse l'interface lire plusieurs manettes. L'écran se fait d'abord avec la manette 1, et la manette 2 s'ajoute ensuite.
- B : la manette 1 seule pilote les menus.

## Why

Le projet CasaEngine généré n'a aujourd'hui que l'écran titre. Le menu Options est l'écran suivant le plus simple à isoler, et il apporte deux bases dont le reste du jeu a besoin : des réglages que le joueur retrouve, et des touches qu'il choisit.

## What Changes

**Périmètre**
- Le convertisseur génère l'écran Options : quatre lignes, images japonaises, animations d'entrée et de sortie, musique en boucle.
- Le convertisseur génère l'écran de réglage des touches, pour les joueurs 1 et 2, avec une ligne « valeurs par défaut » que le jeu n'a pas.
- Le projet déclare ses réglages (son, difficulté, touches) avec les valeurs par défaut du jeu. Le joueur peut les enregistrer et les recharger ; ils sont relus au démarrage.
- Les messages de sauvegarde et de chargement reprennent les images du jeu.
- Le lecteur de `SUB/USAGI.B` passe du viewer à `PsxFormats`, sans être copié.

**Hors périmètre**
- Les autres écrans du menu principal, sauf un lien provisoire pour entrer dans Options (Q9).
- Le combat : la difficulté et les touches sont enregistrées et lisibles, mais rien ne les lit encore.
- La progression des modes histoire et SP (Q2) et le test sonore (Q6).
- La carte mémoire PSX : ni son format, ni ses blocs, ni son formatage, ni l'import de fichiers existants.

**Faits et hypothèses**
- Les faits sont dans [`docs/OPTIONS_AND_SAVE_STUDY.md`](../../../docs/OPTIONS_AND_SAVE_STUDY.md), avec preuve et niveau.
- La cadence des écrans et la piste de musique sont mesurées (tâche 1.2). Aucune hypothèse ne reste pour ce changement.

## Capabilities

### New Capabilities

- `options-menu` : l'écran Options et l'écran des touches générés dans le projet CasaEngine.
- `player-settings-save` : les réglages du joueur, leurs défauts, leur enregistrement et leur chargement.

### Modified Capabilities

Aucune.

## Impact

- **Convertisseur** : `custom-tools/DbzLegendsConverter` et ses tests, `docs/DBZ_LEGENDS_CONVERTER.md`.
- **Lecteurs** : `custom-tools/DbzLegendsAnalyser/PsxFormats` et le viewer `USAGI_B_View.cs`.
- **Entrées du convertisseur** : `SELECT.EXE`, `SLPS_003.55`, `SUB/USAGI.B` et une piste de `tracks/` s'ajoutent. Rien de `data/` n'est commité ; le projet généré reste ignoré par git.
- **Dépendance dans ce dépôt** : tâche 4.3 de `add-casaengine-project-converter` (écran titre animé).
- **Dépendances CasaEngine** : `add-ui-animation-document-writer` (archivé), et quatre changements **rédigés, en attente de l'accord de l'auteur** (branche `xcasadio/options-engine-plans` de CasaEngine). La tâche qui en dépend reste ⚠️ jusqu'à leur archivage.

| Changement CasaEngine | Résumé |
|---|---|
| `add-user-settings` | Réglages du joueur déclarés par le projet, avec défaut et valeurs permises, enregistrés à part des parties. |
| `add-ui-screen-settings-binding` | Sélecteur lié à un réglage, options et commandes sous condition (manette branchée), actions « enregistrer » et « recharger » avec une commande par résultat ; dernière ligne choisie retrouvée pendant la session. |
| `add-runtime-input-rebinding` | Touches du joueur au-dessus d'un `.buttonsMapping`, par joueur, avec échange et retour aux défauts ; écran de touches décrit en données. |
| `add-audio-mono-output` | Repli de la sortie audio en mono, par un réglage du mixeur. |
