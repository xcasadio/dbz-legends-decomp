# Étude : les sons du combat (VS.EXE)

> Date : 2026-12-23. Morceau 9 de `CASAENGINE_BATTLE_STUDY.md`. Le convertisseur s'appuie sur cette étude.
> Plan qui en découle : `openspec/changes/add-battle-sound-conversion/`.

## 1. En bref

- Tous les sons du combat sont dans cinq fichiers de `SOUND/`. Leurs échantillons sont au format PSX standard : banques VAB, sons compressés en ADPCM.
- La musique de combat est une **séquence** (`SEQ`), pas une piste du disque. Le convertisseur doit la rendre en fichier audio.
- Il y a 22 bruitages communs, 203 voix de coups, 281 sons de super attaque, 1643 répliques et 19 séquences.
- Le dépôt n'a aucun lecteur de ces formats utilisable par le convertisseur.
- L'éditeur de CasaEngine sait déjà faire écouter un asset `.sound`. Rien n'est à construire pour cela.
- Une seule chose manque au moteur : reprendre une boucle ailleurs qu'au début pour un bruitage (§8).

Niveaux de preuve : **CERTAIN** (adresse, octets ou mesure), **PROBABLE**, **INCONNU**.

Sources : `VS.EXE` et `SELECT.EXE` lus dans Ghidra, scripts Python sur `data/SOUND/`, quatre états sauvegardés de PCSX-Redux. Les adresses sans autre précision sont dans `VS.EXE`.

## 2. Les fichiers

| Fichier | Contenu | Rangement (secteurs de 2048 octets) |
|---|---|---|
| `SOUND/ABTL.B` | 1 banque : bruitages communs, 22 sons, 18 échantillons | En-tête 2, corps 25 |
| `SOUND/ATB.B` | 29 banques de combattant, 7 sons et 7 échantillons chacune | Une banque tous les 12 : en-tête 2, corps 10 |
| `SOUND/CHSE.B` | 63 banques de super attaque, 281 sons, 278 échantillons dont 76 différents | Une banque tous les 62 : en-tête 2, corps 60 |
| `SOUND/CR.B` | 1643 répliques parlées, un échantillon chacune | Une réplique tous les 34, sauf 7 plus longues |
| `SOUND/BGM.B` | 1 banque d'instruments (17 programmes, 35 tons) et 19 séquences | Corps au secteur 0, en-tête au 0xA0, séquences dès le 0xA6 |

Niveau : **CERTAIN**. Les cinq noms sont ouverts par l'initialisation du son (0x8005D25C). Tous les fichiers ont été lus en entier.

Le menu de test des sons de `SELECT.EXE` (`RunSoundTestMenu` 0x80026B1C) donne les mêmes nombres : derniers index 0x12 pour la musique (19), 0x15 pour les bruitages (22) et 0x66A pour les voix (1643).

`SOUND/CURSOR.B` contient les bruitages des menus. `VS.EXE` ne le charge pas : il est hors du combat.

Les répliques plus longues sont les 277, 493, 1160, 1162 et 1494 (68 secteurs), 1161 (170) et 1283 (102). Le code qui calcule la position (0x8005DB88 à 0x8005DBE0) et la recherche des signatures `pBAV` dans le fichier donnent exactement les mêmes 1643 positions.

## 3. Le format, à l'octet

### Banque VAB, version 6 — CERTAIN

| Position | Contenu |
|---|---|
| 0x00 | Signature `pBAV`, version, identifiant, taille totale, nombre de programmes `ps`, de tons `ts`, d'échantillons `vs`, volume, position |
| 0x20 | 128 programmes de 16 octets |
| 0x820 | `ps` × 16 tons de 32 octets |
| 0x820 + `ps` × 512 | 256 tailles sur 16 bits, en unités de 8 octets ; la première ne sert pas |

L'en-tête mesure donc 0x820 + `ps` × 512 + 512 octets. La taille totale annoncée égale l'en-tête plus la somme des échantillons, pour toutes les banques sauf la réplique 1161.

Pièges relevés :

