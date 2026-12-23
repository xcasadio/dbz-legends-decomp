# Design

## Context

- Le menu d'origine est une suite de boucles bloquantes qui déplacent des sprites. Constats, preuves et niveaux : [`docs/MODE_SELECT_STUDY.md`](../../../docs/MODE_SELECT_STUDY.md) (« l'étude » ci-dessous).
- ADR-0002 : les menus sont des écrans d'interface pilotés par les données. Le projet généré n'a pas de DLL de jeu.
- Avant ce changement, le projet a un seul monde, `TitleScreen.world`, vide et noir. Titre et Options s'y ouvrent l'un après l'autre.
- Dans un écran en données, il y a une seule commande d'ouverture et une seule ligne choisie au départ, et aucune condition.

## Goals / Non-Goals

**Goals:**
- Un menu fidèle aux images, positions et mouvements du jeu.
- Le titre, le menu et Options reliés comme dans le jeu, avec la musique.
- Aucune valeur du jeu recopiée à la main. Le groupe de quatre images et les deux images par niveau de l'éclair n'ont pas d'instruction à lire : le code du jeu écrit chaque image l'une après l'autre.

**Non-Goals:**
- Recréer les boucles, l'absence d'effacement de l'écran ou les temps de chargement du disque.
- Préparer les écrans de combat au-delà d'une ligne prête à recevoir une commande.

## Decisions

Chaque décision est vérifiée contre la règle « moteur moderne ». Un numéro Q renvoie aux décisions de l'auteur du 2026-12-23, dans `proposal.md`.

1. **Un monde pour les menus, `MainMenu.world`.** Il est noir, avec une caméra 2D et une entité qui porte la musique. Le menu de mode et Options s'y ouvrent ; le titre garde son monde. Start sur le titre utilise `change_world`, qui conserve le noir du fondu. Autre choix : tout garder dans un monde ; la musique jouerait alors sur le titre. *Règle : une scène par contexte, comme dans Unity ou Godot.*

2. **La musique est un composant du monde.** `SoundEmitterComponent` joue `menu-music` au démarrage. Elle continue dans Options, qui est dans le même monde, et s'arrête quand on quitte ce monde. Autre choix : des actions d'écran pour lancer et arrêter une musique ; écarté par l'auteur (Q13 de `add-options-menu-and-saves`). *Règle : source audio de scène habituelle, sans ajout au moteur.*

3. **Le monde ouvre son premier écran par une cinématique de démarrage.** `startup_cutscene_asset_id` désigne une `.cutscene` d'une action `OpenScreen`. `FirstScreenName` reste le titre. Autre choix : une DLL de jeu ; inutile. *Règle : feature prévue pour cela par le moteur.*

4. **Deux écrans pour le même menu.** `mode_select` joue l'entrée complète et choisit Zキャンペーン. `mode_select_return` joue l'entrée courte et choisit オプション ; Options y revient. Le même code écrit les deux, comme prévu pour `button_config_1p` et `button_config_2p`. Autre choix : une commande « au retour » dans le moteur ; un besoin réel mais qui n'est pas nécessaire ici. Quand d'autres lignes auront un écran, la mémoire de ligne de `add-ui-screen-settings-binding` pourra éviter un écran par ligne. *Règle : aucun contournement, deux assets ordinaires.*

5. **Une ligne est un bouton ; la ligne choisie est montrée par des marqueurs.** L'image sombre est toujours là. L'image claire et le portrait sont des `focus_markers` de la ligne, que le moteur montre ou cache. La boucle vient de `focus_wrap`. Zキャンペーン et VSバトル n'ont pas de commande (Q1). *Règle : navigation standard du moteur.*

6. **L'entrée est une suite d'animations en secondes.** Les mouvements réguliers deviennent des glissements linéaires : les paliers de 4 images du jeu (un grand pas, trois petits) sont lissés ; l'écart avec le jeu reste sous 9 px, et le départ et l'arrivée sont à la même image. Le mur de bandes est un groupe qui se répète tous les 59 px. Les copies fixes du titre, des lignes et du panneau sont des images qui apparaissent à leur instant. Le sillage du logo est fait de 10 copies en retard de 1/59,826 s chacune. Le jeu n'efface pas l'écran pendant cette phase, mais cela ne se voit pas (étude, §4.1) : rien n'est à recréer. *Règle : animation d'interface ordinaire, sans tampon d'accumulation.*

