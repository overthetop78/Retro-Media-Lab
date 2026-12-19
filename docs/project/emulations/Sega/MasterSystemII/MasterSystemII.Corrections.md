# Sega Master System II - constats et pistes

## Reference reutilisee

Space Harrier (Europe), cartouche originale `G:/Retro/Consoles/SEGA/Master System - Mark III/Space Harrier (Europe).sms`. MasterSystemII PAL, manette au port 0 et contexte `References/Input.SmsII.AlexKidd.SpaceHarrier.Reference.json` et `.state` deja verifies en jeu, stage 1. BIOS original `SMS BIOS + Alex Kidd in Miracle World.sms` lu directement dans AppData par FirmwarePaths ; SHA-256 attendu `0C08E17B0ECC3967E1094F12841FDC97FDCBBF986E3BF9A06B35B69E7D95E4CD` verifie avant initialisation. Aucune copie de BIOS dans le banc.

Le banc propre restaure le contexte historique, exige une recapture identique octet pour octet et publie une trame commune en interpreteur avant selection du mode Z80 ; chauffe 10 s puis mesure 30 s. Sequence video est incrementee apres execution complete de la trame VDP, frameskip desactive. Les anciennes captures et mesures de tests d'entree restent conservees ; leur protocole differe. Aucune modification de production.

| Configuration | Interpréteur FPS | Dynarec FPS |
|---|---:|---:|
| Debug | 213,776 | 32,458 |
| DebugOptimized | 3658,398 | 242,885 |
| Release | 3840,102 | 241,621 |

## Preparation validee

Le build Release compile, le BIOS original correspond a l'empreinte attendue, LoadState accepte la reference historique et SaveState reproduit exactement ses octets. La capture actuelle confirme Space Harrier en partie. Le contexte original reste inchange ; une seule trame commune est executee en interpreteur pour publier l'image initiale avant la selection du moteur de mesure.

## Controle final et pistes

Six resultats verifies, durees d'au moins 30 s, images terminees positives et DLL conservees concordantes. Contexte original recapture a l'identique ; memes empreintes CPU/video initiales `B39F1977C65E7C9CE6C3A9BDAAE5C5FF585AF9A3BA591C71E480D5ED5628DBAB` / `AB8D5C254DFC88CDB98B3AC497DFB5CFAE5CC9405FB311298A06BCF253834EF1`. BIOS original et media identiques. Zero entree native en interpreteur ; 16 181 429 / 121 537 678 / 120 961 754 en dynarec Debug / DebugOptimized / Release. Aucune erreur a la mesure ou a la liberation.

Le dynarec reste nettement plus lent dans les trois configurations. Release : 120 961 754 entrees pour 7 249 images, environ 16 700 entrees/image. Pistes a profiler : granularite des blocs, retours dispatcher, synchronisations et acces bus. Le compteur ne mesure pas un nombre d'instructions ni de callbacks. Aucun cout causal isole et aucune optimisation speculative appliquee.

Limites : charge hote non maitrisee ; chauffe et mesure en temps reel avancent des nombres differents d'images emulees selon le mode. Le jeu peut atteindre des phases differentes. L'identite du point de depart ne prouve pas une charge invitee identique sur toute la duree ; ces FPS ne constituent pas une mesure intrinseque du Z80 ni une preuve de regression d'un commit.
