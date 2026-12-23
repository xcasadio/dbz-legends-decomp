## Purpose

Permettre au joueur de retrouver ses réglages (son, difficulté, touches) d'un lancement à l'autre, et l'informer clairement quand l'enregistrement ou le chargement échoue.

## ADDED Requirements

### Requirement: Réglages déclarés avec leurs défauts

Le projet généré SHALL déclarer la sortie audio (stéréo ou mono), la difficulté (ノーマル, スーパー ou ポタラ) et les touches des joueurs 1 et 2. Les défauts SHALL être ceux du jeu : stéréo, ノーマル, et l'affectation d'origine des touches.

Preuve : `SLPS_003.55`, `FUN_8002165C @ 0x8002165C`. Niveau : CERTAIN.

#### Scenario: Premier lancement

- **WHEN** le jeu démarre sans fichier de réglages
- **THEN** les défauts sont actifs et aucun message n'est affiché

### Requirement: Enregistrement à la demande

Valider セーブ SHALL afficher セーブ中 puis écrire tous les réglages, sans demander de confirmation, puis SHALL rendre la main à l'écran Options.

Preuve : `FUN_800276D8 @ 0x800276D8`, `RunSaveWriteFlow @ 0x800218D4`. Niveau : CERTAIN.

#### Scenario: Réglages retrouvés

- **WHEN** le joueur choisit モノラル et ポタラ, échange deux touches, valide セーブ, puis relance le jeu
- **THEN** ces trois réglages sont actifs dès le premier écran

#### Scenario: Échec d'écriture

- **WHEN** le fichier ne peut pas être écrit
- **THEN** le message セーブに失敗しました s'affiche jusqu'à Annuler, et le fichier précédent est intact

### Requirement: Chargement à la demande

Valider ロード SHALL afficher ロード中 puis remplacer tous les réglages actifs par ceux du fichier. Les lignes de l'écran SHALL montrer les valeurs chargées.

Preuve : `RunSaveLoadFlow @ 0x80021618`. Niveau : CERTAIN.

#### Scenario: Retour aux réglages enregistrés

- **WHEN** le fichier contient ノーマル, que le joueur choisit スーパー puis valide ロード
- **THEN** la difficulté affichée et active est ノーマル

#### Scenario: Aucun fichier

- **WHEN** le joueur valide ロード et qu'aucun fichier n'existe
- **THEN** le message DBZ用のファイルがありません s'affiche jusqu'à Annuler, et les réglages actifs n'ont pas changé

### Requirement: Fichier illisible

Un fichier corrompu ou une valeur hors bornes ne SHALL jamais arrêter le jeu ni être appliqué en partie.

Le jeu d'origine contrôle une somme XOR et affiche alors le message d'absence de fichier (`RunSaveLoadFlow @ 0x80021618`, état `0x10`, CERTAIN). Le message d'échec utilisé ici existe dans ses images, mais il ne l'affiche jamais.

#### Scenario: Chargement demandé

- **WHEN** le joueur valide ロード et que le fichier est corrompu
- **THEN** le message ロードに失敗しました s'affiche jusqu'à Annuler, et les réglages actifs n'ont pas changé

#### Scenario: Démarrage

- **WHEN** le jeu démarre avec un fichier corrompu
- **THEN** les défauts sont actifs et l'erreur est écrite dans le journal

### Requirement: Sortie audio

Le réglage de sortie audio SHALL s'appliquer à tout le son du jeu dès qu'il change.

#### Scenario: Passage en mono

- **WHEN** une musique stéréo joue et le joueur choisit モノラル
- **THEN** les deux canaux de sortie deviennent identiques, sans coupure de la musique

### Requirement: Progression hors du fichier de réglages

Le fichier de réglages ne SHALL contenir ni déblocage ni progression des modes histoire et SP.

#### Scenario: Contenu du fichier

- **WHEN** un fichier de réglages vient d'être écrit
- **THEN** il contient seulement la sortie audio, la difficulté et les touches des deux joueurs
