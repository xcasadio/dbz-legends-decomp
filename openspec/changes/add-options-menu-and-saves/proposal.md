# Proposal

## Règle moteur moderne

Toute décision suit cette règle : le jeu et les features s'implémentent comme dans un moteur de jeu moderne (Unity, Unreal, Godot). On ne recrée pas le fonctionnement de la PSX ; on n'ajoute au moteur aucune exception de feature qui ne soit pas « moderne » ; on ne contourne pas les features du moteur dans la DLL gameplay (décision de l'auteur du 2026-12-22).

## Questions pour l'auteur

Les réponses changent le travail. Les tâches concernées sont ⚠️ jusque-là. La proposition est écrite avec les réponses recommandées.

**Q1. La ligne 設定 (セーブ / ロード) reste-t-elle, ou les réglages s'enregistrent-ils tout seuls ?**
Dans le jeu, quitter Options garde les changements jusqu'à l'arrêt, et seul セーブ les écrit.
- A (recommandée) : garder la ligne. セーブ écrit, ロード revient à ce qui est enregistré, et les réglages sont relus au démarrage. C'est le comportement du jeu, et un « appliquer / annuler » courant.
- B : enregistrer à chaque changement et retirer la ligne. Plus simple pour le joueur, mais l'écran n'est plus celui du jeu.

**Q2. Où vont les déblocages et la progression ?**
Le jeu range dans un même fichier les options, deux déblocages (mode SP, test sonore) et six emplacements de progression (histoire et SP).
- A (recommandée) : deux données séparées. Les réglages dans un fichier de réglages ; les déblocages et les six emplacements dans une sauvegarde de partie, traitée par un autre changement avec les modes histoire et SP. Conséquence : ロード ne rend plus les déblocages.
- B : tout dans un seul fichier, comme le jeu.

**Q3. Où vit la logique des réglages ?**
- A (recommandée) : dans CasaEngine, par des features génériques (réglages déclarés, lien avec un écran). Le projet généré reste sans DLL. Il faut quatre changements moteur, cités dans « Impact ».
- B : dans une DLL de jeu, avec un modèle de vue. Moins de travail dans le moteur, mais l'écran perd les champs de données (`ui_commands`, `focus_wrap`…), réservés aux écrans sans code.

**Q4. Que règle l'écran des touches ?**
Le jeu échange les actions de 11 boutons de manette, pour 1P et 2P.
- A (recommandée) : la manette seulement, avec les 11 mêmes boutons et l'échange, plus une ligne « valeurs par défaut », que le jeu n'a pas. Les touches du clavier restent fixes.
- B : la manette et le clavier. Il faut alors dessiner un écran que le jeu n'a pas.
- C : comme A, sans la ligne ajoutée.

**Q5. Le choix モノラル doit-il vraiment passer le son en mono ?**
- A (recommandée) : oui, tout de suite, avec un réglage de mixeur ajouté au moteur. Dans le jeu, le changement ne s'entend probablement qu'au chargement suivant.
- B : garder la ligne sans effet pour l'instant.

**Q6. Le test sonore entre-t-il dans ce changement ?**
Il s'ouvre par Rond sur 音楽, une fois débloqué par le mode SP.
- A (recommandée) : non, un changement à part. Il demande la conversion de tous les sons, et son déblocage vient du mode SP. D'ici là, Rond n'y fait rien, comme dans le jeu avant le déblocage.
- B : oui.

**Q7. Quels messages garder pour la sauvegarde ?**
- A (recommandée) : セーブ中 (0,5 s) et ロード中 (0,25 s), pas de fichier, échec de sauvegarde, et échec de chargement (ロードに失敗しました). Ce dernier texte est dans les images du jeu mais n'est jamais affiché : le jeu dit « pas de fichier » quand les données sont illisibles. Les messages de carte absente, non formatée ou pleine disparaissent. Pas de confirmation ni de message de réussite, comme dans le jeu.
- B : comme A, avec une confirmation avant d'écraser et un message de réussite. Ces textes n'existent pas dans les images du jeu.

**Q8. En quelle langue sont les textes ?**
- A (recommandée) : les images japonaises du jeu.
- B : du texte traduit, avec une police à choisir.

**Q9. Comment entre-t-on dans Options avant que le menu de mode existe ?**
- A (recommandée) : la sortie de l'écran titre ouvre Options, et Croix ramène au titre. Ce lien est provisoire ; le changement du menu de mode le remplacera.
- B : faire d'abord le menu de mode.

**Q10. Puis-je utiliser PCSX-Redux pour deux mesures ?**
La cadence de l'écran Options (59,826 images/s, déduite du code) et la piste de musique jouée.
- A (recommandée) : oui, quand l'émulateur est libre. Il me faut un point de sauvegarde sur le menu.
- B : non. L'auteur valide les durées à l'œil et désigne la piste à l'oreille.

## Why

Le projet CasaEngine généré n'a aujourd'hui que l'écran titre. Le menu Options est l'écran suivant le plus simple à isoler, et il apporte deux bases dont le reste du jeu a besoin : des réglages que le joueur retrouve, et des touches qu'il choisit.

## What Changes

**Périmètre**
- Le convertisseur génère l'écran Options : quatre lignes, images japonaises, animations d'entrée et de sortie, musique en boucle.
- Le convertisseur génère l'écran de réglage des touches, pour les joueurs 1 et 2.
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
- Deux points ne sont pas prouvés : la cadence de l'écran (PROBABLE) et la piste de musique (INCONNU). La tâche 1.2 les traite.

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
- **Dépendances CasaEngine** : `add-ui-animation-document-writer` (ouvert), et quatre changements **à créer** après accord de l'auteur. La tâche qui en dépend reste ⚠️ jusqu'à leur archivage.

| Changement CasaEngine | Résumé |
|---|---|
| `add-user-settings` | Réglages du joueur déclarés par le projet, avec défaut et valeurs permises, enregistrés à part des parties. |
| `add-ui-screen-settings-binding` | Sélecteur lié à un réglage, lignes actives sous condition, actions « enregistrer » et « recharger » avec une commande par résultat ; dernière ligne choisie retrouvée pendant la session. |
| `add-runtime-input-rebinding` | Touches du joueur au-dessus d'un `.buttonsMapping`, par joueur, avec échange et retour aux défauts. |
| `add-audio-mono-output` | Repli de la sortie audio en mono, par un réglage du mixeur. |
