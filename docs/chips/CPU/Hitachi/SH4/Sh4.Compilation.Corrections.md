# SH-4 — corrections de compilation à effectuer

## Pourquoi la factory de l’interpréteur masque-t-elle celle de l’exécuteur ?

Build Debug du commit `7a1a4323e` : CS0108, ligne 213. Sh4Interpreter redéclare une factory statique qui existe déjà dans Sh4Executor et construit la même instance. Sh4.Machine.Execution.cs appelle Sh4Executor.GetSh4Interpreter. Supprimer la factory dérivée redondante, conserver la déclaration partielle et l’implémentation dans Sh4Executor. Ajouter new masquerait seulement cet avertissement en conservant le doublon.

Fichier : `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Interpreter.Execution.cs`.

### Code supprimé dans Sh4Interpreter
```csharp
    internal static Sh4Executor GetSh4Interpreter(Sh4AddressSpace addressSpace, Sh4Debugger debugger) =>
        new Sh4Interpreter(addressSpace, debugger);
```

### Code existant à conserver intégralement
```csharp
internal abstract partial class Sh4Executor
{
    internal static partial Sh4Executor GetSh4Interpreter(Sh4AddressSpace addressSpace, Sh4Debugger debugger)
    {
        var interpreter = new Sh4Interpreter(addressSpace, debugger);
        return interpreter;
    }

}
```

Aucun autre code à ajouter, aucun fichier à supprimer. Correction appliquée ; compilation non relancée.
