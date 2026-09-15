/* DbzLegendsTypes -- les enregistrements de VS.EXE, derives de data/VS.EXE.
 *
 * LA SOURCE DE VERITE EST L ARCHIVE GHIDRA DbzLegendsTypes (.gdt). Ce fichier en est
 * le MIROIR TEXTE, tenu a jour parce qu une archive .gdt est binaire et qu un git diff
 * dessus ne dit rien ; ici, un champ qui change se voit.
 *
 * GENERE pour les structures derivees (struct_fields.py --emit-c), ECRIT A LA MAIN pour
 * les syntheses que l outil ne fait pas (les tableaux du contexte, le noeud lu chez
 * CreateTask). Voir docs/tasks/VS_EXE_STRUCTURES.md pour la methode et les controles.
 *
 * Un type deja source depuis l archive se met a jour par parse-c-structure sous son
 * nom ; un type nouveau ne peut etre cree que dans le programme, puis deplace dans
 * l archive a la main.
 */

/* L EN-TETE DE LECTEUR DE FLUX D ANIMATION, partage par tout espace de travail qui joue
 * un flux. Prouve par ses deux fonctions et par qui les appelle :
 *
 *   BindAnimStream (0x80053970) : frame = 0, field_6 = 0, streamPtr = table[index]
 *       (+ streamBase quand l entree est relative, c est-a-dire < 0x80000000)
 *   StepAnimStream (0x800539D0) : frame += 1, puis parcourt le flux depuis streamPtr par
 *       entrees [debut, fin, longueur | opcode] et distribue chaque opcode dont la fenetre
 *       contient frame via la table 0x80083C10 : 26 pointeurs, les 20 AnimStreamOp_* puis
 *       6 natives, et des zeros ensuite. (Ce n est PAS la table de 51 opcodes que
 *       check_vs_dispatch.py verifie : celle-la est g_animStreamDispatchTable, 0x800822F4.)
 *       Au terminateur 0xFFFF : si fin <= frame, frame = 0 (boucle) ; si field_6 == 0,
 *       field_6 = 1.
 *
 * ET LES DEUX RECOIVENT DES COMBATTANTS AUSSI BIEN QUE DES EVENEMENTS : ActivateFighterInSlot
 * fait `BindAnimStream(fighter, *(fighter->characterBank + 0x38), 0); StepAnimStream(fighter)`,
 * et l etape 9.5 d UpdateFighter (FUN_80047688) rappelle StepAnimStream(fighter) chaque frame.
 * C est pourquoi FighterRecord et AttackEventRecord commencent par la meme structure -- et
 * pourquoi le +0x04 du combattant, que le portage appelait animFrameCounter, EST la frame.
 *
 * +0x0C EN FAIT PARTIE, contrairement a ce que j avais d abord ecrit : CreateFighterTask
 * (0x800512CC) y range &+0x10 comme CreateAttackEventTask y range &+0x80. Ce ne sont pas
 * les lecteurs de flux qui l ecrivent, ce sont les createurs. */
struct AnimStreamHeader {
    int      streamBase;            /* +0x00 : ajoute aux pointeurs de flux relatifs */
    ushort   frame;                 /* +0x04 : incremente par StepAnimStream, 0 = flux boucle/fini */
    ushort   field_6;               /* +0x06 : 0 a la liaison, 1 apres le premier terminateur */
    ushort   *streamPtr;            /* +0x08 : le curseur dans le flux */
    void     **vmBindings;          /* +0x0C : la table des variables de VM -- +0x10 chez le
                                       combattant (28 entrees), +0x80 chez l evenement (10) ;
                                       les deux createurs l ecrivent, d ou sa place ici */
};

/* LE BLOC D ANIMATION DE SPRITE, 0x2C octets, lu et ecrit par AnimStreamOp_SelectSpriteFrame (0x800554E8)
 * et AnimStreamOp_AdvanceSpriteFrame (0x8005574C) au travers d une liaison de VM, stream->vmBindings[payload[0]].
 *
 *   combattant          : liaison 3 (binding_1c) -> +0x80 ; le bloc finit a +0xAC (opponentTaskNode), et son
 *                         +0x18 est le +0x98 spriteGroup que dessine DrawFighterSprite
 *   evenement d attaque : liaison 0 (binding_80) -> +0x10 ; le bloc finit a +0x3C (attackerTaskNode), et son
 *                         +0x18 est le +0x28 spriteGroup
 *   taches d effet      : FUN_800437ec et FUN_8003fe98 lient aussi +0x10 en liaison 0 ; PCSX-Redux l a montre
 *                         en combat depuis UpdateHitEffectTask (0x800436D0)
 *
 * Une sequence commence par son nombre d images, puis un triplet d octets par image, qui indexe groupTable,
 * table_04 et table_10 pour donner spriteGroup, field_14 et field_1c. frameDelays donne un octet par image,
 * charge dans delayCountdown. Une entree de table est un decalage a ajouter a streamBase, sauf si elle est
 * deja une adresse (negative). Les noms decrivent la mecanique des deux gestionnaires, rien de plus. Type cree
 * dans le programme (categorie /), a deplacer dans l archive. */
struct SpriteAnimBlock {
    int      *groupTable;           /* +0x00 : indexe par sequence[i*3+1], donne spriteGroup */
    uint     *table_04;             /* +0x04 : indexe par sequence[i*3+2], donne field_14 */
    int      *delayTable;           /* +0x08 : indexe par payload[3] ou l octet d une liaison, donne frameDelays */
    int      *sequenceTable;        /* +0x0C : indexe par payload[2] ou l octet d une liaison, donne sequence */
    uint     *table_10;             /* +0x10 : indexe par sequence[i*3+3], donne field_1c */
    void     *field_14;             /* +0x14 : chez le combattant, +0x94 frameImageBlob */
    int      *spriteGroup;          /* +0x18 : premier argument de DrawSpriteGroup */
    void     *field_1c;             /* +0x1C */
    byte     *frameDelays;          /* +0x20 */
    byte     *sequence;             /* +0x24 */
    byte     sequenceId;            /* +0x28 : payload[2], quand il n est pas lu dans une liaison */
    byte     frameCount;            /* +0x29 = sequence[0] */
    byte     frameIndex;            /* +0x2A */
    byte     delayCountdown;        /* +0x2B : decremente par AdvanceSpriteFrame ; a 0xFF, image suivante */
};

/* LE COMBATTANT, lu chez ses DEUX createurs : CreateFighterTask (0x800512CC, ex-
 * FUN_800512cc) alloue `CreateTask(UpdateFighter, 0, 10, 0x240, 1, ...)` -- 0x240 EST LA
 * TAILLE -- et remplit la table de liaisons, les bornes, les noeuds ; ActivateFighterInSlot
 * (0x80027340) le relie ensuite a son personnage. Puis UpdateFighter (0x80050AE4, la tache)
 * borne la position contre posMin/posMax a chaque frame, et reecrit opponentTaskNode avec
 * le resultat de FUN_8004fa8c (repli sur soi-meme) -- c est ce qui distingue +0xAC de
 * +0x104, que le createur remplit tous deux avec le noeud propre. */
