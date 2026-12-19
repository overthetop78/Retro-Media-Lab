# Acorn A3010 - constats et pistes

## Montage et reprise

A3010Machine existant : ARM250 12 MHz, RAM 4 Mio, VIDC/MEMC/IOC integres et Super I/O 82C711 avec controleur de disquette, un lecteur, sans IDE. RISC OS 3.11 original lu dans AppData. ADF Elite (Hybrid Technology, 1991) originale en lecture seule.

Le contexte de bureau deja conserve `artifacts/Tests_Machines/Acorn/Acorn Archimedes/Temporary/States/A3010.bin` est charge uniquement apres validation CanLoadNativeContext. La recapture doit etre identique octet pour octet. Il sert au lancement, pas de scene de jeu. Le banc cree ensuite `States/A3010.Elite.bin` avec CaptureState, pour les six passages et leur controle de restauration exacte. Aucun contexte partiel ni modification de production.

| Configuration | Interpréteur FPS | Dynarec FPS |
|---|---:|---:|
| Debug | 8,899 | 5,858 |
| DebugOptimized | 85,921 | 57,835 |
| Release | 91,788 | 55,156 |

## Ancien contexte de bureau

La validation actuelle CanLoadNativeContext refuse le fichier historique A3010.bin. Son en-tete annonce bien ARM250 12 MHz et des cycles memoire de 2 ticks ; cette lecture ne suffit pas a valider ses sous-contextes. Le fichier reste conserve. Aucun defaut de sauvegarde du code actuel n'est deduit de ce seul rejet d'un ancien fichier. La preparation explicite PrepareCold recree un etat avec les API actuelles, puis les six passages verifieront la recapture exacte. Aucun repli silencieux ni chargement force.

Avant :
```csharp
            const string desktopState = "artifacts/Tests_Machines/Acorn/Acorn Archimedes/Temporary/States/A3010.bin";
            byte[] desktop = File.ReadAllBytes(desktopState);
            if (!machine.CanLoadNativeContext(desktop)) throw new InvalidDataException("Existing A3010 desktop state is incompatible.");
            machine.RestoreState(desktop);
            if (!desktop.AsSpan().SequenceEqual((byte[])machine.CaptureState())) throw new InvalidDataException("Desktop state roundtrip differs.");
            Console.WriteLine("A3010 desktop state restored exactly; starting Elite.");
```
Apres :
```csharp
            if (configuration == "PrepareCold")
            {
                for (int frame = 0; frame < 1000; frame++)
                {
                    Frames(machine, 1);
                    if ((frame + 1) % 250 == 0) Console.WriteLine($"A3010 cold boot {frame + 1}/1000.");
                }
            }
            else
            {
            const string desktopState = "artifacts/Tests_Machines/Acorn/Acorn Archimedes/Temporary/States/A3010.bin";
            byte[] desktop = File.ReadAllBytes(desktopState);
            if (!machine.CanLoadNativeContext(desktop)) throw new InvalidDataException("Existing A3010 desktop state is incompatible.");
            machine.RestoreState(desktop);
            if (!desktop.AsSpan().SequenceEqual((byte[])machine.CaptureState())) throw new InvalidDataException("Desktop state roundtrip differs.");
            Console.WriteLine("A3010 desktop state restored exactly; starting Elite.");
            }
```

## Verification propre a cette machine

La premiere recette A3010 atteint bien le controle du commandant, mais demande 25/1/4/4. Le mot Archimedes/A3000 ne convient donc pas ; le bureau affiche apres echec ne peut pas etre retenu comme contexte de jeu. Le manuel imprime page 25, premier paragraphe de Computer Assisted Docking, ligne 4, mot 4, donne `Tech` (vue PDF 16, page droite). Le banc saisit ce mot et recree son contexte ; le programme du jeu reste intact.

Avant :
```csharp
Type(machine, "single\r"); Frames(machine, 300);
```
Apres :
```csharp
Type(machine, "tech\r"); Frames(machine, 300);
```

## Contexte de jeu retenu

La capture `ScreenShots/A3010.Elite.Scene.bmp` confirme le vol face a la planete et le cockpit apres saisie correcte, Espace et F1. Contexte complet `States/A3010.Elite.bin` : 28139340 octets, SHA-256 `D28EF38B8992BA004FEA7E5211D964CFEC4298FC2359B027A0B696E13DBD52EC`. Les six mesures restaurent ce fichier puis comparent la recapture octet pour octet avant chauffe 10 s et mesure 30 s. Le fichier historique de bureau refuse reste conserve ; le rendu temporaire du manuel est supprime apres lecture.

## Controle final et pistes

Les six passages ont restaure le meme contexte complet, avec recapture identique octet pour octet, avant de selectionner leur moteur. CPU initial commun `90A72ED249D68C072F0EA39CE83960CF01FA208C313BAF83F61DFFB01DFB2B49`, video initiale commune `A167E2EB133DF21317E140EC5A20F05CB9064E5931CD14EE3863F9854250786E`. DLL conservees concordantes, duree d'au moins 30 s, champs VIDC positifs. Les interpreteurs comptent zero instruction native ; les dynarecs Debug / DebugOptimized / Release : 8 683 554 / 92 147 324 / 87 684 159. Mesure et liberation terminees sans erreur signalee. Le refus du contexte historique n'empeche donc pas les restaurations du nouveau contexte genere avec le code courant.

Le dynarec reste plus lent dans les trois configurations sur ce releve ; charge hote non maitrisee. Pistes : callback par instruction et export du controle dans `Arm26.Jit.Callbacks.cs`, transitions du moteur et cout de l'avancement des peripheriques ARM250. Les compteurs NativeInstructions/CompiledInstructions sont incrementes ensemble et ne mesurent pas la part de temps natif ni les entrees de blocs. Aucun cout causal isole par ces FPS, aucune optimisation speculative appliquee. Aucune correction de production necessaire au lancement et a la reprise. Ces controles ne comparent pas exhaustivement les trajectoires image/PCM apres chauffe.
