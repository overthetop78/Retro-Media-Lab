# Acorn A4000 - constats et pistes

## Montage et reprise

A4000Machine existant : ARM250 12 MHz, RAM 4 Mio, MEMC/VIDC/IOC integres et Super I/O 82C711 avec controleur de disquette ; un lecteur, interface IDE presente avec aucun disque raccorde. RISC OS 3.11 original dans AppData. ADF Elite (Hybrid Technology, 1991) originale en lecture seule.

L'ancien contexte de bureau `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Temporary/States/A4000.bin` est essaye apres CanLoadNativeContext ; aucune reprise forcee. Le mode explicite PrepareCold permet, si necessaire, de creer un contexte actuel par demarrage normal. La scene de jeu doit etre verifiee avant les mesures. Les six passages restaurent ensuite States/A4000.Elite.bin et exigent une recapture identique octet pour octet. Aucun contexte partiel et aucune modification de production.

| Configuration | Interpréteur FPS | Dynarec FPS |
|---|---:|---:|
| Debug | 8,359 | 5,588 |
| DebugOptimized | 85,027 | 55,033 |
| Release | 88,258 | 55,897 |

## Ancien contexte de bureau

CanLoadNativeContext refuse le fichier historique A4000.bin avec les DLL actuelles. Il reste conserve ; le banc utilise explicitement PrepareCold, deja prevu, pour creer son contexte de jeu avec le code actuel. Aucun chargement force, aucune migration et aucune conclusion de defaut du code actuel sur ce seul rejet.

## Scene et contexte retenus

La demande 25/1/4/4 correspond au mot `Tech`, page imprimee 25 du manuel original conserve dans `artifacts/References/Machines/Acorn/Acorn Archimedes/Elite.Flight.Training.Manual.pdf`, premier paragraphe Computer Assisted Docking. Apres cette saisie, Espace et F1, `ScreenShots/A4000.Elite.Scene.bmp` montre le vol face a la planete et le cockpit. Contexte `States/A4000.Elite.bin` : 28155903 octets, SHA-256 `68CDFC8F1E1CF57494CDFE8FC5B6ED2D45DDAB2420FA2095002AB21464A56615`. Chaque passage exige une recapture identique octet pour octet avant chauffe 10 s et mesure 30 s.

## Controle final et pistes

Six restaurations avec recapture exacte du contexte de jeu, memes empreintes initiales CPU `90A72ED249D68C072F0EA39CE83960CF01FA208C313BAF83F61DFFB01DFB2B49` et video `A167E2EB133DF21317E140EC5A20F05CB9064E5931CD14EE3863F9854250786E`. DLL conservees concordantes, duree d'au moins 30 s, champs VIDC positifs. Zero instruction native dans les interpreteurs ; 8 291 912 / 87 498 388 / 88 850 533 dans les dynarecs Debug / DebugOptimized / Release. Mesure et liberation terminees sans erreur signalee. Le nouveau contexte est valide dans les trois configurations, contrairement a l'ancien fichier de bureau refuse.

Le dynarec reste plus lent dans les trois configurations sur ce releve ; charge hote non maitrisee. Pistes concretes a mesurer ulterieurement : callback par instruction, TryBeginInstruction et export du controle dans Arm26.Jit.Callbacks.cs ; cout des acces bus et de l'avancement des peripheriques ARM250. Les compteurs NativeInstructions/CompiledInstructions sont incrementes ensemble et ne mesurent pas la part de temps natif ni les entrees de blocs. Aucune attribution causale de l'ecart a une seule fonction, aucune optimisation speculative et aucune correction de production dans cette campagne. Les empreintes initiales ne prouvent pas une identite image/PCM exhaustive des trajectoires apres chauffe.
