# 32X — corrections et pistes

## Space Harrier

Configuration PAL et contexte Input.32X.SpaceHarrier.Reference existants, stage 1 score 1210, cartouche originale G:/Retro. Les trois BIOS originaux 32X sont controles par SHA du manifeste et lus directement via FirmwarePaths. Contexte 2606F9603EF7842D04D867F0BA08E1D7EF65B97F8B0399B1F1704AA9842C3257 recapture integralement. M68000, Z80 et deux SH7095 selectionnes par leurs API ; entrees natives distinctes. Les SH2 exposent leurs diagnostics via le moteur existant, lus uniquement aux deux bornes de mesure par reflexion du banc ; aucun profilage de duree ni callback ajoute. Chauffe 10 s puis 30 s, finally.

| Configuration | Interpréteur FPS | Dynarec FPS |
|---|---:|---:|
| Debug | 9,260 | 1,255 |
| DebugOptimized | 97,735 | 7,497 |
| Release | 88,472 | 7,238 |

## Contrat flottant du frontend SH-2 generique

Constat statique avant la matrice : Sh2.Generic.Jit.Frontend expose UsesGuestFloatingEnvironment=false, mais Sh2.Generic.IR.Builder conserve floatingStatusObservable=true par defaut. ExecutionEngine reporte la premiere declaration dans CodeOptions et CodeIdentity refuse la contradiction, comme le blocage M68000 deja constate. Le Prepare interprete reussit et restaure le contexte exactement ; aucun echec d execution SH2 natif n est presente comme observe a ce stade.

Fichier `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Services/Dynarec/Sh2.Generic.IR.Builder.cs`.
Avant :
```csharp
_b = new J.Builder(key, layout.StateBytes);
```
Apres :
```csharp
_b = new J.Builder(key, layout.StateBytes, floatingStatusObservable: false);
```

Ce SH-2 n a pas de FPU. Aligner le bloc entier sur le contrat declare ne change aucune instruction ni aucun timing ; la verification commune reste intacte. La mesure native devra confirmer l execution effective des deux SH7095, avec les compteurs du moteur commun existants.

## Rejet structurel SH-2 observe en jeu

Release interpreteur : 88,869 FPS. Le passage natif echoue des la chauffe dans Jit.Verify appele par Sh2<TBus>.PortableInstructionEmitter.Compile/Builder.Finish. Ce rejet est distinct du contrat flottant corrige : il intervient pendant la verification structurelle avant CodeIdentity. Le coeur est libere dans finally et la campagne attend la correction. Diagnostic Debug avec symboles du build deja conserve, sans changement du validateur.

### Cause et correction des decalages 64 bits

Le build Debug situe le rejet dans `Jit.IR.Verification.cs:115` : une operation de decalage exige un compte I32, meme lorsque la valeur et le resultat sont I64. Quatre expressions du frontend generique construisent le compte 32 avec `Constant(32UL)`, donc I64. Elles concernent extraction/assemblage MACH/MACL, la fenetre DT et DIV1. La largeur de la donnee ne doit pas determiner le type du compte. Aucun algorithme ni nombre de bits ne change.

Dans `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Constants/Sh2.Generic.Jit.Constants.cs`, ajouter apres RegisterCount/RegisterBytes :
```csharp
internal const uint RegisterBits = sizeof(uint) * 8;
```

Dans `Services/Dynarec/Sh2.Generic.IR.Builder.cs`, avant :
```csharp
private J.Value AccumulatorHigh => Low32(_b.Binary(J.IrOp.ShiftRight, Accumulator, _b.Constant(32UL), J.IrType.I64));
private void StoreAccumulatorParts(J.Value high, J.Value low)
    => StoreAccumulator(_b.Binary(J.IrOp.Or,
        _b.Binary(J.IrOp.ShiftLeft, Wide(high, false), _b.Constant(32UL), J.IrType.I64),
        Wide(low, false), J.IrType.I64));
```
Apres :
```csharp
private J.Value AccumulatorHigh => Low32(_b.Binary(J.IrOp.ShiftRight, Accumulator, U(N.RegisterBits), J.IrType.I64));
private void StoreAccumulatorParts(J.Value high, J.Value low)
    => StoreAccumulator(_b.Binary(J.IrOp.Or,
        _b.Binary(J.IrOp.ShiftLeft, Wide(high, false), U(N.RegisterBits), J.IrType.I64),
        Wide(low, false), J.IrType.I64));
```

Dans `Services/Dynarec/Sh2.Generic.IR.Arithmetic.cs`, avant :
```csharp
J.Value clocks = Low32(_b.Binary(J.IrOp.ShiftRight, window, _b.Constant(32UL), J.IrType.I64));
J.Value high = Low32(_b.Binary(J.IrOp.ShiftRight, result, _b.Constant(32UL), J.IrType.I64));
```
Apres, aux memes emplacements respectifs DT et DIV1 :
```csharp
J.Value clocks = Low32(_b.Binary(J.IrOp.ShiftRight, window, U(N.RegisterBits), J.IrType.I64));
J.Value high = Low32(_b.Binary(J.IrOp.ShiftRight, result, U(N.RegisterBits), J.IrType.I64));
```

Le validateur commun est conserve. Validation par reprise du passage natif de Space Harrier et ses compteurs effectifs ; les autres machines attendent. Les anciens tests Sh2X64 emploient des selecteurs historiques et ne seront pas presentes comme preuve sans verification de leur routage.

Passage Debug apres correction termine : 38 trames en 30,269 s, 9 349 687 entrees SH2 maitre et 13 727 998 esclave ; M68000 et Z80 positifs egalement. Les empreintes initiales correspondent au passage interprete. Le debit tres bas est conserve comme constat de performance, sans nouvelle optimisation. Le premier Release interpreteur 88,869 FPS reste une reference diagnostique avant remplacement par les binaires contenant toutes les corrections.

Six passages termines sans erreur apres correction : recapture, medias et empreintes initiales CPU/video communs ; empreintes des trois DLL conservees verifiees. Zero entree native en interpreteur et activite des quatre CPU en dynarec. Video 0508CBC63C8DCC23D034D264A76AE35E915B7904865E01F3BC983698124B74B3 ; CPU combines CDD391ED73720E0CE40F682881A71C96A7ABBA4EF84FA647D7E72C1CB2E90D11. Les quatre frontends sont fermes par leur proprietaire en fin de passage.

Pistes : granularite SH2 et M68000 par corps d instruction, helpers, synchronisations et retours au moteur. En Release, 53 702 719 entrees maitre et 78 767 171 esclave pour 218 trames ; aucun nombre de callbacks deduit de ces compteurs. Le nouveau moteur est tres lent : ce resultat ne justifie pas une optimisation speculative pendant la campagne. Les corrections de types IR et de contrat flottant ne changent pas les timings materiels. Aucun autre composant modifie pour compenser cette lenteur.

Limites : charge hote non maitrisee ; progression invitee differente avec la chauffe/mesure en secondes reelles. Les empreintes initiales ne prouvent pas toute la trajectoire native ni une charge identique pendant 30 s. La faible quantite d images en Debug natif augmente aussi la quantification temporelle. Aucun gain causal revendique ; builds et contexte conserves.
