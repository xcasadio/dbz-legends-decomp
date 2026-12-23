## Purpose

Convertir les bruitages, les voix et les musiques du combat de DRAGON BALL Z LEGENDS en assets audio CasaEngine, à la hauteur, au volume et avec les boucles du jeu.

## ADDED Requirements

### Requirement: Lecture des banques de sons

Le système SHALL lire les banques VAB de `SOUND/ABTL.B`, `ATB.B`, `CHSE.B`, `CR.B` et `BGM.B`, avec leurs programmes, leurs tons et leurs échantillons. Il SHALL refuser une banque incohérente avec un message qui nomme le fichier et la banque. Il SHALL ignorer les tailles d'échantillon au-delà du nombre annoncé.

Preuve : `docs/BATTLE_SOUND_STUDY.md` §2 et §3, contrôle sur toutes les banques. Niveau : CERTAIN.

#### Scenario: Banques du disque

- **WHEN** on lit les cinq fichiers du disque
- **THEN** on obtient 1, 29, 63, 1643 et 1 banques
- **AND** elles contiennent 22, 203, 281, 1643 et 35 tons

#### Scenario: Banque tronquée

- **WHEN** un échantillon dépasse la fin du fichier
- **THEN** la lecture échoue avec un message qui nomme le fichier et la banque

### Requirement: Décodage des échantillons

Le système SHALL décoder les blocs ADPCM en points de 16 bits et donner le début de boucle quand l'échantillon se répète. Il SHALL s'arrêter au premier bloc marqué « fin », même si la taille annoncée est plus grande.

Preuve : étude §3. Niveau : CERTAIN.

#### Scenario: Échantillon joué une fois

- **WHEN** le bloc de fin ne demande pas de répétition
- **THEN** le résultat s'arrête à ce bloc et n'a pas de boucle

#### Scenario: Échantillon en boucle

- **WHEN** le bloc de fin demande une répétition
- **THEN** le résultat donne la position du bloc marqué « début de boucle »

#### Scenario: Fin avant la taille annoncée

- **WHEN** on décode l'échantillon 2 de la banque 47 de `CHSE.B`
- **THEN** le résultat s'arrête à son bloc de fin, sans erreur

### Requirement: Fréquence du jeu

Chaque fichier audio de bruitage ou de voix SHALL être entendu à la hauteur calculée par le jeu, à partir de la note jouée, de la note centrale et du réglage fin. Un fichier dont la fréquence serait sous 8000 Hz SHALL être rééchantillonné sans changer sa hauteur ni sa durée.

Preuve : 0x800683D8 et table 0x80085700 ; notes à 0x80084C10, 0x8005F4E0 et 0x8005FC3C ; hauteur des répliques à 0x8005D25C. Niveau : CERTAIN.

#### Scenario: Voix de coup

- **WHEN** on convertit le premier ton de la première banque de combattant
- **THEN** son fichier est à 11025 Hz

#### Scenario: Quatrième ton d'une banque de combattant

- **WHEN** le ton est joué à la note 42 alors que sa note minimale est 41
- **THEN** la fréquence est calculée avec la note 42

#### Scenario: Son très grave

- **WHEN** le jeu lit un échantillon à 3898 Hz
- **THEN** le fichier est à 8000 Hz ou plus, et dure le même temps en secondes

### Requirement: Enveloppe et boucle des bruitages

Le fichier audio SHALL contenir la montée et la baisse de volume du ton. Un son en boucle dont le volume tombe à zéro SHALL devenir un son joué une fois. Pour les autres sons en boucle, l'asset SHALL indiquer la boucle et la position où elle reprend, placée après la fin de la montée de volume.

Preuve : étude §5. Niveau : CERTAIN pour les données. La reprise ailleurs qu'au début dépend du moteur (question 1 de la proposition).

#### Scenario: Son en boucle avec attaque

- **WHEN** on convertit un son de super attaque dont la boucle commence après 5,7 secondes
- **THEN** l'asset est en boucle et sa position de reprise est à 5,7 secondes ou plus tard, sur un nombre entier de tours de boucle

