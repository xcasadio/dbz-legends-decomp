## Purpose

Permettre à la manette, à l'IA, aux attaques de ki, aux super attaques et aux règles d'équipe de partager le même combat sans se connaître.

## ADDED Requirements

### Requirement: Source d'ordres interchangeable

Un combattant SHALL recevoir ses ordres d'une source. La manette, l'IA et une source vide SHALL produire les mêmes ordres, exprimés en intentions et non en boutons. Changer de source pendant un combat SHALL ne changer ni l'état, ni l'attaque en cours, ni le ki.

Preuve : `SelectFighterCommand` 0x80049F54. Niveau : CERTAIN.

#### Scenario: Du joueur à l'IA

- **WHEN** la source d'un combattant change pendant un lourd
- **THEN** le lourd continue, et l'ordre suivant vient de la nouvelle source

#### Scenario: Même ordre, même résultat

- **WHEN** deux sources différentes donnent les mêmes ordres dans la même situation, avec le même tirage
- **THEN** les deux combats sont identiques

### Requirement: Situation lisible

Une source d'ordres SHALL pouvoir lire, sans la modifier, la situation des deux combattants, les ordres permis et l'attaque qui arrive avec le temps avant l'impact.

#### Scenario: Attaque qui arrive

- **WHEN** l'adversaire commence la frappe d'un lourd à portée
- **THEN** la situation donne sa sorte et un temps avant l'impact qui diminue jusqu'à 0

### Requirement: Événements du combat

Le combat SHALL annoncer : ordre demandé, attaque commencée et finie, tirs demandés, coup porté, coup gardé, coup contré, apport à la jauge, réaction commencée et finie, compteur changé, coéquipier appelé, K.-O. Chaque fait SHALL être annoncé une seule fois, dans l'ordre où il arrive, à toute cadence d'affichage.

#### Scenario: Coup porté

- **WHEN** un lourd touche
- **THEN** un seul coup porté est annoncé, avec l'attaquant, la cible, la sorte, la réaction, la position et le compteur, puis un seul apport à la jauge

#### Scenario: Coup gardé

- **WHEN** un lourd est gardé
- **THEN** un coup gardé est annoncé, sans coup porté ni apport à la jauge

### Requirement: Règle commune des coups

Un projectile SHALL passer par la même règle de touche que les coups. Il SHALL faire reculer sa cible. Si elle a l'aura ou donne un coup léger, il SHALL être dévié, sans effet ni apport à la jauge.

Preuve : `FUN_8004ee48` 0x8004EE48, `FUN_8004d574` 0x8004D574. Niveau : CERTAIN.

#### Scenario: Projectile contre l'aura

- **WHEN** un projectile touche un combattant qui a l'aura
- **THEN** il est dévié : aucun coup n'est annoncé, rien ne va à la jauge, et la cible continue son action

### Requirement: Santé et K.-O.

La santé SHALL commencer à 1600 et ne baisser que sur demande d'une autre partie du combat. À 0, un seul K.-O. SHALL être annoncé et le combattant SHALL rester à terre.

Preuve : écritures de la santé en 0x80059650, 0x8005A64C, 0x8005A7C4 et 0x80036BB4 ; K.-O. 0x8005A688 ; mesuré. Niveau : CERTAIN.

#### Scenario: Coups seuls

- **WHEN** un combattant reçoit cent coups
- **THEN** sa santé est toujours 1600

#### Scenario: Santé vidée

- **WHEN** une scène enlève plus que la santé restante
- **THEN** la santé est 0, un seul K.-O. est annoncé, et le combattant n'accepte plus d'ordre

### Requirement: Combat suspendu

Quand le combat est suspendu, aucun temps ne SHALL passer pour les attaques, les réactions, l'étourdissement et le compteur.

#### Scenario: Scène pendant une projection

- **WHEN** le combat est suspendu 5 s pendant une projection
- **THEN** la projection reprend où elle en était
