# Acorn Electron — constats et pistes

## Preparation du scenario

Jeu local : Elite (Acornsoft, 1984), UEF du dossier Electron. Montage ElectronMachine existant : 6502A, RAM 32 Kio partagee avec la video et ULA Electron, BASIC et MOS du fichier combine original `Acorn Electron BASIC MOS.bin` lu dans AppData. La fabrique fournit les premiers 16 Kio a BASIC et les derniers a MOS.

Le lecteur du profil est une cassette. Le banc utilise ReadTapeAsync avec le meme identifiant `acorn-bbc` que le coeur, puis InsertTape et le transport existant. Lecture du signal original a vitesse 100 %, mode RealTime par rapport au temps emule. Aucune injection de programme, extension disque ou modification de firmware.

Le clavier Electron consomme les contacts physiques ; HostCharacters n'est pas utilise par son adaptateur. Le banc doit donc envoyer Shift+2 pour les guillemets de CHAIN, et non le helper de ponctuation BBC/Atom. Le contexte machine n'est pas expose ; chargement identique rejoue avant les mesures. Le demarrage et l'entree dans le jeu restent a verifier avant publication FPS.

## Chargement reussi et entree en vol

La bande decodee dure 261,6 s. La capture montre le vaisseau de presentation Elite et le choix Load New Commander, apres le chargement. Le transport reste Playing quand le programme coupe le moteur ; le banc rejoue donc son budget de champs derive de la duree de la bande, sans supposer que Playing prouve une lecture active.

La [documentation de la version Electron d'Elite](https://elite.bbcelite.com/electron/releases.html) indique FUNC-1 pour lancer depuis la station. Le montage ElectronKeyboardMap porte FUNC sur Tab. La recette ajoute N, Espace et Tab+1 avant de verifier le vol ; aucun changement du clavier de production.

Fichier : `artifacts/Tests_Machines/Acorn/Acorn Electron/Benchmarks/Acorn.Electron.Fps.Reference.cs`.

### Code remplace apres le chargement
```csharp
Frames(machine, 300);
if (configuration.StartsWith("Prepare", StringComparison.Ordinal))
```

### Nouveau code
```csharp
Frames(machine, 300);
Capture(machine, "Acorn.Electron.Elite.Loaded");
Type(machine, "N"); Frames(machine, 150);
Press(machine, EmulationKey.Space, 6);
machine.SetInput(EmulationInputSnapshot.Empty with {
    Keys = new HashSet<EmulationKey> { EmulationKey.Tab, EmulationKey.D1 } });
Frames(machine, 6); machine.SetInput(EmulationInputSnapshot.Empty); Frames(machine, 300);
if (configuration.StartsWith("Prepare", StringComparison.Ordinal))
```

## Vol valide et mesures

La capture apres N, Espace et Tab+1 montre Front View, la station, les etoiles et le cockpit en vol. Le logiciel est charge par le signal cassette et les commandes normales du clavier. Aucun correctif de production n'a ete necessaire. Le meme demarrage est rejoue avant chaque passage ; les empreintes initiales CPU et video sont relevees apres cette recette.

Chauffe 10 s puis mesure 30 s, difference du compteur de champs de la video Electron. Base Git 36107b1f9 + worktree, charge hote non isolee ; empreintes ROM, UEF, CPU et video initiale dans chaque JSON. Les trois builds et les captures sont conserves.

| Configuration | Interpréteur FPS | Dynarec FPS |
|---|---:|---:|
| Debug | 42,049 | 11,287 |
| DebugOptimized | 285,620 | 63,489 |
| Release | 303,096 | 60,822 |

## Controle final et pistes

Six passages termines. Les empreintes initiales CPU et video concordent, ainsi que l'UEF et le firmware. Zero entree native en interpreteur ; dynarec : 7089633 entrees Debug, 40290136 DebugOptimized, 38587476 Release. Les DLL correspondent aux empreintes publiees ; builds et captures conserves.

La lenteur du dynarec reste nette. Pistes : granularite de Step dans la boucle Electron, synchronisations et callbacks du 6502, puis cout des acces RAM partages avec l'ULA. Ces compteurs n'isolent pas la contribution de chaque couche. Aucun correctif de production ni optimisation appliques pendant cette campagne. La scene valide le chargement et l'entree en vol ; elle ne constitue pas une validation exhaustive du jeu ou du PCM.

La reprise machine complete n'est pas exposee. Piste distincte pour les prochains travaux : contexte CPU/RAM, ULA et video, clavier, lecteur cassette et phases temporelles, a raccorder ensemble sans annoncer de sauvegarde partielle. Le protocole actuel utilise son demarrage rejoue autorise.
