# Mega Drive II — corrections et pistes

## Scenario de reference

Comix Zone Europe, combat de la premiere page contre Strigil, manette six boutons. Cartouche originale G:/Retro, BIOS TMSS bios_MD.bin original AppData controle selon le manifeste Input.MdII.Comix.Pad6.Reference.json. Configuration catalogue MegaDriveII et options du manifeste, PAL ; contexte C2424359D88439E2F8AAE4B2D6DE4E7A1BE962623EC25EFEE92DEF1527284C65 recapture integralement avant mesure. Selection effective M68000.UseDynamicBlocks et Z80.UseDynarec ; compteurs distincts. Chauffe 10 s et mesure 30 s, trames VDP terminees, liberation dans finally.

La correction du contrat flottant M68000 documentee dans MegaDrive.Corrections.md est incluse. Aucune modification propre a MegaDriveII avant cette mesure.

| Configuration | Interpréteur FPS | Dynarec FPS |
|---|---:|---:|
| Debug | 39,977 | 11,717 |
| DebugOptimized | 692,326 | 82,253 |
| Release | 321,592 | 75,110 |

Six passages termines sans erreur ni echec de liberation. Recapture exacte et empreintes initiales communes : video 4B98CA75F4214CFA5AF9D062A5257AD2D62425E628C86A85221CE3B7F49AED45 ; CPU DA9F96672B02CCD27E74AA94363F07730319C051F315E3B250AE5141C4D403DA. Empreintes des DLL conservees verifiees. Zero entree native en interpreteur ; activite effective des deux CPU dans les trois modes dynarec.

Pistes : granularite M68000 par corps d instruction, cout des helpers et synchronisations, retours dispatcher Z80. Aucun de ces couts n est isole ici et aucune optimisation speculative n est appliquee. Le DebugOptimized interprete atteint 692,326 FPS contre 321,592 en Release ; la comparaison de configurations ne suffit pas a attribuer cet ecart au CPU. Charge hote non maitrisee et progression invitee differente avec la chauffe en secondes reelles ; les phases atteintes peuvent differer. Les empreintes initiales identiques ne prouvent pas l equivalence de la charge sur toute la mesure. Ces references ne sont pas un benchmark intrinseque ni une validation exhaustive des instructions natives.