struct FighterRecord {
    struct AnimStreamHeader anim;   /* +0x00..+0x0F ; vmBindings -> &binding_10 */
    void     *binding_10;           /* +0x10..+0x7C : 28 variables de VM, chacune un pointeur */
    void     *binding_14;           /*   dans l enregistrement, posees par CreateFighterTask : */
    SVECTOR  *opponentPos;          /*   +0x18 = &pos de l adversaire (UpdateFighter, chaque frame) */
    void     *binding_1c;           /*   -> +0x80 bankEntry5      */
    void     *binding_20;           /*   -> +0xD0                 */
    void     *binding_24;           /*   -> +0xB0 posMin          */
    void     *binding_28;           /*   -> +0xB8 posMax          */
    void     *binding_2c;           /*   -> +0x134 flagsB         */
    void     *binding_30;           /*   -> +0x16B prevStateOpcode      */
    void     *binding_34;           /*   -> l enregistrement lui-meme */
    void     *binding_38;           /*   -> +0xF4                 */
    void     *binding_3c;           /*   -> +0x124                */
    void     *binding_40;           /*   -> +0x12C                */
    void     *binding_44;           /*   -> +0xE0                 */
    void     *binding_48;           /*   -> +0xC0                 */
    void     *binding_4c;           /*   -> +0x162                */
    ushort   *slotRecordPtr;        /* +0x50 = &ctx->slotRecord[slot][2] (ActivateFighterInSlot) */
    void     *binding_54;           /*   -> +0x16A stateOpcode    */
    void     *binding_58;           /*   -> +0x226                */
    void     *binding_5c;           /*   -> +0x176                */
    struct HitboxNode *opponentListLink; /* +0x60 = &listNext de l adversaire (UpdateFighter, UpdateHeldFighter) ; variable de VM 20 */
    struct TaskNode *binding_64;    /*   -> le noeud propre       */
    void     *binding_68;           /*   -> +0x160 characterIndex */
    void     *characterRow;         /* +0x6C = 0x80082ED4 + (characterId - 1) * 8 */
    void     *binding_70;           /*   -> +0x138 flagsA         */
    void     *binding_74;           /*   -> +0xC8                 */
    void     *binding_78;           /*   -> +0x228                */
    void     *binding_7c;           /*   -> +0x224                */
    void     *bankEntry5;           /* +0x80..+0x90 : entrees 5, 0, 6, 7, 12 de characterBank */
    void     *bankEntry0;
    void     *bankEntry6;
    void     *bankEntry7;
    void     *bankEntry12;
    byte     *frameImageBlob;       /* +0x94 : source LZSS de la frame, 1er argument de DecompressAndLoadImage (UploadFighterTexture) */
    int      *spriteGroup;          /* +0x98 : 1er argument (record) de DrawSpriteGroup, lu par DrawFighterSprite */
    undefined1 pad_9c[8];
    int      field_a4;
    byte     field_a8;
    undefined1 pad_a9[1];
    byte     field_aa;
    undefined1 pad_ab[1];
    struct TaskNode *opponentTaskNode;  /* +0xAC : FUN_8004fa8c(fighter) ou soi-meme, chaque frame */
    SVECTOR  posMin;                /* +0xB0 : (-480, -768, -480), ou (-20000, -3000, -20000) en mode 1 */
    SVECTOR  posMax;                /* +0xB8 : ( 480,  120,  480), ou ( 20000,   120,  20000) en mode 1 */
    undefined1 pad_c0[8];           /* +0xC0/+0xC4 recoivent field_50/field_54 de l evenement au coup */
    SVECTOR  state1cAngles;         /* +0xC8 : trois angles 12 bits ecrits par EnterFighterState1C / UpdateFighterState1C
                                       et passes a RotateVectorByAngles ; seuls ecrivains dans l image */
    undefined1 pad_d0[12];          /* +0xD0 : bloc VM de 16 octets (binding_20), dont pendingHitRequest0 est le dernier mot */
    uint     pendingHitRequest0;    /* +0xDC : dernier mot du bloc VM de 16 octets a +0xD0 (binding_20) ; octet 1 = sorte du coup, 0x80 = cible alternative */
    undefined1 pad_e0[12];
    uint     pendingHitRequest1;    /* +0xEC : idem pour le bloc a +0xE0 (binding_44) ; seule UpdateOutOfPlayFighter livre l indice 1 */
    struct BattleContext *battleContext;   /* +0xF0, le 1er argument de CreateFighterTask */
    struct HitboxNode *hitTargetLink;    /* +0xF4 : DeliverPendingHitEvent lit hitTargetLink->ownTaskNode->context ; FUN_80055dfc(fighter, data), native d AnimStreamOp_CallNative, efface le bit 31 de flagsB
                                       quand il vaut le noeud de l adversaire (opponentTaskNode->context + 0xF8). Aucune instruction ne l ecrit
                                       directement ; binding_38 (variable de VM 10) y pointe, et les deux tests de coup rangent le noeud touche dans
                                       vmBindings[payload[4]] -- que les flux choisissent l indice 10 n est pas verifie */
    struct HitboxNode *listNext;         /* +0xF8/+0xFC : maillon de la liste 1 (HitboxNode_ARRAY_80083c78[1]), disposition de struct HitboxNode */
    struct HitboxNode *listPrev;
    struct TaskNode *hitAttackerTaskNode; /* +0x100 : g_CurrentTask tampon par DeliverPendingHitEvent sur la cible ; aucun lecteur trouve */
    struct TaskNode *ownTaskNode;   /* +0x104 : le noeud propre, jamais reecrit */
    struct CollisionHull *hitHullTable;  /* +0x108 : HitboxNode.hull = 0x80101BA4, une CollisionHull de 6 faces (boite de 50 unites), lue par FUN_80045130 et FUN_800438c0 */
    short    cellX;                 /* +0x10C/+0x10E : cle de grille = pos.x >> 9, pos.z >> 9 (FUN_80045814), phase large de FUN_80045130 */
    short    cellZ;
    ushort   hitStamp;              /* +0x110 : recoit le demi-mot de requete du coup livre (DeliverPendingHitEvent) et le tampon 0x40 de FUN_80045130 */
    undefined1 pad_112[2];
    SVECTOR  pos;                   /* +0x114 : bornee par posMin/posMax dans UpdateFighter ;
                                       vy <= 0 toujours, et >= posMin.vy quand stateOpcode == 0 ;
                                       passee a DistanceBetweenPositions, ComputeYawPitchToTarget */
    SVECTOR  rot;                   /* +0x11C : variable VM n.1 (binding_14). Le rasoir est le
                                       couple de resolveurs de la VM d animation : FUN_8003f228
                                       rend fighter + 0x114 pour un vecteur de POSITION, et
                                       FUN_8003f2b0 rend fighter + 0x11C pour un vecteur de
                                       ROTATION, sur les memes pointeurs de creneau ; rotate_set
                                       (FUN_8003c3c0) passe ce dernier a FUN_80047550, qui lit
                                       +2 et +4 comme angles de RotMatrix. Mon refus precedent
                                       ne regardait que l aura, qui recoit &rot sans le lire. */
    uint     field_124;             /* +0x124..+0x130 : quatre mots, le descripteur d attaque du portage */
    uint     field_128;
    uint     field_12c;
    uint     field_130;
    uint     flagsB;                /* +0x134 : masques partout ; octet bas = code de vue (FUN_80055c6c) */
    uint     flagsA;                /* +0x138 : masques partout, voir la table des bits ci-dessous */
    int      lastDrawDepthKey;      /* +0x13C : retour de DrawSpriteGroup (0x800 - z moyen, -1 ecarte, 0 pool plein) */
    int      otBias;                /* +0x140 : 10e argument (otBias) de DrawSpriteGroup */
    void     *characterData;        /* +0x144 = ctx->characterData[slot] */
    void     *characterBank;        /* +0x148 = characterData + *characterData */
    byte     *uploadedImageBlob;    /* +0x14C : dernier frameImageBlob envoye en VRAM (UploadFighterTexture) */
    byte     tintR;                 /* +0x150..+0x152 : les r,g,b types de DrawSpriteGroup ; 0x80 neutre, 0xFF vif */
    byte     tintG;
    byte     tintB;
    undefined1 pad_153[1];
    ushort   field_154;
    ushort   texVramX;              /* +0x156/+0x158 : arithmetique GetTPage dans DrawFighterSprite, x/y de LoadImage */
    ushort   texVramY;
    ushort   clutId;                /* +0x15A */
    undefined2 field_15c;
    short    field_15e;             /* lu signe (lh) : compteur de frames a role multiple, non nomme */
    short    characterIndex;        /* +0x160, le 2e argument de CreateFighterTask */
    short    field_162;             /* +0x162 : rampe des etats 2/10 (ApplyFighterCommandState) : +cap/4 par appel jusqu a
                                       g_State2RampCap/g_State10RampCap[id] (x1.5 en boost), 50 a l entree de 0x1C ;
                                       AUCUN lecteur dans VS.EXE, seule la VM le voit par binding_4c : pas nomme */
    ushort   field_164;
    ushort   field_166;
    ushort   field_168;
    byte     stateOpcode;           /* +0x16A */
    byte     prevStateOpcode;       /* +0x16B : FighterSetState y archive stateOpcode avant d ecrire le nouveau */
    undefined1 pad_16c[1];
    undefined1 field_16d;
    undefined1 pad_16e[2];
    undefined1 field_170;
    undefined1 field_171;
    undefined1 pad_172[1];
    byte     slotIndex;             /* +0x173, le 3e argument de CreateFighterTask */
    byte     field_174;
    undefined1 pad_175[1];
    ushort   field_176;
    undefined1 pad_178[8];
    uint     padStateHistory[20];   /* +0x180 : les anneaux de FighterInput.cs, passes aux dix */
    uint     padEdgeHistory[20];    /* +0x1D0 :   decodeurs 0x80047E18..0x8004C300 ; pavent 0x220 */
    int      repeatedFaceButton;    /* +0x220 */
    char     state21Frames;         /* +0x224 : compteur de l etat 0x21, +1 par frame borne a 40 (FUN_8004bf50), lu signe */
    byte     field_225;
    byte     field_226;
    char     effectSlotCount;       /* +0x227 : entrees vivantes de la table d effets 0x8008D610 (30 x 0x24), plafond 5 ; +1 allocation, -1 retrait, 0 par FUN_80026a28 */
    byte     state1cFrames;         /* +0x228 : compte a rebours de l etat 0x1C, 5 ou 15 selon flagsA & 0x80000 (FUN_8004aa9c), -1 par frame (FUN_8004ad80) */
    char     comboClearDelay;       /* +0x229 : 20 tant que flagsA & 0x40, sinon decremente ; < 0 => comboCount = 0 */
    short    opponentLockFrames;    /* +0x22A : SelectOpponentTask le pose a 0x3C au changement de cible, le decremente, le remet a 0 sous flagsA 0x30000000 */
    byte     inputFlags;            /* +0x22C */
    byte     archetypeIndex;        /* +0x22D = ctx->slotDisplay[slot][0xC] */
    undefined1 pad_22e[3];
    byte     field_231;
    byte     field_232;
    byte     field_233;
    ushort   field_234;
    ushort   field_236;
    ushort   field_238;
    undefined1 pad_23a[6];          /* jusqu a 0x240, la taille passee a CreateTask */
};

