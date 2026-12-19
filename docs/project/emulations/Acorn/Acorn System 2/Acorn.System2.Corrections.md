# Acorn System 2 — préparation du scénario graphique

Statut au 19 décembre 2026 : machine exclue de la campagne FPS actuelle sur décision utilisateur. Sa ligne reste conservée dans le tableau. Les constats ci-dessous constituent l historique ; aucun test ni média supplémentaire n est attendu pour cette campagne.

Le profil System 2 fournit une carte CPU 6502 standard, VDU40 et cassette ; il ne comporte pas le lecteur du System 3. COS40, caractères SAA5050 et BASIC reconstruit de Chris Oddy sont présents dans AppData. Les essais historiques du COS, du calcul BASIC et de la bande sont décrits dans `docs/machines/Acorn/Acorn System/System 2/validation.md` ; ils ne sont pas présentés comme rejoués ici.

Les médias locaux examinés pour la famille System sont quatre SSD utilitaires. System 3 Utilities contient notamment SPACEIN et ZOMBY. Ces disquettes ne peuvent pas être montées sur le profil System 2 sans lui ajouter un lecteur absent. Aucun logiciel graphique sur cassette System 2 n'a été identifié dans ce dossier. Le moniteur/BASIC au repos ne remplace pas le scénario demandé.

Piste : retrouver une cassette graphique compatible ou préparer un transport cassette des octets d'un logiciel compatible à partir du disque, après vérification des adresses et du format COS. Aucun RAM patch, lecteur fictif ni correction de production appliqués. Cellules FPS laissées vides en attendant un scénario valide.

## Verification du montage restant - 19 decembre 2026

La lecture actuelle de SystemFunctions confirme RAM 2000-3FFF plus RAM CPU, BASIC optionnel de 4096 octets en C000-CFFF, VDU40 et cassette ; le lecteur reste reserve aux System 3/4/5. AcornSystemMachine.Media expose bien InsertTape, ConfigureTape et IEmulatorTapeTransport. Le transport direct waveform est deja valide historiquement avec SAVE/LOAD, sans que cela constitue un jeu graphique.

L'ATBASIC du disque System 3 Utilities charge 8191 octets en C000 et suppose le RAM superieur du System 3 ; ce binaire ne doit pas etre plaque sur le profil System 2 et sa ROM BASIC 4 Kio. SPACEIN pourrait etre examine avec le BASIC System 2 et un transport cassette conforme, mais sa compatibilite et son encodage de chargement ne sont pas etablis ici. Aucun fichier cassette graphique local System 2 identifie dans le dossier de medias de cette famille. Ces limites de scenario ne sont pas des defauts d'emulation confirmes et ne justifient aucune correction de production. Les cases restent non mesurees ; les machines disposant d'un scenario externe valide peuvent continuer.