- Seules les tailles 1 à `vs` comptent. Dans `ABTL.B`, des tailles sans signification suivent.
- L'échantillon 19 de `BGM.B` fait 48 octets sans signification. Aucun ton ne l'utilise.
- Trois échantillons se terminent avant leur taille annoncée : l'échantillon 2 de la banque 47 de `CHSE.B` et les répliques 1161 et 1279. La lecture s'arrête au premier bloc marqué « fin », comme sur la console.
- Quelques échantillons sont partagés entre plusieurs tons.

### Échantillon ADPCM — CERTAIN

Blocs de 16 octets, 28 points par bloc. Le premier octet porte le décalage et le filtre, le second les marques : 1 = fin, 2 = répéter, 4 = début de boucle.

Contrôle : les 499 échantillons d'`ABTL.B`, `ATB.B` et `CHSE.B` ont été décodés en Python, sans rien écrire. Sur environ 10,2 millions de points, 2 seulement saturent, et chaque échantillon atteint un niveau de crête normal (20480 à 32768). Un mauvais format saturerait partout.

### Séquence SEQ — CERTAIN

Signature `pQES`, version 1, 480 divisions par noire, 12 canaux au plus. Les 19 séquences ont été lues jusqu'à leur fin sans erreur. Elles utilisent : notes, changement de programme, volume (7), position (10), variation de hauteur, et les contrôles 98, 99 et 6 propres à Sony.

La boucle est marquée par le contrôle 99 : 20 au début, 30 à la fin. Le compteur vaut 127, ce qui veut dire « sans fin » : `ContNrpn2` 0x8006FDFC revient toujours au début de boucle à partir de 0x7F.

## 4. Fréquence de lecture

**CERTAIN.** La fonction 0x800683D8 calcule la hauteur avec la table 0x80085700 :

`fréquence = 44100 × 2^((note jouée − note centrale + réglage fin / 128) / 12)`

Le réglage fin est arrondi au seizième de demi-ton. La note centrale et le réglage fin viennent du ton de la banque. La note jouée vient du code :

| Sons | Note jouée | Preuve | Fréquences obtenues |
|---|---|---|---|
| Bruitages communs | Table 0x80084C10, une ligne par son | `FUN_8005ef20` 0x8005EF20 | 3898 à 13889 Hz |
| Voix de coups | 36 + 2 × numéro du ton | 0x8005F4E0 | 5835 à 11671 Hz ; 11025 ou 11671 pour 194 sur 203 |
| Super attaques | 36 + 2 × numéro du ton | 0x8005FC3C | 4371 à 16516 Hz |
| Répliques | Hauteur fixe 0x400 | 0x8005D25C | 11025 Hz pour toutes |

Ne pas prendre la note minimale du ton à la place de la note jouée. Elles diffèrent d'un demi-ton à partir du quatrième ton de chaque banque de combattant.

26 des 351 sons courts différents sont lus sous 8000 Hz. Le lecteur audio de MonoGame n'accepte que 8000 à 48000 Hz pour les flux (`MonoGameAudioBackend.cs:27-30` du moteur). Ces sons devront donc être rééchantillonnés.

## 5. Boucles et enveloppe

| Sons | En boucle | Joués une fois |
|---|---|---|
| Bruitages communs (22) | 5 | 17 |
| Voix de coups (203) | 0 | 203 |
| Super attaques (281) | 87 | 194 |
| Répliques (1643) | 0 | 1643 |

- **CERTAIN** : le début de boucle est souvent loin du début du son, jusqu'à 5,7 secondes. Relire tout le fichier en boucle ferait réentendre l'attaque.
- **CERTAIN** : chaque ton a une enveloppe de volume (ADSR). Elle est neutre pour les voix de coups. Quatre bruitages communs et 41 sons de super attaque montent progressivement, en 0,02 à 1,7 seconde. Dix sons différents baissent jusqu'au silence pendant la tenue ; l'un d'eux est un son en boucle (n° 11), qui s'éteint donc tout seul.
- Un son en boucle dure jusqu'à ce que le jeu le coupe.

## 6. Volume et position

**CERTAIN** pour les chemins lus.

- Pour les bruitages et les voix, le jeu écrase le volume calculé par la banque juste après le départ du son (`FUN_8006bdd8`). Les volumes et positions inscrits dans la banque ne comptent pas.
- Le même volume part à gauche et à droite : **aucun de ces sons n'est placé dans l'espace**, ni atténué par la distance.

