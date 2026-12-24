## Purpose

Convertir les attaques au corps à corps de DRAGON BALL Z LEGENDS en données, animations et sons ordinaires d'un projet CasaEngine.

## ADDED Requirements

### Requirement: Attaques lues sur le disque

Le convertisseur SHALL tirer des flux d'animation les phases, les déplacements, les fenêtres de coup et les suites de chaque attaque, et les écrire en secondes et en unités par seconde. Aucun flux de la console ne SHALL être présent dans le projet généré.

Preuve : `StepAnimStream` 0x800539D0, table des opérations 0x80083C10, entrée 14 des archives. Niveau : CERTAIN.

#### Scenario: Lourd vers le haut

- **WHEN** on lit les données générées du lourd vers le haut
- **THEN** le coup est à 0,30 s du début de la frappe, la distance de frappe est 36 et le coup va 45 unités devant le combattant, à 1 % près

### Requirement: Contrôle des flux

Le convertisseur SHALL contrôler que toutes les archives partagent les mêmes attaques et que chaque flux a la forme attendue. Sinon il SHALL s'arrêter avec un message qui nomme le fichier (`VS.EXE` ou l'archive) et l'état, sans écrire de projet partiel.

#### Scenario: Flux modifié

- **WHEN** une opération d'une attaque est changée
- **THEN** la conversion échoue en nommant le fichier et l'état

### Requirement: Valeurs des 38 personnages

Les données SHALL donner, pour chacun des 38 numéros, le ki et l'apport à la jauge de chaque attaque, avec et sans aura, et le nombre de tirs à pleine charge.

Preuve : tables 0x80083968, 0x800835E4 et 0x800835CB ; `SpendFighterKi` 0x8004A108, `AddSlotGaugeContribution` 0x8004E108 ; mesuré pour le personnage 1. Niveau : CERTAIN.

#### Scenario: Personnage 1

- **WHEN** on lit les valeurs du personnage 1 sans aura
- **THEN** un coup léger coûte 1200 de ki et apporte 666, et le lourd vers le haut coûte 1400 et apporte 2664

#### Scenario: Accord avec le document de référence

- **WHEN** on compare les données des 38 personnages avec `docs/FIGHTER_MELEE_TABLES.md`
- **THEN** toutes les valeurs sont égales

### Requirement: Animations du corps à corps

Le convertisseur SHALL écrire, pour chaque archive et chaque vue, les animations des coups, de la garde, des réactions, du relevé et du K.-O., avec leurs durées en secondes. Les voix, la poussière et les images rémanentes SHALL être des événements de ces animations.

Preuve : séquences 8, 9, 13 et 17 à 25. Niveau : CERTAIN.

#### Scenario: Voix d'un lourd

- **WHEN** l'animation du lourd vers le haut est jouée
- **THEN** l'événement de voix numéro 3 arrive une seule fois, 0,20 s après le début de la frappe, quelle que soit la vue

### Requirement: Voix de chaque personnage

Les données d'un personnage SHALL désigner ses voix, parmi les sons déjà convertis. Un lien qui n'est pas prouvé SHALL être signalé et ne SHALL pas être remplacé par un autre.

Preuve : événements de voix des flux, `SOUND/ABTL.B` et `SOUND/ATB.B`. Niveau : CERTAIN pour les numéros, INCONNU pour le lien entre personnage et banque de voix.

#### Scenario: Banque prouvée

- **WHEN** la banque de voix d'un personnage est prouvée
- **THEN** ses voix 0, 1, 3, 4 et 5 désignent chacune un son existant, avec une durée non nulle
