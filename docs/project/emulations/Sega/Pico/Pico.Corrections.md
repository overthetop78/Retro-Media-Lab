# Pico — corrections et pistes

## Sonic Gameworld

Cartouche originale Japon Sonic The Hedgehog s Gameworld, configuration du manifeste Input.Pico.Sonic.Stylus.Reference NTSC-J, contexte 7B9C618B13F710E7122E847662A3D28A6EFAE48BFE29DE5B34FC09F4760AEF98 recapture integralement. Scene page 2, jeu Eggman et decompte actifs. M68000 selectionne par UseDynamicBlocks et entrees natives comptees ; le Pico ne possede pas de Z80 et le banc n en annonce pas. Le decodage PCM n est pas un CPU programmable a passer en dynarec. Chauffe 10 s puis 30 s, finally.

La correction du contrat flottant M68000 documentee dans MegaDrive.Corrections.md est incluse ; aucun changement propre au Pico.

| Configuration | Interpréteur FPS | Dynarec FPS |
|---|---:|---:|
| Debug | 62,895 | 24,224 |
| DebugOptimized | 484,673 | 176,156 |
| Release | 460,716 | 177,679 |

Six passages termines sans erreur : recapture, medias et empreintes initiales CPU/video communs ; empreintes des trois DLL conservees verifiees. Zero entree native en interpreteur, activite M68000 positive en dynarec. Video CCCCAA2E214D2BCCA802D7EA232F47B85F2FD42C4408518BC282AA72F2E4E0E8 ; CPU 16EDD060CC7AC863CE22E63D09B2FA1F21FCC94EB4007658496B6EFD3454CCBE. Liberation terminee dans les six processus.

Pistes : granularite M68000 par corps, helpers et synchronisations ; profilage cible necessaire avant une optimisation. En Release, 87 544 238 entrees pour 5 331 trames ; ce compteur ne mesure pas les callbacks. Aucun defaut fonctionnel du Pico identifie pendant ces passages. Charge hote non maitrisee et progres invites differents avec une duree en temps reel ; pas de preuve de charge identique ni de fidelite exhaustive a partir du seul point de depart. Aucune optimisation appliquee, builds conserves.