| Sons | Valeur du jeu | Volume linéaire |
|---|---|---|
| Voix de coups | 0x38 (0x8005F50C) | 0,44 |
| Bruitages communs | 0x40 en combat ; 0x10 pendant une super attaque | 0,50 ; 0,13 |
| Répliques | 0x3FFF (0x8005D464) | 1,00 |
| Super attaques | Donné par le script de la scène | Variable |
| Musique | 82 sur 127 en combat ; 54 pendant une scène | (volume / 127)², soit 0,42 ; 0,18 |

La musique, elle, suit les volumes et positions de sa banque (`FUN_8006759c`). Elle seule a de la réverbération : type 2, profondeur 5, tons en mode 4 (mesuré dans les états sauvegardés). Les séquences demandent une profondeur de 30, mais la bibliothèque du jeu ignore cette demande (0x8007010C). La musique utilise au plus 17 voix (0x8005D2B8). Les tons des bruitages et des voix sont en mode 0.

Mesure : dans trois états sauvegardés en combat, l'état du son contient 0x40 pour les bruitages (+0x142 et +0x143). Dans un état pris pendant une super attaque, il contient 0x10.

## 7. La musique de combat

**CERTAIN : séquence de `BGM.B`.** L'initialisation tire un nombre de 8 à 15 (`andi 7` à 0x8005D6EC, `ori 8` à 0x8005D6F0) et joue la séquence de ce numéro. Le lecteur de pistes du disque ne sert qu'aux écrans autour du combat (0x800605D8, appelé seulement par 0x800296E0).

**Mesure** dans les états sauvegardés de PCSX-Redux (structure `SoundState`, pointeur à 0x8008D284) :

| État | Séquence jouée | Séquence à reprendre | Volume |
|---|---|---|---|
| 3 (combat, volume pas encore monté) | 8 | 8 | 54 |
| 5 et 7 (combat) | 8 | 8 | 82 |
| 8 (super attaque) | 2 | 8 | 0 au moment de la sauvegarde |

Les quatre états ont la séquence 8. Le tirage part d'un `srand` sans source de hasard visible : le jeu joue **PROBABLEMENT** toujours la 8, comme il choisit toujours la même arène.

Pendant une super attaque, la table 0x8008222C donne une séquence de 0 à 7 selon le numéro de la scène. Après la scène, la musique du combat reprend.

| N° | Usage | Durée d'un passage | Début de boucle (divisions) |
|---|---|---|---|
| 0 à 7 | Super attaques | 11,1 à 16,1 s | 60 à 4860 |
| 8 | Combat (observée) | 56,2 s | 60 |
| 9 à 15 | Combat (dans le tirage) | 41,7 à 73,4 s | 60, sauf 3900 pour la 15 |
| 16 à 18 | INCONNU | 2,2 à 3,5 s | Sans boucle |

Le moteur ne lit pas de séquence, et n'a pas à le faire. Le rendu en fichier audio se fait à la conversion.

## 8. Ce qui existe déjà

**Dans le dépôt.**

- `PsxFormats` : aucun lecteur VAB, ADPCM ou SEQ.
- `DbzLegendsRemaster/VS_EXE/SoundDriver.cs` et `SoundEffects.cs` : la logique du jeu, mais pas le décodage.
- `PsxSdkMonogame` : `LibSnd.cs` déclare les structures sans les lire ; `SpuCore.cs` décode l'ADPCM, mais ce projet dépend de MonoGame. L'ADR-0001 interdit cette dépendance à `PsxFormats`.

**Dans CasaEngine** (lu dans `ce-rebinding`, et présent dans la version du sous-module, `b903bb613`).

- `.sound` : fichier audio, volume, hauteur, boucle, bus, lecture en flux et début de boucle (`SoundAsset.cs`).
- Éditeur : un double-clic sur un `.sound` affiche la forme d'onde et les boutons Play et Stop, y compris pour une musique en flux (`docs/editor/audio-editor.md`).
- `PsxSpu` : synthétiseur des 24 voix avec réverbération, utilisable hors du jeu pour produire un fichier (`docs/engine/psx-spu.md`). Il n'a pas de séquenceur.
- **Manque** : `loop_start_sample` n'agit que sur un son en flux. Un bruitage en boucle repart toujours du début de son fichier (`SoundAsset.cs:84-94`, ADR-0074 du moteur). Le mélangeur logiciel sait pourtant boucler sur une partie d'un son (`AudioVoiceParameters.WithLoopRegion`).

