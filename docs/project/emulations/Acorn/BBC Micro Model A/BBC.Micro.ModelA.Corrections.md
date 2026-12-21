# BBC Micro Model A — corrections

## Pourquoi le canal Winchester ACB4000 ne retrouve-t-il plus CellsPerByte ?

Build Debug du commit `fe7e2ea355` : CS0103, ligne 172. Le canal référençait Aic250MfmConstants alors que le contrat public existant est Aic250MfmFormat. Employer ce contrat, comme le fait déjà Acb4000.Mfm.Constants.cs. Le défaut concerne l’option Winchester BBC partagée ; il n’établit pas un problème du CPU ou du Dynarec.

**Correction appliquée ; compilation non relancée.**

Fichier : `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/BbcMicro/Common/Hardware/Winchester/ACB4000/Services/Acb4000.Read.Channel.cs`.

### Import ajouté
```csharp
using Aic250MfmFormat = RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Contracts.Aic250MfmFormat;
```

### Code remplacé
```csharp
        if (fieldCells != Aic250MfmConstants.CellsPerByte) return Acb4000FieldKind.None;
```

### Nouveau code appliqué
```csharp
        if (fieldCells != Aic250MfmFormat.CellsPerByte) return Acb4000FieldKind.None;
```
