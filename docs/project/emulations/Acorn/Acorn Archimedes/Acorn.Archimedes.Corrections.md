# Acorn Archimedes — constats et pistes

## Scenario graphique et references existantes

Les anciens bancs Arm26.Fps.Diagnostic et leurs builds sont conserves sous le dossier machine. Ils mesuraient le bureau RISC OS, pas un jeu : leurs etats de bureau ne sont pas presentes comme des etats Elite. Les anciennes reprises A3010/A3020/A4000 de Temporary/States restent en place pour reutilisation compatible.

Jeu local choisi : Elite (Hybrid Technology, 1991), ADF originale du dossier Archimedes. La racine contient !System, !élite et le commandant Jameson. Le nom accentue reste inchange sur le disque. Le [FileSwitch du PRM](https://www.riscos.com/support/developers/prm/fileswitch.html) accepte les jokers en nom de feuille ; `!*lite` selectionne l'application, avec * pour une suite de caracteres. Le [PRM Filer](https://www.riscos.com/support/developers/prm/filers.html) decrit Filer_Run comme l'equivalent du double-clic dans le bureau.

Montage du scenario : ARM2 8 MHz, RAM 4 Mio (extension prise en charge), MEMC1, VIDC, IOC, WD177x et RISC OS 3.11 original d'AppData. CMOS initialise avec la date de reference 1993-01-01 12:00 et un lecteur equipe. Le profil de carte et les chemins logiciels reprennent Arm26MachineFunctions et l'ancien banc ; aucun algorithme CPU ou bus ne change.

La sauvegarde complete n'est exposee que pour les cartes ARM250 ; le profil ARM2 rejoue son demarrage selon le protocole. Le demarrage du jeu est a verifier avant les mesures. Aucun patch de firmware, de jeu ou de RAM depuis l'hote.

## Preparation du lancement depuis le bureau

Le demarrage atteint le bureau RISC OS. Apres F12 et Filer_Run, la ligne de commande est encore active et ne signale pas d'erreur ; le jeu n'est pas encore visible. La recette ajoute Retour sur l'invite vide pour rendre la main au bureau et verifier l'action Filer avant mesure.

### Etape du banc avant
```csharp
Type(machine, "filer_run adfs::0.$.!*lite\r"); Frames(machine, 1200);
```

### Etape suivante a verifier
```csharp
Type(machine, "filer_run adfs::0.$.!*lite\r"); Frames(machine, 1200);
Press(machine, EmulationKey.Return, 6); Frames(machine, 1000);
```

## Ressources du jeu

La capture apres retour au bureau affiche : `System resources cannot be found - please open a directory with a !System in it`. La disquette possede ce repertoire. Le banc doit faire connaitre ses ressources au Filer avant de lancer Elite ; aucune modification de production ou du jeu.

Avant :
```csharp
Type(machine, "filer_run adfs::0.$.!*lite\r"); Frames(machine, 1200);
```
Apres :
```csharp
Type(machine, "filer_boot adfs::0.$.!system\r"); Frames(machine, 100);
Type(machine, "filer_run adfs::0.$.!*lite\r"); Frames(machine, 1200);
```

Filer_Boot supprime le message de ressources manquantes ; Elite installe son icone Jameson dans la barre du bureau. La suite du scenario selectionne cette icone par le pointeur emule (deplacement relatif puis bouton gauche), avant les mesures.

Le [manuel Elite](https://files.dcford.org.uk/file.php?id=50987019e4e7112bbf5fe0af4c178645) confirme le clic sur l'icone pour entrer dans le Cobra. Le premier mouvement du banc (208,110) depassait la plage des paquets du clavier/souris (-64..63) : le pointeur restait au-dessus de l'icone. Le protocole existant n'est pas modifie.

Avant :
```csharp
machine.SetInput(EmulationInputSnapshot.Empty with { Pointer = new EmulationPointerState(208, 110, 0, false, false, false) });
Frames(machine, 60); machine.SetInput(EmulationInputSnapshot.Empty);
```
Apres :
```csharp
foreach (var movement in new[] { (42, 48), (42, 48), (0, 47) })
{
    machine.SetInput(EmulationInputSnapshot.Empty with { Pointer = new EmulationPointerState(movement.Item1, movement.Item2, 0, false, false, false) });
    Frames(machine, 30); machine.SetInput(EmulationInputSnapshot.Empty);
}
```

La capture place le pointeur sur la zone du libelle, a gauche du pictogramme. La recette de clic ajoute un paquet (40,0) vers le vaisseau ; le menu du bureau ne constitue toujours pas une scene FPS.

## Verification du commandant

Le clic sur le pictogramme du vaisseau ouvre le jeu, qui demande page 28 / paragraphe 2 / ligne 3 / mot 2. Le manuel original archive est conserve dans `artifacts/References/Machines/Acorn/Acorn Archimedes/Elite.Flight.Training.Manual.pdf` ([source](https://www.arcarc.nl/archive/Games/E/Elite/Elite%20Flight%20Training%20Manual.pdf)). La page imprimee 28, vue PDF 18 a gauche, section Cargo Exchanges, donne `single`. Le banc saisit ce mot par le clavier normal. Aucun contournement du programme ni correction de son controle. Le [manuel de vol](https://files.dcford.org.uk/file.php?id=2092e1eeb13602755246924655d527fb) indique F1 pour quitter la station.

Suite ajoutee apres le clic :
```csharp
Capture(machine, "Archimedes.Elite.CommanderVerification");
Type(machine, "single\r"); Frames(machine, 300);
Press(machine, EmulationKey.F1, 6); Frames(machine, 600);
```

Le mot du manuel est accepte : la capture montre la presentation 3D du vaisseau, et non le controle du commandant. La recette ajoute Espace avant F1 pour passer cette presentation.

Avant :
```csharp
Type(machine, "single\r"); Frames(machine, 300);
Press(machine, EmulationKey.F1, 6); Frames(machine, 600);
```
Apres :
```csharp
Type(machine, "single\r"); Frames(machine, 300);
Capture(machine, "Archimedes.Elite.Intro");
Press(machine, EmulationKey.Space, 6); Frames(machine, 150);
Press(machine, EmulationKey.F1, 6); Frames(machine, 600);
```

## Scenario retenu et mesures

La capture `ScreenShots/Archimedes.Elite.Scene.bmp` confirme le vol face a la planete avec cockpit et etoiles, apres verification du manuel, Espace et F1. ADF originale en lecture seule : `G:/Retro/Ordinateurs/Acorn/Acorn Archimedes/Disquettes/Games [ADF]/Elite (1991)(Hybrid Technology)/Elite (1991)(Hybrid Technology).adf` ; SHA-256 `DDA043EFDAB153746715E1C1F8E47DC737F9F2C3BE16A11EF097A07FFCFBE863`. Demarrage et entrees identiques pour les six passages, chauffe 10 s puis mesure 30 s sur les champs VIDC.

| Configuration | Interpréteur FPS | Dynarec FPS |
|---|---:|---:|
| Debug | 19,235 | 10,736 |
| DebugOptimized | 180,375 | 103,138 |
| Release | 178,761 | 95,695 |

## Premier constat de performances

Release : interpreteur 178,761 FPS, dynarec 95,695 FPS (-46,47 % sur ce passage). Les empreintes CPU/video initiales sont identiques, et 116 085 341 instructions natives sont comptees dans la fenetre dynarec ; zero en interpreteur. La charge hote n'est pas maitrisee : cet ecart de modes n'isole pas une regression de commit. Pistes pour un chantier ulterieur : cout des transitions du code compile, acces bus et avancement materiel, synchronisations d'etat et replis interpretes. Aucun de ces couts n'est identifie par un profilage de cette scene ; aucune correction speculative appliquee.

## Signification du compteur et piste commune ARM26

`Arm26.Machine.NativeInstructions` expose `_cpu.NativeInstructions`. Dans `CPU/ARM/Common/ARM26/Services/Execution/Dynarec/Arm26.Jit.Callbacks.cs`, le callback de debut d'instruction appelle `TryBeginInstruction`, exporte le controle portable puis incremente NativeInstructions et CompiledInstructions ensemble. L'egalite de ces deux compteurs est donc attendue ; elle ne mesure ni les entrees de blocs, ni le nombre total de callbacks, ni la proportion de temps en code natif.

Ce callback par instruction et ses synchronisations sont une piste concrete de surcout du raccordement ARM26. Son poids n'est pas mesure ici. Toute modification eventuelle appartiendra au chantier ARM26/dynarec approprie, pas a une correction speculative du materiel Archimedes. Aucun code de production modifie.

## Controle final de la matrice

Les six JSON correspondent aux DLL conservees Reference/{configuration}, ont une duree mesuree d'au moins 30 s et des champs VIDC positifs. Empreinte CPU initiale commune : `C9B674CAE00CF18D3FE5AA6F95BC8590B698F97B0C04C2F11A5D50F1DC4CB26C` ; video initiale commune : `5CFFBB99FDEC9A30C6F238EB0CD51F6BD6109C879227D57FAE840083748E836D`. Les trois interpreteurs comptent zero instruction native ; les trois dynarecs en comptent respectivement 11 351 196, 125 804 406 et 116 085 341 (Debug, DebugOptimized, Release). Aucun echec signale au chargement, a la mesure ou a la liberation. Ces controles ne constituent pas une comparaison image/PCM exhaustive des trajectoires apres chauffe. La charge hote reste non maitrisee.

Aucune correction de production necessaire ; seuls les commandes et evenements d'entree du banc ont ete ajustes pour demarrer le jeu original. Les anciens FPS de bureau restent dans leurs rapports historiques et ne sont pas compares numeriquement a ce nouveau scenario Elite.


## Pourquoi RefreshControlInputs ne retrouve-t-il plus IocChip ?

Build Debug du commit `fe7e2ea355` : deux CS0103, ligne 179 des boards ARM2 et ARM3. La puce externe est Vl86C410 ; PinDescription est son API publique existante. Remplacer le nom obsolète, sans importer ses constantes internes.

**Corrections appliquées ; compilation non relancée.**

### `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/Archimedes/Archimedes.Board.cs`

Code remplacé :
```csharp
        var pins = IocChip.PinDescription.ControlInputMask;
```

Nouveau code appliqué :
```csharp
        var pins = Vl86C410.PinDescription.ControlInputMask;
```

### `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/Archimedes/Archimedes.Arm3.Board.cs`

Code remplacé :
```csharp
        var pins = IocChip.PinDescription.ControlInputMask;
```

Nouveau code appliqué :
```csharp
        var pins = Vl86C410.PinDescription.ControlInputMask;
```