/* LES BITS DE flagsA (+0x138), tels que le passage UpdateFighter les a etablis, ecrivains a l appui.
 * Le degre est celui des refuteurs : [D] decisif, [F] fort, [?] non etabli.
 *
 *   0x80000000 [D] gel par le gestionnaire de combat (RunBattleManagerFrame) : la frame se reduit a FUN_8005070c
 *   0x40000000 [D] orientation : pose par UpdateFighterFacingFlag quand l adversaire est a droite en espace vue
 *   0x20000000 [D] creneau actif de l equipe B cette frame   } miroir de actingSlotTeamA/B, ecrit par
 *   0x10000000 [D] creneau actif de l equipe A cette frame   } UpdateFighter seul, sous ctx->flags & 0x100000
 *   0x08000000 [D] ne pas dessiner : le quintet SetFighterTint..DriveFighterAura est saute
 *   0x04000000 [D] KO / hors jeu : pose par RunBattleManagerFrame (status & 0x200, health == 0) ; les masques
 *                  `flagsA &= 0x0E000000` le CONSERVENT (ils gardent 25/26/27), c est ce qui le rend collant
 *   0x02000000 [F] commande figee : command = 0, SelectFighterCommand non appele (ActivateFighterInSlot, gestionnaire)
 *   0x00100000 [?] jamais pose dans VS.EXE, seulement efface
 *   0x00040000 [D] MODE BOOST DE KI (aura) : SpendFighterKi le facture chaque frame (colonne 8 de g_FighterKiCostTable,
 *                  35..64 ki, contre +300 par appel de AddFighterKiCharge) ; vitesse de rampe x1.5, teinte 0xFF,
 *                  aura maintenue par DriveFighterAura, colonne de contribution alternee (n -> n+6), immunite
 *                  au chancellement ; arme par le bouton d action tenu ou l IA, desarme par le meme bouton,
 *                  l etat 0x1D (charge de ki), certains coups recus (sorte 3), ou ki < 400
 *   0x00007F00 [F] un etat de reaction est en cours -> DispatchFighterReactionState
 *   0x000200FF [F] une action de base est en cours -> DispatchFighterActionState
 *   0x00027FFF [F] masque « occupe » de SelectOpponentTask : la cible est gardee
 *   0x00000040 [F] enchainement : +1 comboCount par coup porte, comboClearDelay maintenu a 20
 *
 * LES BITS DE flagsB (+0x134) :
 *   0x80000000 [F] un coup a ete leve pendant le pas d animation ; efface en tete de StepFighterAnimAndProximity,
 *                  teste juste apres ; l ecrivain passe par binding_2c (deplacement 0), pas par +0x134
 *   0x20000000 [D] le coup en attente a deja ete livre (DeliverPendingHitEvent, seul poseur)
 *   0x04000000 [D] tenu en attente : UpdateHeldFighter ; SetFighterTint ne touche plus la teinte ;
 *                  relache avec le bit 25 par RunBattleRound (0xF9FFFFFF) en fin de manche
 *   0x02000000 [D] demande de passage au corps reduit, consommee par FUN_800501b8 / UpdateOutOfPlayFighter
 *   0x000000C0 [D] bits 6/7 -> drapeaux 0x4000/0x8000 de DrawSpriteGroup (retournement vertical / horizontal)
 *   0x000000BF [D] octet bas = code de vue compacte : bits 0..4 index de vue, bit 7 miroir (FUN_80055c6c)
 *
 * ctx->flags (+0x10) 0x100000 [F] autorise le marquage des creneaux actifs ; transition 22 -> 20 -> 21 a 0x80056F74.
 *
 * LE NOEUD DE PROXIMITE. +0xF8 a la disposition de struct HitboxNode (definie apres TaskNode) : c est le noeud
 * que recoivent FUN_80045998 / FUN_80045a38 / FUN_80045814 et que parcourent FUN_80045130 et FUN_800438c0 sur la
 * liste 0x80083CB4. +0 listNext,
 * +4 listPrev, +8 hitAttackerTaskNode, +0xC ownTaskNode, +0x10 hitHullTable, +0x14 cellX, +0x16 cellZ,
 * +0x18 hitStamp, +0x1C pos, +0x24 rot. Ces champs sont deja nommes ici : la disposition reste plate. Le noeud
 * fait 0x3C octets, donc jusqu a +0x133 ; rien ne montre encore que field_124..field_130 lui appartiennent.
 *
 * LES ETATS (stateOpcode) que le passage ApplyFighterCommandState a fermes :
 *   0x1D [D] charge de ki : seul producteur DecodeCommandFlagsClear (bouton d action tenu, boost eteint), seul
 *            consommateur le bras 0x1D d ApplyFighterCommandState (+300 ki, boost efface) ; aucun handler dedie
 *   0x22 [D] KO (EnterFighterKoState, health == 0)
 *   2, 10 [F] deux etats a rampe (field_162, tables par personnage) produits par deux bits logiques du pad
 *            (0x1000 -> 2, 0x4000 -> 10) : leur direction n est PAS derivable de VS.EXE (table de remap hors image)
 *   0x1C [F] entree EnterFighterState1C (angles state1cAngles sous flagsA & 0x80000, state1cFrames 5 ou 15),
 *            tick UpdateFighterState1C ; « dash » est une lecture, pas une preuve
 *   0x20 [?] entree EnterFighterState20 (flagsA &= 0xFA640000, |= 0x4000) ; trois appelants, un seul lie au ki
 *
 * LES TABLES PAR PERSONNAGE (index = TaskNode.id, pose par ActivateFighterInSlot) :
 *   g_State2RampCap  0x8008302C ushort[40]   } plafond et source du pas (cap/4) de field_162 ;
 *   g_State10RampCap 0x8008307C ushort[40]   } entree 0 factice = 40, 1..38 vivantes, 39 = 0
 *   g_FighterKiCostTable 0x80083968 byte[40][12] : colonnes de cout de SpendFighterKi, la 8 est celle du boost (/28)
 */

