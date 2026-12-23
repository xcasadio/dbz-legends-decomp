# Design

## Context

Le convertisseur produit déjà l'écran titre et les 8 arènes. Il écrit ses assets avec `CasaEngine.EditorServices`, sans format recopié. Ce changement ajoute les sons du combat. Les formats, les fréquences et les volumes viennent de `docs/BATTLE_SOUND_STUDY.md`.

Les API moteur citées ont été lues dans CasaEngineMonogame. Elles existent dans la version du sous-module, `b903bb613`.

### Valeurs lues dans VS.EXE

| Donnée | Valeur | Adresse | Instruction ou table |
|---|---|---|---|
| Table de hauteur | 192 demi-mots | 0x80085700 | Table |
| Programme, ton et note des bruitages | 22 lignes de 4 octets | 0x80084C10 | Table |
| Note des voix de coups | 2 × ton + 36 | 0x8005F4E0 | 24420024 |
| Volume des voix de coups | 0x38 | 0x8005F50C, 0x8005F518 | 34050038, 34060038 |
| Note des super attaques | 2 × ton + 36 | 0x8005FC3C | 24420024 |
| Volume des répliques | 0x3FFF | 0x8005D464 | 34023FFF |
| Position des 19 séquences | 8 adresses, puis 11 secteurs | 0x8008481C | Table |
| Secteur de l'en-tête de `BGM.B` | 0xA0 | 0x8005E264 | 244400A0 |
| Hauteur des répliques | 0x400 | 0x8005D478 | 34020400 |
| Volume des bruitages en combat | 0x40 | 0x8005EDA0 | 34040040 |
| Volume de la musique en combat | 0x52 = 82 | 0x8005EDB4 | 34020052 |
| Voix réservées à la musique | 0x11 = 17 | 0x8005D2B8 | 34040011 |
| Type de réverbération | 2 | 0x8005D4E4 | 34040002 |
| Profondeur de réverbération | 5 | 0x8005D790 | 34040005 |
| Réglages du type 2 | 32 demi-mots | 0x800854D8 | Table |
| Début de sa zone de travail | 0xFC18 | 0x80085404 | Table |

Contrôle : les registres sonores des états sauvegardés contiennent les mêmes réglages de réverbération (0xFC18, volume 0x50A) et le volume principal au maximum (0x3FFF).

## Goals / Non-Goals

**Goals:**

- Entendre chaque son comme dans le jeu, à sa hauteur et à son volume.
- Ne laisser dans le projet que des `.wav` et des `.sound` ordinaires.
- Lire chaque valeur dans le disque, avec contrôle.

**Non-Goals:**

- Reproduire dans le jeu les voix, la mémoire sonore ou le séquenceur de la PSX.
- Les éléments hors périmètre de la proposition.

## Decisions

### 1. Trois lecteurs dans `PsxFormats`

`VabLoader`, `AdpcmDecoder` et `SeqLoader` lisent des octets et rendent des données simples. Ils ne dépendent ni de MonoGame, ni du moteur (ADR-0001).

- Écarté : reprendre `SpuCore.cs` de `PsxSdkMonogame`. Ce projet dépend de MonoGame, et le code mélange décodage et voix.
- Conforme à la règle : la connaissance de la PSX reste dans l'outil de conversion.

### 2. Bruitages et voix : décodage direct

Pour chaque son : décoder, appliquer l'enveloppe de volume, écrire un `.wav` mono 16 bits à la fréquence du jeu, arrondie à l'entier. Le `pitch` du `.sound` reste à 0.

- L'enveloppe suit les règles ADSR du matériel (psx-spx). Celle des voix de coups est neutre. Pour les répliques, le jeu ignore le ton de la banque : le décodage est écrit tel quel.
- Sous 8000 Hz, la fréquence du fichier est doublée par interpolation. MonoGame n'accepte que 8000 à 48000 Hz pour un flux (`MonoGameAudioBackend.cs:27-30`) ; la même limite est gardée pour les sons courts, par prudence. Cela touche 26 fichiers.
- Écarté : tout convertir en 44100 Hz. Les fichiers seraient quatre fois plus gros, sans gain.
- La baisse après l'arrêt d'un son (« release ») n'est pas dans le fichier. Le combat l'obtiendra avec un fondu du moteur, en secondes.

### 3. Boucles des bruitages

Le fichier contient l'attaque, puis assez de tours entiers pour que la montée de volume soit finie, puis un tour final. `is_looped` vaut vrai et `loop_start_sample` désigne ce tour final.

Aujourd'hui le moteur ignore `loop_start_sample` pour un son court : la boucle repart du début du fichier. Le bon correctif est une fonction du moteur (question 1), pas un contournement dans la DLL du combat.

