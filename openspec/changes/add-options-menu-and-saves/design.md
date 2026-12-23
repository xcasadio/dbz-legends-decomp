# Design

## Context

- L'écran Options d'origine est une boucle bloquante qui déplace des sprites image par image. Constats, preuves et niveaux : [`docs/OPTIONS_AND_SAVE_STUDY.md`](../../../docs/OPTIONS_AND_SAVE_STUDY.md) (« l'étude » ci-dessous).
- ADR-0002 : les menus sont des écrans d'interface pilotés par les données, et un besoin manquant devient d'abord un changement CasaEngine.
- Le projet généré n'a pas de DLL de jeu. Les écrans en données n'ont ni condition, ni accès aux réglages ou aux sauvegardes (étude, §4).

## Goals / Non-Goals

**Goals:**
- Un écran Options et un écran des touches fidèles aux images, positions, textes et règles du jeu.
- Des réglages déclarés en données, retrouvés au lancement suivant.
- Aucune valeur du jeu recopiée à la main.

**Non-Goals:**
- Recréer la boucle, les tampons ou la carte mémoire de la PSX.
- Appliquer la difficulté ou les touches au combat, qui n'existe pas encore.

## Decisions

Chaque décision est vérifiée contre la règle « moteur moderne ». Un numéro Q renvoie aux décisions de l'auteur du 2026-12-23, en tête de `proposal.md`. Les décisions 2 et 3 sont enregistrées dans l'ADR-0003.

1. **Deux écrans en données, sans DLL de jeu (Q3).** `Screens/options.uiscreen` et l'écran des touches (décision 7), écrits par les types du moteur comme l'écran titre. Autre choix : une sous-classe de `XamlUIScreenBase` avec un modèle de vue ; elle perdrait `ui_commands`, `focus_wrap` et `input_commands`. *Règle : usage normal des features du moteur.*

2. **Les réglages sont des données déclarées par le projet.** Avec `add-user-settings`, le projet déclare :

   | Réglage | Valeurs | Défaut | Source |
   |---|---|---|---|
   | `audio.output` | `stereo`, `mono` | `stereo` | `0x801FF01E` |
   | `game.difficulty` | `normal`, `super`, `potara` | `normal` | `0x801FF01C` |
   | `input.player1`, `input.player2` | affectation des 11 boutons | celle du jeu | `0x801FF020`, `0x801FF03C` |

   Les noms remplacent les nombres du jeu. *Règle : équivalent des réglages utilisateur d'Unreal ou de Godot.*

3. **Réglages et parties sont séparés (Q2).** Les déblocages et la progression iront dans une sauvegarde de partie (`SaveGameService`), dans un autre changement. *Règle : séparation habituelle ; aucun enregistrement de 128 octets ni somme XOR n'est repris.*

4. **Un changement s'applique tout de suite ; seul セーブ l'écrit (Q1).** ロード remplace tous les réglages par ceux du fichier. Au démarrage, les réglages sont lus avant le premier écran ; sans fichier, les défauts servent et rien ne s'affiche. *Règle : le moteur garde les valeurs, l'écran ne fait que demander.*

5. **Les lignes utilisent un sélecteur du moteur.** `add-ui-screen-settings-binding` lie la ligne à un réglage : gauche et droite changent la valeur, en boucle. Le choix 1P/2P et le choix セーブ/ロード sont des états de l'écran, non enregistrés, gardés pendant la session comme la dernière ligne choisie (`default_focus` est fixe aujourd'hui). 2P n'est accessible que si une deuxième manette est branchée. Chaque choix porte sa propre commande : セーブ ou ロード, écran des touches de 1P ou de 2P. *Règle : une feature générique, sans nom ni cas propre à ce jeu.*

6. **L'enregistrement donne un résultat, et chaque résultat a sa commande (Q7).** Réussi : retour à l'écran. Absent, illisible ou erreur d'écriture : un panneau modal avec l'image du message, fermé par Annuler. Les panneaux « en cours » restent 0,5 s et 0,25 s : ce sont des durées de lecture, pas une attente du disque.