/* L ENREGISTREMENT D EVENEMENT D ATTAQUE, lu chez son createur.
 *
 * CreateAttackEventTask @ 0x80043598 fait `CreateTask(UpdateAttackEventTask, 0, 0xb,
 * 0xC0, 0, ...)` puis travaille sur `*(noeud + 8)`, c est a dire l espace de travail
 * du noeud. DEUX CHOSES EN DECOULENT, et aucune n est une supposition :
 *
 *   - LA TAILLE EST 0xC0, donnee par l appel lui-meme. La carte derivee par
 *     struct_fields.py depuis FUN_8004EE48 s arretait a 0xBD ; les deux concordent,
 *     et c est la premiere confirmation independante d une taille dans ce fichier.
 *   - `*(travail + 0x3C) = DAT_8008d16c`, et DAT_8008d16c est g_CurrentTask. DONC
 *     +0x3C EST UN NOEUD DE TACHE.
 *
 * UNE CORRECTION DE MA CORRECTION. J avais d abord nomme +0x3C et +0x70
 * attackerTaskNode / targetTaskNode, puis je les avais renommes en ...Context en
 * raisonnant que `*(cible + 8) = attaquant` ecrirait par-dessus le champ contexte du
 * scheduler. Le raisonnement etait joli et la ligne 20 ci-dessus le refute : le
 * champ recoit g_CurrentTask, un noeud. Les noms d origine sont retablis.
 *
 * LA CHAINE IMBRIQUEE, telle que FUN_8004EE48 la parcourt :
 *
 *     attackerTaskNode -> context -> slotIndex
 *     ((FighterRecord *)attackerTaskNode->context)->slotIndex     (+8 puis +0x173)
 *
 * une structure qui en contient une autre, et c est le +8 du noeud -- le contexte que
 * CreateTask y range -- qui fait le pont.
 *
 * L ASYMETRIE RESTE OUVERTE, et n est pas lissee ici : le chemin ATTAQUANT passe par
 * `+8` (le contexte du noeud), le chemin CIBLE par `+0x0C` PUIS `+8`
 * (`*(*(target + 0x0C) + 8)`). Or +0x0C d un noeud est le param_5 de CreateTask, qui
 * vaut 0 ou 1 aux sites d appel connus. Soit +0x70 ne pointe pas sur un noeud, soit
 * son +0x0C est reecrit apres coup. A mesurer, pas a trancher.
 *
 * +0x80..+0xA8 EST UNE TABLE DE LIAISONS, mais pas un tableau : CreateAttackEventTask
 * y range DIX pointeurs vers les champs de l enregistrement lui-meme et SAUTE +0x98.
 * J avais d abord ecrit `bindings[11]` ; l union des trois vues (createur, consommateur,
 * tache propre) a montre le trou. +0x0C pointe sur cette table, et le dernier appel,
 * `FUN_80053970(travail, &PTR_DAT_800217F0, drapeaux)`, la relie a la VM d animation.
 */
struct AttackEventRecord {
    struct AnimStreamHeader anim;   /* +0x00..+0x0F : BindAnimStream(record, g_AttackEffectStreams, streamIndex) ;
                                       anim.vmBindings (+0x0C) -> &binding_80. Ne PAS redeclarer vmBindings
                                       ici : c est ce doublon qui decalait tout le type de 4 octets (0xC4). */
    undefined4 field_10;            /* +0x10 : la premiere variable liee (binding_80) */
    undefined1 pad_14[20];
    void     *spriteGroup;          /* +0x28 : premier argument de DrawSpriteGroup */
    undefined1 pad_2c[16];
    struct TaskNode *attackerTaskNode;  /* +0x3C = g_CurrentTask a la creation */
    SVECTOR  pos;                   /* +0x40 : recopie du 1er argument de CreateAttackEventTask ;
                                       x et z moins la camera (DAT_1f8000b4/bc) vont a DrawSpriteGroup */
    SVECTOR  rot;                   /* +0x48 : recopie du 2e argument ; vy et vz sont RE-TIRES au
                                       hasard de +/-0x600 et masques & 0xFFF apres un coup -- des
                                       angles PSX sur 12 bits ; passes a RotateVectorByAngles */
    uint     field_50;              /* +0x50/+0x54 : une paire recopiee chez la cible (+0xC0/+0xC4 */
    uint     field_54;              /*   du combattant, +0x2C/+0x30 de son espace de travail)     */
    uint     field_58;              /* +0x58/+0x5C : l autre paire, vers +0x34/+0x38 de la cible  */
    uint     field_5c;
    int      velocity[3];           /* +0x60 : RotateVectorByAngles((speed,0,0), &rot, velocity) --
                                       12 octets, le 4e long d un VECTOR serait eventType */
    uint     eventType;             /* +0x6C, >>8 == 0x80 : la forme cible alternative */
    struct TaskNode *targetTaskNode;    /* +0x70, rempli par la VM via binding_9c */
    int      drawDepth;             /* +0x74 : l argument de profondeur de DrawSpriteGroup */
    int      eventFlags;            /* +0x78 : 0x4000000 a la creation, |= 2 chaque frame, bit 31 = coup a resoudre */
    short    speed;                 /* +0x7C : le 3e argument de CreateAttackEventTask ; c est le vx tourne */
    byte     spriteCell;            /* +0x7E = LookupSpriteCell(rot.vz, rot.vy) : 6 bits de cellule, 2 de miroir */
    byte     field_7f;              /* +0x7F = spawnData[0xD] chez SpawnAttackEventFromStream ; FUN_80042e44
                                       supprime sa tache quand l octet *binding_98 en differe */
    void     *binding_80;           /* +0x80..+0xA8 : les liaisons. CreateAttackEventTask en remplit dix, */
    void     *binding_84;           /*   vers +0x10, +0x40, +0x48, +0x60, +0x78, +0x7E, puis +0x70,     */
    void     *binding_88;           /*   +0x50, +0x58, +0x7C -- les variables que la VM d animation lit */
    void     *binding_8c;           /*   et ecrit -- et saute +0x98 (voir binding_98, T5.9a).          */
    void     *binding_90;
    void     *binding_94;
    void     *binding_98;           /* +0x98 : SpawnAttackEventFromStream y copie la liaison spawnData[0xC]
                                       du flux lanceur ; CreateAttackEventTask ne l ecrit pas */
    void     *binding_9c;
    void     *binding_a0;
    void     *binding_a4;
    void     *binding_a8;
    void     *field_ac;             /* +0xAC = g_CurrentTask->context + 0x138 (SpawnAttackEventFromStream) */
    void     *field_b0;             /* +0xB0 = l enregistrement lui-meme (meme ecrivain) */
    int      scaleX;                /* +0xB4/+0xB8 : scaleX/scaleY de DrawSpriteGroup dans FUN_80042e44 ; */
    int      scaleY;                /*   SpawnAttackEventFromStream y met 0x200, sauf spawnData[0] == 2  */
    byte     field_bc;              /* +0xBC : == 3 teste avec les bits 0x6000000 de flagsB de la cible */
    undefined1 pad_bd[3];
};