- Écarté : déclarer ces bruitages en flux. Le flux passe par `MusicPlayer`, fait pour la musique, et ne connaît ni priorité ni groupe d'exclusion.
- Écarté : répéter la boucle pendant plusieurs minutes dans le fichier. Le son finirait quand même par s'arrêter.

### 4. Musique : rendu à la conversion

Décision enregistrée : ADR-0010.

Le convertisseur joue la séquence une fois, hors temps réel, et enregistre le résultat. Il utilise :

- un petit séquenceur, dans le convertisseur : notes, programme, volume, position, variation de hauteur, tempo et boucle ;
- `PsxSpu` de CasaEngine, déjà utilisable hors du mélangeur (`docs/engine/psx-spu.md`), pour les instruments et la réverbération ;
- les formules de volume du jeu (`FUN_8006759c`).

Le résultat est un `.wav` stéréo 44100 Hz : intro, premier tour, second tour. La boucle reprend au début du second tour. Les notes et la réverbération qui débordent du premier tour sont ainsi déjà dans le second, et le raccord s'entend moins.

L'asset est en flux, en boucle, sur le bus Music. `MusicPlayer` sait lire ce cas (ADR-0074 du moteur).

- Conforme à la règle : le jeu final joue un fichier audio ordinaire. `PsxSpu` ne sert qu'à l'outil.
- Écarté : un séquenceur dans le moteur ou dans la DLL du combat.
- Les temps sont en secondes, calculés depuis le tempo. L'arrondi du jeu à chaque rafraîchissement d'écran n'est pas recopié.
- L'interpolation par défaut de `PsxSpu` est cubique, celle de la console est gaussienne. Le timbre peut différer légèrement : la tâche 4.3 le compare au jeu.

### 5. Volumes et bus

| Groupe | `volume` | Bus |
|---|---|---|
| Bruitages communs | 0x40 × 0x81 / 0x3FFF = 0,50 | Sfx |
| Voix de coups | 0x38 × 0x81 / 0x3FFF = 0,44 | Voice |
| Super attaques | 1 | Sfx |
| Répliques | 1 | Voice |
| Musique | 1, le volume 82/127 étant dans le rendu | Music |

La baisse de la musique et des bruitages pendant une super attaque est une affaire de jeu, donc hors périmètre.

### 6. Noms et dossiers

| Groupe | Dossier | Nom |
|---|---|---|
| Bruitages communs | `Sounds/Cues` | `battle-cue-01` à `battle-cue-22` |
| Voix de coups | `Sounds/FighterVoices` | `fighter-bank-01-tone-1` à `fighter-bank-29-tone-7` |
| Super attaques | `Sounds/SuperAttacks` | `scene-01-tone-1`… |
| Répliques | `Sounds/VoiceClips` | `voice-clip-0000` à `voice-clip-1642` |
| Musique | `Sounds/Music` | `sequence-00` à `sequence-18` |

Les banques, les tons, les scènes et les bruitages comptent à partir de 1. Les répliques et les séquences gardent le numéro du jeu, qui commence à 0. Les identifiants d'assets viennent de `Ids`, comme pour les arènes.

Deux sons partagent un `.wav` quand l'échantillon, la fréquence et l'enveloppe sont identiques. Le fichier porte le nom du premier son qui l'utilise.

### 7. Écoute

Un double-clic sur un `.sound` dans l'éditeur suffit. Aucun monde d'écoute n'est créé : il faudrait le retirer plus tard.

## Risks / Trade-offs

- [Le rendu de la musique diffère du jeu] → comparaison avec une capture de l'émulateur, puis écoute par l'auteur (tâches 4.3 et 6.2).
- [La somme des voix sature] → le rendu garde une marge interne et échoue avec un message si un point dépasse le maximum.
- [2168 assets ralentissent l'ouverture du projet] → mesurer à la tâche 6.1 ; dossiers séparés par groupe.
- [La réplique 1161 a un en-tête incohérent et un bloc abîmé] → lue comme sur la console, jusqu'à son bloc de fin ; écoutée à la tâche 6.2.
- [L'audit du moteur classe `PsxSpu` parmi les imitations de la PSX] → il ne sert qu'à l'outil. S'il était retiré du moteur, l'outil devrait en garder une copie.

## Migration Plan

Aucune migration : le projet généré est refait à chaque conversion. Pour revenir en arrière, il suffit d'annuler les commits.

## Open Questions

Aucune. Les quatre questions de la proposition ont leur réponse. Les bruitages et les voix gardent leurs aigus : la baisse vient du matériel de la console.
