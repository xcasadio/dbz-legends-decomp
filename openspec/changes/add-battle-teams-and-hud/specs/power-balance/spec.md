## Purpose

Décrit la jauge POWER BALANCE, partagée par les deux équipes : ce qui la fait bouger, et la super attaque qu'elle déclenche.

## ADDED Requirements

### Requirement: Valeur de la jauge

POWER BALANCE SHALL commencer à 0 et rester entre −30000 et +30000. Un apport de l'équipe 1 SHALL l'augmenter, un apport de l'équipe 2 SHALL la diminuer. Le montant de chaque apport vient des règles de combat.

Preuve : 0x80055F94 ; apports à 0x8004E108. Niveau : CERTAIN.

#### Scenario: Apports opposés

- **WHEN** l'équipe 1 apporte 666, puis l'équipe 2 apporte 666, à trois contre trois
- **THEN** la jauge revient à 0

### Requirement: Avantage à l'équipe la moins nombreuse

Les apports de l'équipe la moins nombreuse SHALL être multipliés par 1,25 à un contre trois, par 2 à deux contre trois et par 1,5 à un contre deux. À nombre égal, ils ne SHALL pas changer.

Preuve : 0x80055FE4 à 0x80056274. Niveau : CERTAIN.

#### Scenario: Deux contre trois

- **WHEN** l'équipe 1 a deux combattants, l'équipe 2 en a trois, et que chacune apporte 600
- **THEN** la jauge monte de 600

### Requirement: Jauge gelée

Pendant l'ouverture, un K.-O., une super attaque et la pause, la jauge ne SHALL pas bouger. Un apport reçu à ce moment SHALL être perdu.

Preuve : drapeaux 0x18000008 à 0x80055F94. Niveau : CERTAIN ; l'ouverture n'a pas d'apport, personne n'y recevant d'ordre.

#### Scenario: Apport pendant un K.-O.

- **WHEN** un apport arrive pendant un K.-O.
- **THEN** la jauge garde sa valeur, et l'apport ne compte pas ensuite

### Requirement: Déclenchement de la super attaque

Quand la jauge atteint une limite, le combattant actif de l'équipe favorisée SHALL lancer une super attaque sur sa cible. Les autres combattants SHALL être suspendus et tous les enchaînements remis à zéro. Si une santé est à 0 au même moment, le K.-O. SHALL se terminer d'abord. La super attaque SHALL ensuite partir si le combat n'est pas fini.

Preuve : 0x800563F8, 0x8005CF78. Niveau : CERTAIN.

#### Scenario: Jauge pleine

- **WHEN** la jauge atteint +30000
- **THEN** une seule super attaque est demandée, pour le combattant actif de l'équipe 1

#### Scenario: Jauge pleine et K.-O.

- **WHEN** le même coup remplit la jauge et met un adversaire à 0, et qu'il reste un adversaire
- **THEN** le K.-O. se termine, puis la super attaque part

### Requirement: Retour après la super attaque

À la fin de la super attaque, la jauge SHALL revenir à 0 et les deux équipes SHALL repartir ensemble. Une santé tombée à 0 SHALL alors suivre le K.-O. normal. Tant que les scènes n'existent pas, la super attaque SHALL être une pause d'une seconde ; elle SHALL appliquer les dégâts, le ki et les places de la scène choisie.

Preuve : 0x800565FC. Niveau : CERTAIN pour la jauge et le K.-O. ; départ commun et pause d'une seconde : choix du projet.

#### Scenario: Cible vaincue par la scène

- **WHEN** la super attaque met la santé de la cible à 0
- **THEN** la jauge est à 0 et le K.-O. commence