/* LE NOEUD DU SCHEDULER, lu chez son proprietaire : FUN_80053330 @ 0x80053330,
 * le CreateTask de VS.EXE (42 appelants). Ghidra type son pointeur en
 * `undefined2 *`, DONC LES DECALAGES QU IL IMPRIME SONT EN DEMI-MOTS -- c est le
 * piege de cette fonction, et tout se remet en place une fois double :
 *
 *     *puVar2          = id            -> +0x00, demi-mot
 *     puVar2[1]        = 0             -> +0x02, demi-mot
 *     puVar2 + 2       = param_1       -> +0x04, le POINT D ENTREE
 *     puVar2 + 4       = puVar2 + 0xc  -> +0x08, le CONTEXTE, qui pointe sur +0x18
 *     puVar2 + 6       = param_5       -> +0x0C
 *     puVar2 + 8       = ...           -> +0x10, chainage
 *     puVar2 + 10      = ...           -> +0x14, chainage
 *     l espace de travail commence a puVar2 + 0xc -> +0x18
 *
 * ET L ALLOCATION LE CONFIRME : `FUN_80062f94(taille + ... + 0x18)`. L en-tete fait
 * 0x18 octets et l espace de travail suit EN LIGNE, ce qui est aussi pourquoi le
 * contexte pointe sur +0x18 quand la taille est non nulle, et vaut 0 sinon.
 *
 * LE SENS DU CHAINAGE, tire de l insertion en queue (lignes 60-61) : la queue recoit
 * `queue->+0x14 = nouveau` et le nouveau recoit `nouveau->+0x10 = queue`. Donc +0x14
 * va vers la queue et +0x10 vers la tete.
 */
struct TaskNode {
    ushort   id;                    /* +0x00 */
    ushort   field_2;               /* +0x02 : bits 0-1 = etat (0 tourne, 1 a supprimer), bit 1 = protege */
    void     *entry;                /* +0x04 : appele sans argument par ExecuteTaskList */
    void     *context;              /* +0x08 -> &workspace, ou 0 si taille nulle */
    int      param5;                /* +0x0C : COMPTEUR DE FRAMES, lu chez ExecuteTaskList --
                                       > 0  decremente chaque frame sans tourner (delai)
                                       = 0  tourne a chaque frame
                                       < 0  tourne, puis +1 ; a -1 le noeud est libere */
    struct TaskNode *prev;          /* +0x10, vers la tete (g_TaskListHead) */
    struct TaskNode *next;          /* +0x14, vers la queue ; c est le sens de parcours */
    /* +0x18 : l espace de travail, en ligne, de la taille demandee a CreateTask */
};

/* LES GLOBAUX DU SCHEDULER, types chez leurs ecrivains. g_CurrentTask a 96 references,
 * mais seuls ExecuteTaskList, DeleteTask et DeleteTaskList l ECRIVENT, et le balayage du
 * programme entier a travers sa valeur ne touche que +2, +4, +0xC, +0x10, +0x14 : rien hors
 * de l en-tete de 0x18. Les trois tables ont 21 entrees : 0x80083B90 - 0x80083B3C = 0x54. */
extern struct TaskNode *g_CurrentTask;          /* 0x8008D16C */
extern ushort           g_CurrentTaskListIndex; /* 0x8008D170 */
extern struct TaskNode *g_TaskListHead[21];     /* 0x80083B3C, le noeud dont prev == 0 */
extern struct TaskNode *g_TaskListTail[21];     /* 0x80083B90, le noeud dont next == 0 */
extern short            g_TaskListCount[21];    /* 0x80083BE4 */
extern ushort          *g_AttackEffectStreams[20]; /* 0x800217F0 : indexee par le 4e argument de CreateAttackEventTask */

/* LA COQUE DE COLLISION, lue par FUN_800438c0 (coupe par segment) et FUN_80045130 (sommets
 * dans un rayon). Un compte de faces, puis les faces a la suite, 0x38 octets chacune :
 * FUN_800438c0 avance de 0x1C demi-mots par face, FUN_80045130 de 0x1C depuis l indice 1.
 * Pavage verifie sur les deux coques de l image :
 *   0x80101BA4, la charge de chaque combattant (ActivateFighterInSlot, StepFighterAnimAndProximity) :
 *     6 faces de 4 sommets, une boite x -25..25, y -50..0, z -25..25, normales sortantes (+-2500) ;
 *   0x80082D74 g_groundCellHull : 2 triangles couvrant x -256..256, z -256..256 a y = 0, normale (0,-10,0).
 * edgeN[i] = sommetN[i+1] - sommetN[i], en bouclant, verifie sur les deux. La normale est celle du
 * plan : FUN_800438c0 exige normal . (origine - sommet0 - pos) >= 0 et normal . delta < 0. */
struct CollisionFace {
    short    vertexCount;           /* +0x00 : 3 ou 4 dans l image ; borne les tests d arete */
    short    normal[3];             /* +0x02 : x, y, z */
    short    vertexX[4];            /* +0x08 : relatifs a HitboxNode.pos */
    short    vertexY[4];            /* +0x10 */
    short    vertexZ[4];            /* +0x18 */
    short    edgeX[4];              /* +0x20 */
    short    edgeY[4];              /* +0x28 */
    short    edgeZ[4];              /* +0x30 */
};

struct CollisionHull {
    short    faceCount;             /* +0x00 */
    struct CollisionFace faces[1];  /* +0x02 : faceCount faces */
};

/* LE NOEUD DE COLLISION, HitboxNode, 0x3C octets. Decision de l auteur (2026-09-15) : un seul type
 * pour ce noeud, le HitboxNode de l archive (/auto_structs) porte a 0x3C ; ParticleData, EntityNode,
 * ListHead, ProximityNode et ProximityList sont retires, et les deux tetes de liste sont elles-memes
 * des HitboxNode. Les noms de l archive que les preuves confirment sont gardes (next, cellX, cellZ,
 * unknown_0x08) ; vertexData devient hull, hitFlags devient hitStamp (FUN_80045130 compare sa
 * valeur, ce n est pas un jeu de bits), baseX/baseY/baseZ deviennent pos.
 *   TAILLE : trois foulees de 0x3C -- les 256 noeuds de g_stagePropNodes (SetupStageProps), g_groundCellNode
 *   (0x80082DE8), qui s arrete la ou 0x80045B3C reference l objet suivant (0x80082E24), et la paire de
 *   tetes de 0x80083C78. Le combattant en porte un a +0xF8 (FighterRecord reste a plat) :
 *   hitHullTable, cellX/cellZ, hitStamp, pos et rot tombent aux memes decalages.
 *   LES TETES : AnimCmd_AttSet et AnimStreamOp_HitTestProximityLists indexent 0x80083C78 de 0x3C en
 *   0x3C, et AnimCmd_HitzSet obtient la liste 1 par s1 + 60. AnimStreamOp_HitTestBoundNode reserve sur
 *   sa pile deux blocs de 0x40 octets, aux memes decalages : sa liste d un seul noeud (next = 0, prev =
 *   le noeud lie) et la sauvegarde de next/prev du noeud qu il isole. Une tete ne sert que par prev
 *   (+4), qui designe le premier noeud ; next (+0) n est ecrit nulle part, et FUN_800438c0 renvoie 0
 *   d emblee quand les deux sont nuls en mode 1. Meme paire dans GAME.EXE, SP.EXE et TITLE.EXE.
 *   GAME.EXE : EntityData porte ce noeud a +0xE8, soit GameState+0xF8 comme le combattant de VS.EXE ;
 *   les dataPtr21/dataPtr22 d EntityRuntimePointers etaient ses next/prev, et g_groundCellNode (0x80088444)
 *   et g_groundCellHull (0x800883D0) y ont les memes roles que dans VS.EXE.
 *   FUN_80045998 (pousser en tete) et FUN_80045a38 (detacher) : next, prev, hull, tete->prev.
 *   FUN_80045814 : cellX = pos.vx >> 9 et cellZ = pos.vz >> 9, ramenes dans -0x40..0x3F.
 *   ownTaskNode : le noeud de tache du proprietaire (CreateFighterTask). AnimCmd_AttSet et
 *     AnimCmd_HitzSet comparent ownTaskNode + 0x18, son contexte (CreateTask), aux six pointeurs de
 *     +0x18 du combattant courant. 0 pour les noeuds de g_stagePropNodes, -1 pour g_groundCellNode ;
 *     AnimStreamOp_HitTestProximityLists pose 0x10000000 dans le mot lie par payload[0] quand le
 *     noeud touche vaut -1.
 *   hitStamp : ecrit en demi-mot (FUN_80045130, FUN_800438c0), lu octet par octet (FUN_80045130 et
 *     UpdateStageProps lisent +0x18 ; AnimCmd_HitzSet lit +0x18 et +0x19 puis les remet a zero
 *     en octets ; AnimCmd_AttSet y ecrit un octet). Garde en ushort, comme dans FighterRecord.
 *   rot : UpdateStageProps le passe a FUN_80051758(rot, translation), qui le donne a RotMatrix,
 *     comme FighterRecord.rot. */