7. **Les touches passent par la couche joueur de `add-runtime-input-rebinding` (Q4).** Un `.buttonsMapping` de jeu contient les actions et les boutons par défaut. L'écran existe en deux fichiers, `button_config_1p.uiscreen` et `button_config_2p.uiscreen`, générés par le même code : un écran en données ne reçoit pas de paramètre. L'écran échange deux affectations ; un échange ne laisse ni doublon ni action sans bouton. Droite, Gauche et Start ne sont pas proposés. Une ligne ajoutée remet les touches du joueur choisi à leurs défauts. Les touches de l'interface sont dans un autre mapping, que le joueur ne peut pas changer : il ne peut donc pas se bloquer hors du menu.

   Écarts voulus avec le jeu, pris à la réalisation (5.2) pour rester sur les features normales du moteur :
   - l'écran est modal au-dessus d'Options : les valeurs d'Options disparaissent sous un fondu du décor au lieu de glisser ;
   - une ligne a une couleur de focus fixe : le trait de la ligne choisie reste bleu et celui de la ligne prise est jaune, là où le jeu échange les deux couleurs ;
   - pendant un échange, les deux lignes sortent et rentrent par la gauche (le jeu envoie la seconde à droite), et le trait de la ligne prise disparaît dès le début ;
   - la première ligne est déjà claire pendant l'entrée ;
   - toutes les manettes de l'interface agissent sur l'écran, pas seulement celle du joueur réglé ;
   - la ligne 初期設定 n'existe pas dans le jeu ;
   - la manette finit l'entrée à l'échelle 1, d'où part la sortie ; le jeu s'arrête à 4168/4096, parce que son pas ne divise pas la distance (« OK audit » de l'auteur, 2026-12-23) ;
   - la manette tourne dès le début de l'entrée, et 1P et les traits apparaissent dès que tout est en place. Le jeu a là une, une et deux images de retard, qui viennent de l'ordre de son code et non de l'animation : l'angle est mis à jour après l'affichage (`0x8002C76C`), et `BuildButtonConfigScreen` attend une image de plus après sa boucle (`0x8002C780`) avant que `FUN_80028B38` pose 1P, puis les traits (même « OK audit ») ;
   - le titre, les libellés et les lignes partent en même temps que l'en-tête, à l'entrée comme à la sortie ; le jeu a là 1,5 et 0,5 image de retard. Ce n'est pas une cascade voulue : les quatre mouvements sont dans la même branche (`0x8002C320`), dont la première image montre le compteur à 0 et la deuxième n'a que le petit pas, parce que le pas rapide est sauté une fois (`0x8002C694`) ; à la sortie, la première image n'a que le petit pas (`0x8002C898`, avant `0x8002CBC4`). L'entrée et la sortie durent donc chacune 32,5 images.

8. **Mono (Q5).** `audio.output` pilote le réglage de mixeur de `add-audio-mono-output`, avec effet immédiat. Les volumes `7F/08` et `3F` du CD ne sont pas repris : ils règlent le mélange de la puce audio.

9. **Tout est en secondes.** Entrée et sortie de l'écran : `n / cadence`, avec `n` mesuré et une cadence de 59,826 images/s (étude, §1.4). Les courbes deviennent des glissements et des échelles ; la sortie, dont les pas ne sont pas réguliers, est rendue par des images clés en temps. La répétition des directions devient un délai et un intervalle en millisecondes dans le mapping de l'interface.

10. **Les constantes sont lues dans les exécutables, avec contrôle.** Même méthode que `TitleExeConstants` : positions, tailles, tables et défauts viennent de `SELECT.EXE` et `SLPS_003.55`, et une instruction inattendue arrête la conversion.

11. **Un seul lecteur de `USAGI.B`.** La lecture passe de `USAGI_B_View` à `PsxFormats` (`UsagiBLoader`), utilisée par le viewer et le convertisseur, comme `TitleBLoader`. La table des 19 entrées est lue dans `SELECT.EXE` à `0x8004F380`.

12. **Pas de son de navigation.** Le jeu n'en a pas (étude, §1.6). La musique est un `.sound` streamé en boucle.

13. **Entrée provisoire (Q9).** La sortie de l'écran titre ouvre Options, et Annuler y ramène. Le lien est isolé dans une seule commande, pour être remplacé sans toucher à l'écran.

14. **Le libellé 初期設定 est une image (Q11).** Le convertisseur dessine seulement 初 et 期, en pixels tirés de Yuji Boku ; le reste vient du libellé du jeu. La police (8,5 Mo) n'est pas embarquée. Autre choix : livrer la police et dessiner le texte à l'exécution ; plus lourd, et le trait ne serait pas celui des autres libellés. La SIL OFL demande le copyright et la licence avec la police, pas avec une image faite avec elle ; ils sont livrés quand même, dans `Licenses/YujiBoku-OFL.txt` de chaque projet généré. *Règle : une image d'interface ordinaire.*

15. **Images entières (« OK audit » de l'auteur, 2026-12-23).** La dernière ligne et la dernière colonne d'un dessin ne sont plus retirées parce que la console ne les affichait pas ; elles le sont seulement si elles montrent un défaut. Place et échelle d'un pixel ne changent pas. Décidé à la main, sans critère automatique, sur les pixels des images décodées ; un test garde ces comptes, avec un contrôle deux texels plus loin, où le dessin voisin apparaît :

   | Image | Dernière colonne | Dernière ligne | Décision |
   | --- | --- | --- | --- |
   | `menu-logo` | 3 pixels : le bout du contour du Z | vide ; le dessin voisin commence deux lignes plus bas | 160x40 entier (avant : 159x39) |
   | `buttons-gamepad` | vide | vide | 128x80 entier (avant : 127x79) ; rien ne change à l'œil, mais le cadre et le pivot sont exacts |
   | `menu-band` | 240 pixels, tous du dessin | 59 pixels, tous du dessin | déjà entière, 59x240 |
   | libellés, valeurs et actions | — | — | déjà entiers : le jeu les dessine texel pour texel, et la comparaison à ses captures ne montre aucun pixel étranger |

   Le contour du Z continue deux texels après la largeur que le jeu donne au logo ; ils tomberaient hors de l'écran, dont le logo touche le bord droit.

## Risks / Trade-offs

- **Quatre changements moteur avant l'écran complet** → les tâches sont ordonnées pour livrer d'abord les images et l'écran sans réglages.
- **Les libellés d'action supposent un combat qui n'existe pas** → le mapping est généré et testé seul ; le combat s'y branchera.
- **ロード ne rend plus les déblocages** → conséquence voulue de la décision 3, acceptée par l'auteur (Q2).
- **La couche de touches et le mapping de l'interface peuvent se gêner** → les deux mappings sont séparés, et un test le vérifie.

## Migration Plan

Rien à migrer : aucun projet généré n'a encore de réglages. Le projet se régénère entièrement par le convertisseur.

## Open Questions

Aucune.
