## Purpose

Produire les réglages, les images et les modèles des attaques de ki et des effets du combat à partir des fichiers du jeu, sans rien committer de ces fichiers.

## ADDED Requirements

### Requirement: Réglages du tir par personnage

Le convertisseur SHALL écrire, pour chacun des 38 numéros, le nombre de boules, le ki par boule, la puissance, les trois décalages de main, la taille de la flamme et les réglages de l'aura.

Preuve : tables 0x800835CB, 0x80083968, 0x800835E4, 0x80082C8A, 0x80082ED4, 0x800811C0, 0x8008125C, 0x800812F8, 0x80081568 et 0x800817D8. Niveau : CERTAIN.

#### Scenario: Valeurs de contrôle

- **WHEN** on convertit le jeu
- **THEN** le personnage 1 a 20 boules à 200 de ki et une puissance de 1, et le personnage 34 a 25 boules à 150 de ki et une puissance de 3

### Requirement: Valeurs en temps réel

Toute durée SHALL être écrite en secondes et toute vitesse par seconde, avec 19,942 pas par seconde.

Preuve : cadence mesurée, `docs/CASAENGINE_BATTLE_STUDY.md`. Niveau : CERTAIN.

#### Scenario: Vitesse de la boule

- **WHEN** on lit les réglages communs
- **THEN** la vitesse est 638,1 unités par seconde et la durée de vie 2,006 s

### Requirement: Exécutable inattendu

Le convertisseur MUST s'arrêter avec un message clair si une instruction ou une table contrôlée de `VS.EXE` n'a pas la valeur attendue.

Preuve : contrôle déjà fait par `BattleFlightConstants`. Niveau : CERTAIN.

#### Scenario: Instruction modifiée

- **WHEN** la constante de charge maximale est différente dans le fichier
- **THEN** la conversion échoue et le message nomme la constante et son adresse

### Requirement: Images des effets

Le convertisseur SHALL écrire une planche par effet utilisé en combat, avec les images que le jeu montre, dans leur ordre, 0,0501 s par image et 1,125 unité par pixel.

Preuve : `EFF_AUTO.B`, groupes 0x8007F8E8, suites 0x8007FC14, 0x8007FC5C et 0x8007FC70, délais 0x8007F89C, échelle 0x800436D0. Niveau : CERTAIN.

#### Scenario: Impact d'une boule

- **WHEN** on ouvre l'effet d'impact dans l'éditeur
- **THEN** il montre 7 images en 0,35 s, puis disparaît

### Requirement: Transparence des images

Les couleurs marquées semi-transparentes SHALL devenir des pixels à moitié transparents pour la flamme. La lueur de la main SHALL être additive. Les autres effets SHALL avoir des pixels pleins ou vides ; un pixel isolé des éclairs, marqué semi-transparent dans le jeu, reste à moitié transparent.

Preuve : palettes au début d'`EFF_AUTO.B`, mode de mélange de chaque morceau. Niveau : CERTAIN.

#### Scenario: Étincelle

- **WHEN** on lit la planche du coup simple
- **THEN** chaque pixel est opaque ou transparent, sans valeur entre les deux

### Requirement: Modèles et couleurs de l'aura

Le convertisseur SHALL écrire la forme couchée de l'aura, sa traînée, la forme debout, leur texture et ses 10 couleurs.

Preuve : sommets et faces 0x80080ADC à 0x800811B4, texture 0x80081828, palettes 0x80081910. Niveau : CERTAIN.

#### Scenario: Couleur d'un personnage

- **WHEN** on lit les réglages des personnages 3 et 4
- **THEN** le premier utilise la couleur 1 et le second la couleur 9