struct HitboxNode {
    struct HitboxNode *next;        /* +0x00 */
    struct HitboxNode *prev;        /* +0x04 : 0 pour le premier noeud ; dans une tete, le premier noeud */
    undefined4 unknown_0x08;        /* +0x08 */
    struct TaskNode *ownTaskNode;   /* +0x0C : Task * dans GAME.EXE, meme en-tete de 0x18 octets */
    struct CollisionHull *hull;     /* +0x10 : pose par FUN_80045998 */
    short    cellX;                 /* +0x14 */
    short    cellZ;                 /* +0x16 */
    ushort   hitStamp;              /* +0x18 */
    char     unknown_0x1A;          /* +0x1A : octet signe des noeuds de g_stagePropNodes (1, 4, -1..-3) ; un negatif renvoie au
                                       premier noeud du groupe (SetupStageProps), ce n est pas le compteur de vie que supposait ParticleData */
    undefined1 unknown_0x1B;
    SVECTOR  pos;                   /* +0x1C */
    SVECTOR  rot;                   /* +0x24 */
    undefined1 unknown_0x2C[16];    /* +0x2C..+0x3B : aucun acces trouve */
};

extern struct CollisionHull g_groundCellHull;               /* 0x80082D74, sa 2e face suit a 0x80082DAE */
extern struct HitboxNode    g_groundCellNode;               /* 0x80082DE8 : ownTaskNode = -1 dans l image ; FUN_800438c0 le place au centre de chaque cellule parcourue */
extern struct HitboxNode    HitboxNode_ARRAY_80083c78[2];   /* les deux tetes : 0 le decor et la dalle de sol, 1 les combattants */
extern struct HitboxNode    g_stagePropNodes[256];          /* 0x800B35DC (GAME.EXE : 0x800C0CFC) : les noeuds des objets du decor */

/* LES OBJETS DU DECOR (StageProp). Decision de l auteur (2026-09-15) : les "particules" de GAME.EXE
 * sont des objets de decor a coque, nommes StageProp dans VS.EXE et GAME.EXE.
 *   STGxMD.B, charge a 0x80106000, commence par deux decalages : la table de 16 MeshTableEntry (+0) et
 *   la StagePropList (+4). Dans GAME.EXE, InitBattleStageAssets (0x80041640) les passe a
 *   SetupStageProps ; dans VS.EXE, aucun appelant connu (O9).
 *   SetupStageProps (VS 0x80040184, GAME 0x800402D8) cree la tache UpdateStageProps, puis pousse sur la
 *     liste 0 un noeud de g_stagePropNodes par placement : hull = meshTable[meshIndex].meshDataOffset,
 *     pos = (posX, 0, posZ), rot = 0, cellX/cellZ par FUN_80045814, ownTaskNode = 0, hitStamp = 0.
 *     Sorte 2 : unknown_0x1A = 4 sur ce noeud, puis trois noeuds de plus, meme coque et meme pos, aux
 *     cellules (x+1, z), (x+1, z-1) et (x, z-1), avec unknown_0x1A = -1, -2 et -3.
 *     Autre sorte : unknown_0x1A = 1 est ecrit sur le noeud suivant (indice + 1), pas sur celui du
 *     placement : s5 avance d un noeud en tete de boucle (0x8004022C) avant l ecriture (0x80040500).
 *     La boucle de fin remet hull a 0 sur chaque noeud inutilise, mais unknown_0x1A sur le seul noeud
 *     dont l indice vaut le compte de placements (0x8004055C, registre fp).
 *   UpdateStageProps (VS 0x8003FF80, GAME 0x800400D4) dessine les noeuds d unknown_0x1A positif, avec la
 *     table de rendu que situe le mot qui precede la coque. Quand l octet bas de hitStamp est non nul,
 *     un noeud negatif le recopie sur le premier noeud de son groupe ; un noeud positif est detache
 *     (FUN_80045a38), son unknown_0x1A remis a 0, et passe a CreateStagePropBreakEffect.
 *   CreateStagePropBreakEffect (VS 0x8004059C, GAME 0x800406F0) cree la tache UpdateStagePropBreakEffect
 *     (VS 0x80040684, GAME 0x800407D8) et son contexte StagePropBreakEffect, puis appelle FUN_8005ef20
 *     (GAME.EXE : SetAttackSFXAndColor) avec 9 ou 10. La tache dessine une, deux ou trois parties selon
 *     le compte de la table de rendu, et se supprime a l image 20. */
struct MeshTableEntry {
    uint     meshDataOffset;        /* +0x00 : decalage dans le fichier, reloge en adresse (0x80106000 + decalage) ; la coque */
    uint     type;                  /* +0x04 : 1 un objet d une cellule, 2 un objet de 2 x 2 cellules */
};

struct StagePropPlacement {
    short    meshIndex;             /* +0x00 : indice dans la table des MeshTableEntry */
    short    posX;                  /* +0x02 : pos.vx du noeud */
    short    posZ;                  /* +0x04 : pos.vz du noeud */
};

struct StagePropList {
    short    count;                 /* +0x00 */
    struct StagePropPlacement entries[1]; /* +0x02 : count placements, a la suite */
};

struct StagePropBreakEffect {       /* 0x80 octets, contexte de UpdateStagePropBreakEffect */
    struct HitboxNode *node;        /* +0x00 : le premier noeud de l objet, detache */
    SVECTOR  rot[3];                /* +0x04 : une par partie ; FUN_80051758, ou FUN_800517e0 avec scale */
    VECTOR   pos[3];                /* +0x1C : node->pos a la creation */
    VECTOR   scale[3];              /* +0x4C : 0x1000 a la creation */
    int      frame;                 /* +0x7C : la tache se supprime a 20 */
};

/* LA LIGNE DE CRENEAU, une par combattant, douze dans le contexte a 0x15B0, foulee 0x14.
 * Chaque colonne est nommee par la fonction qui lui donne un role :
 *   status            +0x00 : bit 0x200 = creneau hors jeu ; RunBattleManagerFrame pose alors
 *                             flagsA |= 0x4000000 sur son combattant
 *   health            +0x02 : lu signe, borne a [0, 0x640] ; a zero, l etat 0x22 (KO) est pose
 *   kiGauge           +0x04 : lu signe, plafond 16000, seuil 400 (DispatchFighterNeutralCommand)
 *   gaugeContribution +0x08 : seul ecrivain AddSlotGaugeContribution ; RunBattleRound la somme
 *   comboCount        +0x0A : +1 par coup porte (FUN_8004d694/FUN_8004d9f4), borne [0, 99],
 *                             remis a zero par UpdateFighterComboTimer
 *   targetSlotIndex   +0x10 : indice du creneau vise, index de fighterSlot[] (SelectOpponentTask)
 */
