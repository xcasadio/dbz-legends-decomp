## Purpose

Diriger les combattants qu'aucun joueur ne dirige, adversaires et coéquipiers, avec le caractère que DRAGON BALL Z LEGENDS donne à chaque personnage et à chaque difficulté.

## ADDED Requirements

### Requirement: Mêmes ordres que le joueur

L'IA SHALL agir seulement par les ordres qu'un joueur peut donner, soumis aux mêmes règles de ki, d'état et de distance. Elle ne SHALL modifier directement ni la position, ni le ki, ni la santé.

Preuve : `SelectFighterCommand` 0x80049F54, `SelectAiFighterCommand` 0x80023890. Niveau : CERTAIN.

#### Scenario: Ki insuffisant

- **WHEN** l'IA demande une attaque que son ki ne permet pas
- **THEN** le combat la refuse comme pour un joueur, et l'IA décide de nouveau

### Requirement: Combattants dirigés

L'IA SHALL diriger tout combattant en jeu qu'aucun joueur ne dirige. Quand un joueur prend ou quitte un combattant, l'IA SHALL s'arrêter ou reprendre aussitôt.

Preuve : 0x80049F54. Niveau : CERTAIN.

#### Scenario: Un joueur

- **WHEN** un joueur commence un combat à trois contre trois
- **THEN** l'IA dirige cinq combattants : deux coéquipiers et trois adversaires

#### Scenario: Démonstration

- **WHEN** aucun joueur ne participe
- **THEN** l'IA dirige les six combattants

### Requirement: Avance au contact

Quand l'IA choisit d'avancer alors que son combattant est déjà devant sa cible, l'avance SHALL être tenue pour terminée, et non pour refusée. L'IA SHALL alors attendre son délai de réaction, puis choisir de nouveau. Elle ne SHALL pas suivre une cible qui s'éloigne avant ce nouveau choix.

Preuve : `ApplyFighterCommandState` 0x8004A638, script de l'état 2 à 0x80102100 (but atteint à 0x80102194, retour à l'état 0 à 0x8010206C). Niveau : CERTAIN, relu dans l'émulateur.

#### Scenario: Avance choisie au contact

- **WHEN** l'IA, à 25 unités de sa cible, choisit d'avancer et que rien ne la touche
- **THEN** elle choisit de nouveau après son délai de réaction, de la même façon à 30, 60 et 144 images par seconde

### Requirement: Profils lus dans VS.EXE

Le convertisseur SHALL écrire un profil pour chacun des 38 personnages et chacune des trois difficultés, avec des durées en secondes. Il SHALL s'arrêter avec un message qui nomme la table et l'adresse si une valeur sort des limites attendues.

Preuve : 0x800807A4, 0x80080204 à 0x800802C4, 0x80080A38. Niveau : CERTAIN pour les valeurs, PROBABLE pour le rangement par 38.

#### Scenario: Personnage 1 en Normal

- **WHEN** on lit le profil du personnage 1 en Normal
- **THEN** son délai de réaction au repos est de 0,35 s et sa chance d'esquiver de 10 %

#### Scenario: Personnage 1 en Super

- **WHEN** on lit le profil du personnage 1 en Super
- **THEN** c'est celui de l'entrée 38 de la table, comptée depuis 0, et non celui de l'entrée 37

### Requirement: Choix selon la distance

Au repos, après son délai de réaction, l'IA SHALL tirer son action selon les chances de son profil pour la distance de sa cible : proche sous 48 unités, moyenne sous 96, lointaine sous 512, très lointaine au-delà. Un écart de hauteur de 25 unités ou plus, à distance proche ou moyenne, SHALL utiliser les chances de la distance lointaine.

Preuve : 0x80024C78 et fonctions suivantes. Niveau : CERTAIN.

#### Scenario: Variante la plus forte, de près

- **WHEN** l'IA a la variante proche numéro 0, assez de ki, et une cible à 40 unités qui ne fait rien
- **THEN** sur un grand nombre de tirages, elle frappe dans 73 % des cas, tire dans 7 % et lance une attaque de projection dans 20 %

### Requirement: Garde

À distance proche ou moyenne, quand sa cible attaque, l'IA SHALL d'abord tirer sa chance de garder. Elle SHALL tenir une garde au moins 0,5 seconde.

Preuve : colonnes 3 des tables 0x8008024C et 0x80080264. Niveau : CERTAIN.

#### Scenario: Garde de la variante la plus forte

- **WHEN** l'IA a la variante proche numéro 0 et que sa cible attaque à 40 unités
- **THEN** elle se met en garde dans 50 % des tirages

### Requirement: Gestion du ki

Sous le seuil de ki de son profil, l'IA SHALL chercher à recharger : tout de suite si sa cible est épuisée ou lointaine, sinon après s'être éloignée. Elle SHALL charger jusqu'à la réserve pleine, sauf si elle est touchée. Elle SHALL couper son aura selon les seuils et les chances de son profil.

