# Sega Mark III - constats et pistes

## Reference reutilisee

Space Harrier, cartouche originale `G:/Retro/Consoles/SEGA/Master System - Mark III/Space Harrier (Japan, USA).sms`. Configuration MarkIII NTSC-J, controleur Master System au port 0 et contexte propres `References/Input.MarkIII.SpaceHarrier.Reference.json` et `.state` deja verifies en partie active : personnage et ennemis sur le terrain. La reference ne fournit pas de BIOS distinct ; le programme de cette Mark III demarre sur la cartouche. Les captures historiques restent conservees.

Le banc propre a cette machine restaure son contexte historique, exige une recapture identique octet pour octet et publie une trame commune en interpreteur avant selection du mode Z80 ; chauffe 10 s puis mesure 30 s. Sequence video est incrementee apres execution complete de la trame VDP, frameskip desactive. Les anciennes mesures de tests d'entree ont un protocole different, conserve sans comparaison causale directe. Aucune modification de production.

| Configuration | Interpréteur FPS | Dynarec FPS |
|---|---:|---:|
| Debug | 218,207 | 36,219 |
| DebugOptimized | 3711,657 | 278,188 |
| Release | 3634,817 | 265,441 |

## Preparation validee

Le build Release compile, LoadState accepte la reference historique et SaveState reproduit exactement ses octets. La capture actuelle confirme Space Harrier en partie, personnage et decor de la premiere zone. Le contexte original reste inchange ; une seule trame commune est executee en interpreteur pour publier l'image initiale avant la selection du moteur de mesure.

## Controle final et pistes

Six resultats verifies, durees d'au moins 30 s, images terminees positives et DLL conservees concordantes. Contexte original recapture a l'identique ; memes empreintes CPU/video initiales `4F6476ED273C645FD8C64C4C0A052A812A7E4E90AA4C49382967B99899310859` / `161037F603E9B801E1FE53A363C2BFF81E14D80E7B0652B95F5C1728253A37EB`. Zero entree native en interpreteur ; 15 078 599 / 116 462 845 / 111 125 091 en dynarec Debug / DebugOptimized / Release. Aucune erreur a la mesure ou a la liberation.

Le dynarec reste nettement plus lent dans les trois configurations. Release : 111 125 091 entrees pour 7 964 images, environ 14 000 entrees/image. Pistes a profiler : granularite des blocs, retours dispatcher, synchronisations et acces bus. Le compteur ne mesure pas un nombre d'instructions ni de callbacks. Aucun cout causal isole et aucune optimisation speculative appliquee.

Limites : charge hote non maitrisee ; chauffe et mesure en temps reel avancent des nombres differents d'images emulees selon le mode. Le jeu peut atteindre des phases differentes. L'identite du point de depart ne prouve pas une charge invitee identique sur toute la duree ; ces FPS ne constituent pas une mesure intrinseque du Z80 ni une preuve de regression d'un commit.