struct SlotRecord {
    ushort   status;
    short    health;
    short    kiGauge;
    undefined2 field_6;
    short    gaugeContribution;
    short    comboCount;
    undefined2 field_c;
    undefined2 field_e;
    short    targetSlotIndex;
    undefined2 field_12;
};


/* L ENREGISTREMENT D AFFICHAGE D UN CRENEAU, 0x1C0 octets, douze a BattleContext + 0x20 (slotDisplay).
 *
 * Un en-tete de 0x30 octets puis dix POLY_FT4 : 12 * 0x1C0 = 0x1500, et le tableau finit
 * exactement a fighterSlot (0x1520). FUN_800594b4 construit les dix paquets (SetPolyFT4 a
 * +0x30, +0x58, ... +0x198) et RunBattleManagerFrame les chaine a la table d ordre.
 * L en-tete ne declare que les demi-mots dont un acces est lu dans l image :
 *   +0x00        copie du status du creneau (FUN_800594b4, meme valeur que slotRecord.status)
 *   +0x02..+0x06 ecrits par la boucle de FUN_800594b4 qui ne fait pas avancer son curseur
 *   +0x0A, +0x26 lus par BuildSlotDigitQuads ; +0x0C ecrit par FUN_800594b4 ;
 *   +0x10        decompte de RunBattleManagerFrame (5 bits bas)
 *   +0x12, +0x14 5 pour l equipe A, 9 pour l equipe B
 *   +0x18..+0x22 ecrits par FUN_800594b4 depuis DAT_80083e30/32 (equipe A) ou DAT_80083e40/42 (equipe B)
 *   +0x24        bits 4 et 8 testes par RunBattleManagerFrame ; +0x28 index de ligne de FUN_80057a7c
 * Les noms restent neutres : aucun role de champ n est prouve au-dela de ces acces. */
struct SlotHudRecord {
    undefined2 field_0;
    undefined2 field_2;
    undefined2 field_4;
    undefined2 field_6;
    undefined1 pad_8[2];
    undefined2 field_a;
    undefined2 field_c;
    undefined1 pad_e[2];
    undefined2 field_10;
    undefined2 field_12;
    undefined2 field_14;
    undefined1 pad_16[2];
    undefined2 field_18;
    undefined2 field_1a;
    undefined2 field_1c;
    undefined2 field_1e;
    undefined2 field_20;
    undefined2 field_22;
    undefined2 field_24;
    undefined2 field_26;
    undefined2 field_28;
    undefined1 pad_2a[6];
    POLY_FT4 quad[10];                  /* +0x30, psyq LIBGPU.H */
};


/* LE CONTEXTE DE COMBAT, ET IL PAVE DE BOUT EN BOUT.
 *
 * struct_fields.py ne rapporte que des decalages ; ce sont les APPARIEMENTS qui
 * prouvent les tableaux. Dans RunFighterSubstitution la boucle equipe A part de `ctx`
 * et celle d equipe B de `ctx + 0x78`, avec le meme decalage de base, donc chaque
 * tableau se montre deux fois a exactement six foulees d ecart :
 *
 *     0x1520 et 0x1538   ->  6 * 4      = 0x18
 *     0x1550 et 0x1580   ->  6 * 8      = 0x30
 *     0x15B0 et 0x1628   ->  6 * 0x14   = 0x78
 *
 * Et les quatre tableaux se succedent sans trou ni recouvrement :
 *
 *     0x0020 + 12 * 0x1C0 = 0x1520      (la foulee de BuildSlotDigitQuads)
 *     0x1520 + 12 * 4     = 0x1550
 *     0x1550 + 12 * 8     = 0x15B0
 *     0x15B0 + 12 * 0x14  = 0x16A0
 *
 * Douze creneaux, six par equipe, quatre tables paralleles. Un decalage isole ne dit
 * rien de tout cela ; quatre pavages exacts qui s enchainent, si.
 *
 * UNE ERREUR ATTRAPEE ICI, ET ELLE VAUT D ETRE CONNUE. J avais place roundRequest a
 * 0x16B0, parce que la decompilation de RunBattleManagerFrame lit
 * `*(uint *)(ctx + 0x16b0)`. C EST LE MEME PIEGE DES DEMI-MOTS QUE DANS CreateTask :
 * Ghidra type ce local en `undefined2 *`, et 0x16B0 * 2 = 0x2D60. L instruction
 * tranche sans appel -- 0x8005BFF4 est `addu $a0,$s2,$zero`, donc le `ctx` du
 * callee EST $s2, et le chargement voisin est `lw $a1,0x2d60($s2)`. Le portage avait
 * raison avec CtxRoundRequest = 0x2D60. La pretendue collision entre le tableau a
 * 0x16A0 et roundRequest, que j avais signalee, n existe pas : elle venait de la
 * meme mauvaise lecture.
 *
 * MORALE, deux fois payee en une session : un decalage imprime par le decompilateur
 * n a de sens qu avec l unite du pointeur qui le porte. C est exactement ce que les
 * types suppriment.
 */
struct BattleContext {
    undefined1 pad_0[16];
    uint     flags;                     /* +0x10 : champ de bits (0x100000 ouvre le marquage des creneaux actifs) */
    short    actingSlotTeamA;           /* 0..5   */
    short    actingSlotTeamB;           /* 6..11  */
    undefined1 pad_18[8];
    struct SlotHudRecord slotDisplay[12]; /* 0x0020, foulee 0x1C0 : BuildSlotDigitQuads, FUN_800594b4 */
    struct TaskNode *fighterSlot[12];   /* 0x1520, un noeud par creneau ; ->context = FighterRecord */
    ushort   slotPose[12][4];           /* 0x1550, foulee 8, trois demi-mots utilises */
    struct SlotRecord slotRecord[12];   /* 0x15B0, foulee 0x14 */
    void     *characterData[12];        /* 0x16A0 : ActivateFighterInSlot y lit fighter->characterData */
    POLY_FT4 quad_16d0[6][6];           /* 0x16D0, psyq LIBGPU.H : six groupes de six paquets, creneaux 0..5 (foulee 0xF0).
                                           FUN_8005a104 construit les paquets 0..3 et 5 (le 4 est saute), RunBattleManagerFrame
                                           reecrit le rgb, le tpage et les u/v du paquet 5. Aucun AddPrim ne les chaine. */
    undefined1 pad_1c70[4004];
    ushort   field_2c14[12];            /* 0x2C14 : copie de PTR_DAT_800844b8 + 0x22 par FUN_8005a104 ; bits lus et ecrits par
                                           RunBattleRound et RunBattleManagerFrame */
    undefined2 field_2c2c[6];           /* 0x2C2C..0x2C67 : cinq tableaux de six demi-mots que FUN_8005a104 seme avec 0, x, y, x, y
                                           (l ancre DAT_80084578/DAT_8008457a). Le seul autre acces est dans 0x80058CC0..0x800594B3,
                                           du code que Ghidra n a pas desassemble et que rien n appelle. */
    undefined2 field_2c38[6];
    undefined2 field_2c44[6];
    undefined2 field_2c50[6];
    undefined2 field_2c5c[6];
    undefined1 pad_2c68[248];
    uint     roundRequest;              /* 0x2D60 */
    /* LA QUEUE, 0x2D64..0x3033. La tache est creee avec 0x3034 octets (main : CreateTask(FUN_80055e3c, ..., 9, 0x3034, ...)),
     * et le type s arretait a 0x2D64. Chaque champ ci-dessous est un acces lu dans l image (lh/lhu/lw et sh/sw a ce
     * deplacement sur le contexte) ; les zones sans acces restent en padding. */
    short    field_2d64;                /* compte a rebours de RunBattleRound : recharge a 0x80, fenetres < 0x11 et 5..0x17 */
    short    field_2d66;                /* RunBattleManagerFrame */
    undefined1 pad_2d68[90];
    ushort   field_2dc2;                /* RunBattleRound, FUN_80036a64, FUN_80035030 */
    ushort   field_2dc4;                /* RunBattleManagerFrame, FUN_800594b4 */
    ushort   field_2dc6;
    ushort   field_2dc8;
    ushort   field_2dca;                /* bits ; RunBattleRound pose 2 */
    POLY_FT4 quad_2dcc[11];             /* 0x2DCC..0x2F83, psyq LIBGPU.H : FUN_800594b4 construit les onze paquets,
                                           neuf puis deux (SetPolyFT4 a 0x2DCC + k * 0x28). Les seize demi-mots
                                           field_2f3c..field_2f7e que RunBattleManagerFrame fait tourner sont les
                                           x/y des deux derniers paquets (0x2F34 et 0x2F5C). */
    undefined1 pad_2f84[160];           /* 0x2F84 : les quatre POLY_FT4 d InitCentralGaugeBar, puis 0x3024 */
    ushort   field_3024;                /* +0x3024..+0x3030 : InitCentralGaugeBar les remet a zero, UpdateCentralGaugeBar les lit */
    ushort   field_3026;
    short    field_3028;
    short    field_302a;
    int      gaugeBalance;              /* 0x302C : somme des gaugeContribution de l equipe A moins celle de l equipe B,
                                           bornee a +/-30000 par RunBattleRound ; remise a 0 au debut de la manche */
    int      field_3030;
};

