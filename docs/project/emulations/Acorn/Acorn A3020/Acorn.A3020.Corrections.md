# Acorn A3020 - constats et pistes

## Montage et reprise

A3020Machine existant : ARM250 12 MHz, RAM 4 Mio, MEMC/VIDC/IOC integres et Super I/O 82C711 avec controleur de disquette ; un lecteur, interface IDE presente avec aucun disque raccorde. RISC OS 3.11 original dans AppData. ADF Elite (Hybrid Technology, 1991) originale en lecture seule.

L'ancien contexte de bureau `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Temporary/States/A3020.bin` est essaye apres CanLoadNativeContext ; aucune reprise forcee. Le mode explicite PrepareCold permet, si necessaire, de creer un contexte actuel par demarrage normal. La scene de jeu doit etre verifiee avant les mesures. Les six passages restaurent ensuite States/A3020.Elite.bin et exigent une recapture identique octet pour octet. Aucun contexte partiel et aucune modification de production.

| Configuration | Interpréteur FPS | Dynarec FPS |
|---|---:|---:|
| Debug | 8,328 | 5,574 |
| DebugOptimized | 81,333 | 54,815 |
| Release | 75,818 | 52,627 |

## Ancien contexte de bureau

CanLoadNativeContext refuse le fichier historique A3020.bin avec les DLL actuelles. Il reste conserve ; le banc utilise maintenant explicitement PrepareCold, deja prevu, pour creer son contexte de jeu avec le code actuel. Aucun chargement force et aucune migration. Le rejet de ce seul ancien fichier ne prouve pas un defaut des restaurations actuelles.

## Scene et contexte retenus

La demande 25/1/4/4 correspond au mot `Tech`, page imprimee 25 du manuel original conserve dans `artifacts/References/Machines/Acorn/Acorn Archimedes/Elite.Flight.Training.Manual.pdf`, premier paragraphe Computer Assisted Docking. Apres cette saisie, Espace et F1, la capture `ScreenShots/A3020.Elite.Scene.bmp` montre le vol face a la planete et le cockpit. Contexte `States/A3020.Elite.bin` : 28155903 octets, SHA-256 `9F13D34C34E588184747F0B12598719F8117A0E1B2C1A2B7F1C1E5B726C32F3B`. Chaque passage exige une recapture identique octet pour octet avant chauffe 10 s et mesure 30 s.

## Controle final et pistes

Six restaurations avec recapture exacte du contexte de jeu, memes empreintes initiales CPU `90A72ED249D68C072F0EA39CE83960CF01FA208C313BAF83F61DFFB01DFB2B49` et video `A167E2EB133DF21317E140EC5A20F05CB9064E5931CD14EE3863F9854250786E`. DLL conservees concordantes, duree d'au moins 30 s, champs VIDC positifs. Zero instruction native dans les interpreteurs ; 8 281 651 / 86 980 070 / 83 142 140 dans les dynarecs Debug / DebugOptimized / Release. Mesure et liberation terminees sans erreur signalee. Le nouveau contexte est valide dans les trois configurations, contrairement a l'ancien fichier de bureau refuse.

Le dynarec reste plus lent dans les trois configurations sur ce releve ; charge hote non maitrisee. Pistes concretes a mesurer ulterieurement : callback par instruction, TryBeginInstruction et export du controle dans Arm26.Jit.Callbacks.cs ; cout des acces bus et de l'avancement des peripheriques ARM250. Les compteurs NativeInstructions/CompiledInstructions sont incrementes ensemble et ne mesurent pas la part de temps natif ni les entrees de blocs. Aucune attribution causale de l'ecart a une seule fonction, aucune optimisation speculative et aucune correction de production dans cette campagne. Les empreintes initiales ne prouvent pas une identite image/PCM exhaustive des trajectoires apres chauffe.
