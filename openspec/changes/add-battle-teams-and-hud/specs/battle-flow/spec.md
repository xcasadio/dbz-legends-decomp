## Purpose

Décrit le déroulement d'un combat VS, de l'ouverture au retour au menu, avec la pause, les K.-O., la victoire et la musique.

## ADDED Requirements

### Requirement: Lancement du combat

Le combat SHALL s'ouvrir sur le plan de présentation, sans ordre pour les combattants. START, sur la manette d'un joueur humain, ou sur la première manette si l'IA joue seule, SHALL lancer le passage au combat. Les ordres et la jauge SHALL commencer à la fin de ce passage.

Preuve : 0x80055EE0, 0x80056358. Niveau : CERTAIN.

#### Scenario: Lancer à deux joueurs

- **WHEN** le joueur 2 appuie sur START pendant l'ouverture d'un combat à deux joueurs
- **THEN** le passage au combat commence, et aucun combattant n'agit avant sa fin

#### Scenario: Joueur 2 contre l'IA

- **WHEN** la deuxième manette appuie sur START pendant l'ouverture d'un combat contre l'IA
- **THEN** rien ne se passe

### Requirement: Pause

Pendant le combat, START SHALL arrêter le combat, ses animations, ses sons et sa musique. Un nouvel appui SHALL reprendre exactement où le combat s'est arrêté. Les manettes qui peuvent arrêter le combat SHALL être celles qui peuvent le lancer ; dans le menu de pause, les deux manettes SHALL être acceptées, comme dans les autres menus.

Preuve : 0x80062B5C. Niveau : CERTAIN pour le bouton ; arrêt de la musique : choix du projet.

#### Scenario: Pause pendant un K.-O.

- **WHEN** un joueur met en pause dix secondes au milieu d'un K.-O.
- **THEN** le K.-O. dure 3,21 secondes hors pause

### Requirement: Menu de pause

En pause, l'écran SHALL montrer « PAUSE » et un menu : reprendre, recommencer, retourner au choix des combattants.

Preuve : dessin « PAUSE » d'`OV_CHR_A.B` ; menu : choix du projet.

#### Scenario: Recommencer

- **WHEN** un joueur choisit de recommencer
- **THEN** un combat neuf commence avec la même configuration, et le temps n'est plus arrêté

### Requirement: Moments sans pause

La pause ne SHALL pas être possible pendant l'ouverture, le passage au combat, une super attaque ou la fin.

Preuve : drapeaux 0x88000008 à 0x80062B5C. Niveau : CERTAIN, sauf la fin, choix du projet.

#### Scenario: Pendant une super attaque

- **WHEN** un joueur appuie sur START pendant une super attaque
- **THEN** rien ne se passe

### Requirement: Déroulement d'un K.-O.

Quand la santé d'un combattant arrive à 0, tous les combattants SHALL être suspendus pendant 3,21 secondes. Le vaincu SHALL clignoter de 2,06 à 2,96 secondes, s'éclaircir à partir de 2,41 secondes, puis disparaître. Un éclair blanc SHALL monter de 2,51 à 3,01 secondes, jusqu'au blanc complet. Le combat SHALL ensuite reprendre s'il reste un combattant dans chaque équipe.

Preuve : 0x8005A688, 0x80056C64 (64 pas ; clignotement de 23 à 5, éclaircissement sous 17), 0x80042054 (éclair). Niveau : CERTAIN.

#### Scenario: Même durée à toute cadence

- **WHEN** un K.-O. se déroule à 30, 60 ou 144 mises à jour par seconde
- **THEN** le vaincu disparaît après 3,21 secondes, à une mise à jour près

### Requirement: K.-O. simultanés

Deux combattants vaincus à 0,05 seconde au plus l'un de l'autre SHALL être vaincus ensemble, dans une seule séquence. Le résultat ne SHALL dépendre ni de l'ordre des places ni de la cadence.

Preuve : choix du projet ; 0,05 seconde est un pas du jeu.

#### Scenario: Échange de coups

- **WHEN** deux combattants tombent à 0,03 seconde d'écart, à 30 ou 144 mises à jour par seconde
- **THEN** ils disparaissent ensemble

### Requirement: Victoire et départage

Une équipe SHALL gagner quand tous les combattants adverses sont vaincus. Si les deux équipes tombent ensemble, celle que POWER BALANCE favorise SHALL gagner. Si la jauge est exactement à 0, l'équipe 1 SHALL gagner.

Preuve : fin à 0x8005A5B0 ; départage : choix du projet. Niveau : CERTAIN pour la victoire.

#### Scenario: Derniers combattants ensemble

- **WHEN** les deux derniers combattants tombent ensemble avec une jauge à −1200
- **THEN** l'équipe 2 gagne

### Requirement: Fin du combat

Après le dernier K.-O., le combat SHALL s'arrêter et transmettre, une seule fois, l'équipe gagnante et la configuration. L'écran de fin et la revanche appartiennent à la partie F.

Preuve : résultat rendu à 0x800578E0. Niveau : CERTAIN.

#### Scenario: Dernier K.-O.

- **WHEN** le dernier combattant de l'équipe 1 a disparu
- **THEN** le résultat nomme l'équipe 2, et aucun ordre ni aucun apport n'est plus pris en compte

### Requirement: Fondus du combat

À l'ouverture d'un combat, l'image SHALL sortir du noir en 1,60 seconde, même si START arrive avant. Après la fin du dernier K.-O., l'image SHALL aller au noir en 1,60 seconde ; le résultat SHALL être transmis à la fin de ce fondu.

Preuve : 0x80042184 et 0x80062458 (ouverture), 0x800292CC et 0x800292E8 (fin), 32 pas chacun ; captures du jeu. Niveau : CERTAIN.

#### Scenario: Fin d'un combat

- **WHEN** le dernier K.-O. se termine à 30, 60 ou 144 mises à jour par seconde
- **THEN** l'écran est noir après 1,60 seconde, puis l'écran de résultat s'ouvre

### Requirement: Musique du combat

Chaque combat SHALL jouer en boucle une musique tirée au hasard parmi les séquences 8 à 15. Les fichiers ont déjà le volume du combat : le niveau SHALL être de 1 pendant le combat et de 0,43 pendant l'ouverture. Pendant une super attaque, elle SHALL laisser la place à la scène, puis reprendre.

Preuve : 0x8005D6EC ; volumes 54 et 82 sur 127. Niveau : CERTAIN pour le tirage et les volumes.

#### Scenario: Tirage

- **WHEN** on lance de nombreux combats
- **THEN** les huit musiques sont jouées, et aucune autre

### Requirement: Changements de volume

Le volume de la musique SHALL monter en 0,80 seconde au lancement, et descendre à 0 en 2 secondes au départ d'une super attaque. Après le dernier K.-O., il SHALL descendre à 0 en 0,80 seconde.

Preuve : rampes de 16 et 40 pas, 0x8005E1EC ; mesurées dans le jeu. Niveau : CERTAIN.

#### Scenario: Lancement

- **WHEN** un joueur lance le combat
- **THEN** le niveau passe de 0,43 à 1 en 0,80 seconde

### Requirement: Même combat à toute cadence

Les règles SHALL donner le même gagnant, la même jauge et les mêmes durées à 30, 60 et 144 mises à jour par seconde, pour les mêmes événements aux mêmes instants.

#### Scenario: Combat rejoué

- **WHEN** la même suite d'événements datés est jouée aux trois cadences
- **THEN** le gagnant et la suite des combattants actifs sont identiques, et la jauge est la même à 1 unité près