#### Scenario: Bruitage 11

- **WHEN** on convertit le bruitage commun 11, dont le volume tombe à zéro
- **THEN** l'asset n'est pas en boucle et son fichier finit par du silence

### Requirement: Volume du jeu

Chaque asset SHALL porter le volume que le jeu donne au son. Les bruitages et les voix SHALL être mono et sans position dans l'espace. Un son de super attaque, dont le volume vient du script de la scène, SHALL avoir le volume 1.

Preuve : étude §6. Niveau : CERTAIN.

#### Scenario: Volumes par groupe

- **WHEN** on ouvre un asset de chaque groupe
- **THEN** le volume vaut 0,44 pour une voix de coup, 0,50 pour un bruitage commun et 1 pour une réplique, à 0,01 près

### Requirement: Musique rendue en fichier audio

Le système SHALL rendre chacune des 19 séquences en un fichier stéréo à 44100 Hz, avec les instruments de `BGM.B`, au volume de musique du combat. Une séquence en boucle SHALL reprendre sans coupure audible. Le projet généré MUST NOT contenir de séquence ni de banque PSX.

Preuve : étude §3 et §7. Niveau : CERTAIN pour les séquences et le volume ; PROBABLE pour le tempo exact, à comparer au jeu.

#### Scenario: Musique de combat

- **WHEN** on convertit la séquence 8
- **THEN** l'asset est une musique en flux et en boucle
- **AND** un tour de boucle dure environ 56 secondes

#### Scenario: Séquence sans boucle

- **WHEN** on convertit la séquence 16
- **THEN** l'asset n'est pas en boucle et son fichier se termine quand le dernier son est éteint

#### Scenario: Pas de saturation

- **WHEN** on rend les 19 séquences
- **THEN** aucune ne dépasse le niveau maximal du fichier

### Requirement: Un asset par son, nommé par son numéro

Le système SHALL écrire un asset `.sound` par son du jeu, soit 2168. Deux sons au contenu identique SHALL partager le même fichier audio, soit 2013 fichiers. Un nom SHALL donner le groupe et le numéro du son ; il MUST NOT annoncer un rôle qui n'est pas prouvé.

Preuve : étude §9 et §10. Niveau : CERTAIN.

#### Scenario: Nombre d'assets

- **WHEN** la conversion est terminée
- **THEN** le projet contient 22 bruitages communs, 203 voix de coups, 281 sons de super attaque, 1643 répliques et 19 musiques

#### Scenario: Deuxième conversion

- **WHEN** on convertit deux fois les mêmes fichiers
- **THEN** les assets et leurs identifiants sont identiques

### Requirement: Écoute dans l'éditeur

Chaque asset SHALL pouvoir s'écouter dans l'éditeur de CasaEngine avec l'aperçu existant, sans lancer le jeu. Le projet SHALL continuer de démarrer sur l'écran titre.

Preuve : `docs/editor/audio-editor.md` de CasaEngine. Niveau : CERTAIN pour l'existence de l'aperçu ; l'écoute reste à contrôler par l'auteur.

#### Scenario: Écouter une réplique

- **WHEN** on double-clique sur l'asset d'une réplique et on appuie sur Play
- **THEN** l'éditeur montre sa forme d'onde et joue la réplique

### Requirement: Contrôle des entrées

Le convertisseur SHALL exiger les cinq fichiers de sons. Avant d'utiliser une valeur portée par une instruction de `VS.EXE`, il SHALL vérifier que l'instruction attendue est à l'adresse attendue.

Preuve : adresses dans le design. Niveau : CERTAIN.

#### Scenario: Fichier manquant

- **WHEN** `SOUND/CR.B` est absent
- **THEN** le convertisseur s'arrête avec un message qui le nomme, sans écrire de projet partiel

#### Scenario: Exécutable différent

- **WHEN** l'instruction à l'adresse d'une constante n'est pas celle attendue
- **THEN** le convertisseur s'arrête avec un message qui nomme la constante, l'adresse et les deux instructions