7. **L'éclair est un fond blanc de la taille de l'écran, qui s'efface en un fondu continu de 0,134 s** (décision de l'auteur du 2026-12-23, « OK audit »). Le jeu le montre à 4/4, 3/4, 2/4 puis 1/4 de sa lumière, deux images chacun (`flash.level0` à `flash.level3`) : c'est un fondu en paliers, et le convertisseur vérifie que les paliers sont réguliers. L'image du jeu est blanche unie et opaque : ni image, ni voile de transition du moteur, qui sert aux passages d'écran. Les bandes et les copies partent quand le blanc est entier ; le fondu découvre donc le menu au repos. *Règle : animation d'opacité ordinaire.*

8. **Les boules suivent des images clés en temps.** Chaque boule est un groupe (boule et étoiles) dont la position suit la trajectoire du jeu. Les clés sont réduites avec une erreur maximale de 0,5 px. La boucle dure 19,156 s, un cycle complet du rayon, et reprend quand toutes les boules sont hors de l'écran. Écart accepté : l'angle n'est pas reporté d'un cycle à l'autre, alors que le jeu ne se répète exactement qu'après environ 575 s. À la sortie, elles s'effacent en fondu : une animation en données ne peut pas repartir d'une position quelconque vers l'extérieur (Q5). *Règle : animation en données, sans script par image.*

9. **La sortie et l'entrée d'Options se suivent (Q5).** Sortie du menu 0,535 s, puis entrée d'Options 0,535 s. Le jeu prend de 0,535 à environ 1,09 s en tout, selon la position des boules. *Règle : un écran se ferme avant que l'autre s'ouvre, comme pour les autres écrans du projet.*

10. **Le titre a deux commandes au lieu d'une.** Start : fondu, puis `change_world`. Fin du délai : fondu, puis réouverture du titre (Q2). Le lien provisoire vers Options est supprimé. Un test vérifie qu'un seul écran titre reste ouvert.

11. **Constantes et images par les lecteurs existants.** `ModeSelectConstants` lit les constantes du menu dans un fichier à part, avec le même contrôle d'instruction que `SelectExeConstants`, dont il reprend les constantes déjà lues. Les pages viennent de `UsagiBLoader`. Aucun nouveau lecteur. Un sprite sans échelle est découpé en entier ; le logo, à l'échelle `0xFEE/0x1000`, suit la règle déjà établie pour la manette d'Options.

12. **Le portrait de campagne est celui du palier 0.** Les huit autres viendront avec la progression.

13. **Les images du menu sont entières** (décision de l'auteur du 2026-12-23, « OK audit »). Elles l'étaient déjà : le jeu dessine ces sprites sans échelle, texel pour texel. Bords regardés, famille par famille : le titre, les lignes, la plaque et les portraits finissent sur leur cadre ; le panneau, sur le marbre ; la boule et les étoiles, sur leur contour ou du transparent. Aucun morceau de dessin voisin, aucun trait parasite : rien n'est retiré. Le logo et la bande sont traités avec Options (`add-options-menu-and-saves`).

## Risks / Trade-offs

- [Beaucoup d'images clés pour les boules, dans deux écrans] → réduction à 0,5 px ; la tâche 3.1 note la taille des fichiers.
- [Les animations à plusieurs éléments se désynchronisent] → un test compare les positions à celles du jeu, à des instants choisis, comme pour Options.
- [À la première image d'un nouveau monde, une animation d'interface reçoit tout le temps écoulé depuis le lancement (ADR-0082 de CasaEngine) : l'entrée se terminait aussitôt, constaté dans le lanceur] → l'entrée attend un fondu depuis le noir d'une image, qui suit le temps du jeu. C'est un contournement provisoire, refusé par la règle de l'auteur : la correction du moteur est approuvée, et la tâche 4.3 retire l'attente.
- [L'action `OpenScreen` d'une cinématique ne fait rien dans l'aperçu de l'éditeur] → la recette passe par le lanceur ; l'écran s'ouvre aussi seul dans l'éditeur d'écrans.
- [`ProjectWriter.cs` est aussi modifié par `add-battle-arena-conversion`] → l'écriture du monde est dans un fichier séparé, et `ProjectWriter.cs` ne reçoit que l'appel.

## Migration Plan

Rien à migrer : le projet se régénère entièrement par le convertisseur.