## 9. Comment le jeu choisit un son

Description seule : relier les sons aux coups viendra avec les autres morceaux.

**Voix de coups.** Chaque combattant charge une banque selon son identifiant (table 0x80084BC0, lue par `SoundAtbBankLoadStep` 0x8005F068). L'animation demande un ton de 0 à 6 (`AnimStreamOp_PlayVoiceTone` 0x80055BC4).

| Identifiants | Banque (à partir de 1) |
|---|---|
| 0 à 3 | 1 |
| 4, 5 | 2 |
| 6, 7 | 3 |
| 8 | 4 |
| 9 à 11, 19, 37 | 5 |
| 12 / 13, 38 / 14 / 15 / 16 / 17 | 7 / 6 / 10 / 11 / 8 / 9 |
| 18 | 27 |
| 20 à 31 | 12 à 23 |
| 32 / 33 / 34 / 35 / 36 | 26 / 28 / 29 / 24 / 25 |

**Bruitages communs.** L'animation donne un numéro de 1 à 22 ; 0 coupe les sons (`AnimStreamOp_PlaySoundCue` 0x80055C14). Le code en joue aussi directement :

| Numéro | Où | Rôle |
|---|---|---|
| 1 à 4 | 0x8004DAC0 à 0x8004DB2C | Coup reçu ou porté : PROBABLE |
| 5 à 7 | 0x8004D734 à 0x8004D77C | Même groupe de fonctions : PROBABLE |
| 9 | 0x8002A038 | Validation dans les menus et la sauvegarde : CERTAIN |
| 17, 18, 20 | `UpdateSound` 0x8005DA78 | Joués selon l'état 0x1E ou l'indicateur 0x40000 du combattant. Rôle INCONNU |
| 11 | 0x80026708 | Bascule de la prise en main par l'ordinateur : CERTAIN |

Un même numéro peut servir ailleurs. Aucun rôle n'est assez complet pour donner un nom : les sons gardent leur numéro.

**Super attaques.** Le numéro de la scène, moins un, donne la banque de `CHSE.B` (`SoundCdLoadStep` 0x8005F704). Le script de la scène joue les tons avec la commande 45 et règle leur volume avec la 46. La 47 joue une réplique par son numéro, la 48 un bruitage commun.

**Répliques.** La table 0x80084AD4 donne à chaque combattant trois répliques, dans les numéros 0x5D2 à 0x666. Un indicateur enchaîne la suivante. Les scènes demandent les autres par leur numéro. Une seconde table, par plages (0x80084894, répliques 0 à 1481), n'est appelée par aucun code de `VS.EXE`.

## 10. Quantités à convertir

| Groupe | Sons | Fichiers audio différents | Taille estimée |
|---|---|---|---|
| Bruitages communs | 22 | 22 | 0,4 Mo |
| Voix de coups | 203 | 203 | 1,7 Mo |
| Super attaques | 281 | 126 | 8 Mo |
| Répliques | 1643 | 1643 | 135 Mo (1 h 42 min) |
| Séquences | 19 | 19 | environ 190 Mo en stéréo 44100 Hz |
| **Total** | **2168** | **2013** | **environ 335 Mo** |

Deux sons partagent un fichier quand l'échantillon, la fréquence et l'enveloppe sont identiques.

## 11. Ce qui reste à vérifier

Mesuré le 2026-12-23 par deux captures de PCSX-Redux (détail : tâche 4.3 du changement) : une boucle de la séquence 8 dure 56,20 s dans le jeu, contre 56,10 s par le calcul ; le niveau et le timbre du rendu suivent le jeu à moins de 2 dB. La console étouffe les aigus des bruitages et des voix enregistrés à 11 kHz.

Mesure encore utile, non bloquante : la séquence choisie après plusieurs démarrages complets de la console, pour confirmer que c'est toujours la 8.

Points INCONNUS :

- l'usage des séquences 16 à 18 ;
- le rôle des bruitages 17, 18 et 20 ;
- l'usage des répliques 0 à 1481 hors des scènes de combat.