Preuve : 0x8002575C, tables 0x80080234 à 0x80080294. Niveau : CERTAIN.

#### Scenario: Recul pour charger

- **WHEN** le ki de l'IA passe sous son seuil et que sa cible est proche et en état d'agir
- **THEN** elle recule 1,0 seconde, puis charge

### Requirement: Enchaînements

Quand son attaque touche, l'IA SHALL décider de continuer selon la chance de son profil pour la longueur de l'enchaînement, puis choisir la suite selon l'attaque précédente. Elle ne SHALL demander que des suites permises par les règles du combat.

Preuve : tables 0x800802AC et 0x800802C4, fonction 0x800261EC. Niveau : CERTAIN.

#### Scenario: Enchaînement long

- **WHEN** l'IA a la variante d'enchaînement numéro 0
- **THEN** elle continue dans 90 % des cas après le premier coup, et dans 50 % des cas à partir du neuvième

### Requirement: Esquive et contre

Touchée par une attaque de projection ou de ruée, l'IA SHALL pouvoir esquiver si elle a au moins 2000 de ki, après le délai et selon la chance de son profil. L'esquive SHALL partir vers le haut, la gauche ou la droite, à chances égales. L'IA SHALL pouvoir contrer une attaque de projection selon une autre chance du profil.

Preuve : table 0x80080204, 0x80025DC4, 0x80025F38. Niveau : CERTAIN.

#### Scenario: Sans ki

- **WHEN** l'IA est projetée avec 1900 de ki
- **THEN** elle n'esquive jamais

### Requirement: Alerte contre les répétitions

L'IA SHALL retenir les dernières actions de sa cible et les dernières façons dont elle a été touchée. Face à une répétition, elle SHALL avoir 30, 40 ou 50 % de chances, en Normal, Super ou Potara, de passer en alerte pendant 8, 5 ou 6 secondes. En alerte, elle SHALL utiliser le profil d'alerte.

Preuve : `SelectAiFighterCommand` 0x80023890, profil 0x80080A38. Niveau : CERTAIN.

#### Scenario: Coups répétés

- **WHEN** cinq des huit dernières actions de la cible sont des coups, en Normal
- **THEN** l'IA passe en alerte dans 30 % des cas, et oublie alors cette série

#### Scenario: Projections répétées

- **WHEN** cinq des huit dernières actions de la cible sont des projections, en Potara
- **THEN** l'IA esquive dans 50 % des cas, quel que soit son profil

### Requirement: Habitudes du joueur

Face à un combattant dirigé par un joueur, l'IA SHALL esquiver et contrer plus souvent une attaque enchaînée, si elle est l'une des deux dernières que ce joueur a enchaînées contre elle : 10, 15 ou 20 points de plus pour l'esquive, et 25, 35 ou 45 pour le contre, en Normal, Super ou Potara.

Preuve : 0x80025F38. Niveau : CERTAIN pour les valeurs.

#### Scenario: Attaque déjà vue

- **WHEN** un joueur enchaîne contre l'IA la même projection qu'à son enchaînement précédent, en Potara
- **THEN** la chance de contre de l'IA augmente de 45 points, sans dépasser 100 %

### Requirement: Choix de la cible

Au début, l'IA SHALL viser l'adversaire de même rang, ou l'adversaire actif si ce rang est vide ou KO. Un combattant non actif touché par un autre adversaire SHALL le viser aussitôt, pendant au moins 3 secondes, puis revenir à sa cible dès qu'il est libre de ses mouvements.

Preuve : 0x800575C0, 0x8005769C, 0x8004EE48, 0x8004FA8C. Niveau : CERTAIN.

#### Scenario: Cible vaincue

- **WHEN** la cible d'un combattant dirigé par l'IA est KO
- **THEN** il cesse de l'attaquer et vise l'adversaire actif

### Requirement: Décisions indépendantes de l'affichage

Les délais et les fréquences de décision de l'IA SHALL être les mêmes à 30, 60 et 144 images par seconde.

#### Scenario: Trois fréquences

- **WHEN** on simule la même situation pendant dix minutes de jeu à 30, 60 et 144 images par seconde
- **THEN** la part de chaque action et le délai moyen avant d'agir sont égaux, à l'erreur statistique près

### Requirement: Décisions reproductibles

Avec la même graine, la même suite de situations et le même temps écoulé, l'IA SHALL prendre les mêmes décisions.

#### Scenario: Même graine

- **WHEN** on rejoue un combat IA contre IA avec la même graine et le même pas de temps
- **THEN** la suite des ordres et le résultat sont identiques

### Requirement: Combat complet sans affichage

Un combat IA contre IA SHALL pouvoir se jouer sans fenêtre, sans son et plus vite que le temps réel, pour tous les personnages et toutes les difficultés.

#### Scenario: Tous les personnages

- **WHEN** on lance la série de combats qui couvre les 38 personnages et les trois difficultés
- **THEN** chaque combat se termine par une victoire ou à la limite de temps de l'essai, sans exception ni ordre inconnu
