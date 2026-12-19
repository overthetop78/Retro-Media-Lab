# Sega Master System - constats et pistes

## Reference reutilisee

Space Harrier (Europe), cartouche originale `G:/Retro/Consoles/SEGA/Master System - Mark III/Space Harrier (Europe).sms`. Configuration MasterSystem I PAL, manette au port 0 et contexte `References/Input.SmsI.HangOnSafari.SpaceHarrier.Reference.json` et `.state` deja verifies en jeu. BIOS original `SMS BIOS V2.4 + Hang On & Safari Hunt.sms` lu directement dans AppData par FirmwarePaths, empreinte attendue `E9EB04EC80DED8658F765C4ECA75CDBE23CBC7D8FED73F9C3DB7A868DBF649FF` verifiee avant initialisation. Aucune copie de BIOS dans le dossier du banc.

Le banc propre a cette machine restaure son contexte historique, exige une recapture identique octet pour octet et publie une trame commune en interpreteur avant selection du mode Z80 ; chauffe 10 s puis mesure 30 s. Sequence video est incrementee apres execution complete de la trame VDP, frameskip desactive. Les anciennes captures et mesures de tests d'entree restent conservees ; leur protocole differe. Aucune modification de production.

| Configuration | Interpréteur FPS | Dynarec FPS |
|---|---:|---:|
| Debug | 184,061 | 31,167 |
| DebugOptimized | 3599,404 | 231,565 |
| Release | 3644,591 | 229,752 |

## Preparation validee

Le build Release compile, le BIOS original correspond a l'empreinte attendue, LoadState accepte la reference historique et SaveState reproduit exactement ses octets. La capture actuelle confirme Space Harrier en partie. Le contexte original reste inchange ; une seule trame commune est executee en interpreteur pour publier l'image initiale avant la selection du moteur de mesure.

## Controle final et pistes

Six resultats verifies, durees d'au moins 30 s, images terminees positives et DLL conservees concordantes. Contexte original recapture a l'identique ; memes empreintes CPU/video initiales `CF98CBFB80F84333B647C142074EC12753304BCE2415DAF8D911270222B0B3D6` / `1ABA5CDDA77C58AB5BF4202538EDAEDF85FCC6CDDE1B3BA4EDA7AB3850503ADE`. BIOS original et media identiques. Zero entree native en interpreteur ; 15 574 926 / 115 956 986 / 115 206 274 en dynarec Debug / DebugOptimized / Release. Aucune erreur a la mesure ou a la liberation.

Le dynarec reste nettement plus lent dans les trois configurations. Release : 115 206 274 entrees pour 6 893 images, environ 16 700 entrees/image. Pistes a profiler : granularite des blocs, retours dispatcher, synchronisations et acces bus. Le compteur ne mesure pas un nombre d'instructions ni de callbacks. Aucun cout causal isole et aucune optimisation speculative appliquee.

Limites : charge hote non maitrisee ; chauffe et mesure en temps reel avancent des nombres differents d'images emulees selon le mode. Le jeu peut atteindre des phases differentes. L'identite du point de depart ne prouve pas une charge invitee identique sur toute la duree ; ces FPS ne constituent pas une mesure intrinseque du Z80 ni une preuve de regression d'un commit.

## Campagne FPS MAJ 2 — quel problème reste constaté ?

Commit `973acc91b`. Master System I PAL, Space Harrier (Europe), BIOS et état de référence existants conservés. Builds reconstruits dans Current/Debug, Current/DebugOptimized et Current/Release ; manifests avec empreintes des DLL. Dix secondes de chauffe et trente secondes mesurées par passage, sans profileur. Les six résultats sont inscrits sous Référence dans la ligne MAJ 2 du référentiel FPS.

| Configuration | Interpréteur | Dynarec | Rapport temps/image D/I | Écart dynarec / référence |
|---|---:|---:|---:|---:|
| Debug | 354.106 FPS | 31.152 FPS | ×11.37 | -0.05 % |
| DebugOptimized | 3865.884 FPS | 213.988 FPS | ×18.07 | -7.59 % |
| Release | 4006.319 FPS | 187.378 FPS | ×21.38 | -18.44 % |

Le dynarec demeure nettement plus lent dans les trois configurations. Les passages optimisés sont également sous leurs références historiques. Ces résultats ne montrent donc pas de gain du dynarec pour cette machine. Une mesure par cas sous charge hôte non maîtrisée ne suffit pas à isoler la cause ou à établir la reproductibilité de chaque écart historique.

Activité native pendant les fenêtres mesurées :

| Configuration | Entrées natives | Images | Entrées natives/image |
|---|---:|---:|---:|
| Debug | 15560003 | 935 | 16641.71 |
| DebugOptimized | 107665044 | 6420 | 16770.26 |
| Release | 94471685 | 5622 | 16803.93 |

Ces compteurs montrent une fréquence élevée d’entrées natives ; ils ne donnent ni la longueur des blocs ni le nombre de callbacks. Pistes à examiner : granularité du frontend Z80, passages natif/géré, synchronisations d’état et coûts des accès bus. Aucune de leurs contributions n’est mesurée séparément par cette campagne ; aucune correction supplémentaire n’est appliquée.

Les six passages se terminent avec un code de sortie nul ; l’état est restauré avec aller-retour identique et les empreintes initiales CPU/vidéo, firmware et média correspondent entre configurations. Ce contrôle de départ ne remplace pas une validation complète des comportements en cours d’exécution. Les trois builds réussissent avec l’avertissement NU1900 de consultation NuGet indisponible ; aucune erreur de compilation. Builds, états et références conservés. Aucun commit.