/* L AURA DU COMBATTANT, lue a son rendu.
 *
 * Six enregistrements de 0x1E58 octets a 0x8008DA48 (g_FighterAuras), remis a zero par
 * FUN_80034D98 (memset 0xB610 = 6 * 0x1E58). Le createur, AllocFighterAura @ 0x8003478C,
 * n ecrit que la cle : characterId et slotIndex, deux demi-mots que UpdateFighterAura
 * relit en un seul mot `characterId | slotIndex << 16`. BuildFighterAuraPrimitives
 * @ 0x80034818 remplit le reste a partir de trois gabarits (PTR_DAT_800811B4 :
 * 8, 40 et 40 quads), et UpdateFighterAura @ 0x800340A8 le pilote a chaque frame.
 *
 * C EST LE RENDU QUI NOMME LA DISPOSITION. RenderFighterAuraPass @ 0x80033C64 fait
 *
 *     RotMatrix(rec + pass*8 + 0x14)               -> SVECTOR rot[3]
 *     translation depuis rec + pass*8 + 0x2C       -> SVECTOR pos[3]   (moins la camera)
 *     ScaleMatrix(rec + pass*0x10 + 0x44)          -> VECTOR  scale[3]
 *     RotAverage4 sur rec + i*0x18 + 0x14C4        -> short   vertices[100][4][3]
 *     xy ecrits dans rec + i*0x34 + 0x74           -> POLY_GT4 prims[100]
 *
 * et 0x74 + 100 * 0x34 = 0x14C4 exactement, 0x14C4 + 100 * 0x18 = 0x1E24 exactement.
 * Les couleurs que SetFighterAuraPassColor ecrit a +0x78/+0x84/+0x90/+0x9C de chaque
 * primitive sont r0..r3 d un POLY_GT4 (foulee 0xC), ce qui ferme le type des paquets.
 *
 * LA MACHINE. phase (+0x04) : 0 repos, 1 debut, 2 en cours, 3 stabilisation, 0xFF fondu.
 * activePass (+0x10) : 1 = aura de deplacement (gabarit 1, un ellipsoide, plus les
 * trainees de 1000 unites du gabarit 0), orientee selon le deplacement du combattant --
 * ratan2 de (pos - lastFighterPos) dans motionPitch/motionYaw, copies dans rot[1].vx/vy,
 * rot[1].vz tournant de -0xA0 par frame ; 2 = aura dressee (gabarit 2), rot[2].vx = -0x400,
 * dont l echelle "eclate" : scaleFactor += scaleVelocity, scaleVelocity -= 300 par frame,
 * chaque composante bloquee a 0x1000, phase 2 quand les trois y sont. Les etats 2..10,
 * 0x1C et 0x2A choisissent la passe 1, tous les autres la passe 2. timer (+0x0C) vaut 10
 * au fondu et 3 au debut, decremente par les fonctions de phase. scale[pass] part des
 * tables par personnage ci-dessous ; scale[0].vz croit de 500 par frame jusqu a
 * scale[1].vz, c est l etirement des trainees.
 *
 * QUATRE TABLES PAR PERSONNAGE, fermees par pavage : 0x800811C0 + 39*4 = 0x8008125C,
 * + 39*4 = 0x800812F8, + 39*16 = 0x80081568, + 39*16 = 0x800817D8, sans trou. Le
 * decalage en y est soustrait a pos[pass].vy, le VECTOR va dans scale[pass].
 *
 * fighterRot (&fighter->rot) est passe aux six fonctions de phase et lu par aucune
 * (struct_fields.py sur $a1 : carte vide). SettleUprightAura recoit un quatrieme
 * argument, l etat, charge dans $a3 par le slot de delai de 0x800346EC, et ne le lit pas
 * non plus. field_1e50 est lu comme un mot et jamais nomme : son role n est pas vu.
 */
struct FighterAuraRecord {
    ushort   characterId;           /* +0x00 : id du noeud de tache, i.e. du personnage */
    ushort   slotIndex;             /* +0x02 */
    byte     phase;                 /* +0x04 */
    byte     primCount;             /* +0x05 : curseur de primitives des trois passes */
    byte     passFirst[3];          /* +0x06 : premiere primitive de la passe 0/1/2 */
    byte     passCount[3];          /* +0x09 : nombre de primitives de la passe 0/1/2 */
    int      timer;                 /* +0x0C : frames restantes */
    int      activePass;            /* +0x10 : 1 ou 2 */
    SVECTOR  rot[3];                /* +0x14 : une par passe, RotMatrix */
    SVECTOR  pos[3];                /* +0x2C : une par passe, translation */
    VECTOR   scale[3];              /* +0x44 : une par passe, ScaleMatrix */
    POLY_GT4 prims[100];            /* +0x74 : paquets GPU, code 0x3C ou 0x34 */
    short    vertices[100][4][3];   /* +0x14C4 : les quatre coins de chaque quad */
    VECTOR   scaleVelocity;         /* +0x1E24 */
    VECTOR   scaleFactor;           /* +0x1E34 : virgule fixe 12 bits, 0x1000 = 1.0 */
    SVECTOR  lastFighterPos;        /* +0x1E44 */
    short    motionPitch;           /* +0x1E4C : ratan2(-dy, dz) */
    short    motionYaw;             /* +0x1E4E : ratan2(dx, sqrt(dz*dz + dy*dy)) */
    uint     field_1e50;
    int      lastStateOpcode;       /* +0x1E54 : l etat de la frame precedente */
};

extern struct FighterAuraRecord g_FighterAuras[6];   /* 0x8008DA48 */
extern int    g_MotionAuraYOffset[39];               /* 0x800811C0 */
extern int    g_UprightAuraYOffset[39];              /* 0x8008125C */
extern VECTOR g_MotionAuraScale[39];                 /* 0x800812F8 */
extern VECTOR g_UprightAuraScale[39];                /* 0x80081568 */
