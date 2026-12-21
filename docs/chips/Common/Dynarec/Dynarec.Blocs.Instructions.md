# Dynarec — exécution par blocs d’instructions

## Origine et portée

Comparaison fournie par ChatGPT entre `ae54dc7f9c766a0b281bd242e5dd5e68a479b81e` et `90ca63a4e5b2810a94221602e6aea8b5eee8d376`. Les constats et les remplacements ci-dessous proviennent de cet audit ; leur transcription ne constitue pas une nouvelle vérification indépendante ni une mesure de leur coût respectif. Les deux révisions délimitent la comparaison, sans présumer que le worktree actuel leur est identique.

Les propositions de code Z80 sont conservées intégralement pour examen. Elles réduisent certains transferts d’état ; elles ne rétablissent pas, à elles seules, l’ensemble de l’exécution par blocs décrite ensuite.

## Différences signalées par ChatGPT

| Partie | Ancien code | Code actuel |
|---|---|---|
| **Z80** | Jusqu’à 16 instructions par bloc, cycles calculés en natif, chaînage natif | Acquisition et exécution séparées, helpers de cycles et de fin avec recopie d’état |
| **M68000** | Jusqu’à 64 instructions par bloc, liens entre blocs | Un corps d’instruction par `Runtime.Run`, terminé par `Stop` |
| **SH‑4 flottant** | Chemin natif avec gardes et repli pour les cas exceptionnels | Repli protégé systématique pour les opérations `HasFpscrEffects`, sauf les comparaisons |
| **Optimiseur Common** | Les anciens émetteurs conservaient leurs registres selon leurs besoins | `ForwardLocals` oublie toutes les valeurs d’état après chaque service ou accès mémoire, sans exploiter les effets précis |

**1. Le Z80 paie son infrastructure même pour un `NOP`.**

Dans [l’ancien `Z80X64Block`](https://github.com/overthetop78/Retro-Media-Lab/blob/ae54dc7f9c766a0b281bd242e5dd5e68a479b81e/src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Compilation/Z80X64Block.cs#L28), la boucle compile jusqu’à 16 instructions, ajoute directement les cycles et saute vers le bloc suivant.

Dans [le compilateur actuel](https://github.com/overthetop78/Retro-Media-Lab/blob/90ca63a4e5b2810a94221602e6aea8b5eee8d376/src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.Compilation.Compiler.cs#L40), un `NOP` ordinaire traverse :

- `Boundary` : callback `Before`, import et export ;
- `Execute` : callback `Charge`, import et export ;
- fin : callback `Finish`, import et export.

**Trois callbacks et six copies d’état pour une instruction qui ne fait rien.** L’alternance `Boundary → Execute → Boundary` change réellement de domaine : la correction récente des faux changements de domaine ne supprime donc pas ces retours.

Deux de ces synchronisations sont directement inutiles : `USE_CYCLES` ne fait qu’une addition, et `AbandonPortable` ne fait que remettre la continuation à `Boundary`.

Dans `src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.Dynarec.Services.cs`, remplacer entièrement l’implémentation de `Charge` :

```csharp
        void IZ80InstructionNativeServices.Charge(
            Dynarec.NativeContext* context,
            uint table,
            uint opcode,
            uint enabled)
        {
            uint[] words = _cpu.PortableWords;

            try
            {
                if (enabled != 0)
                {
                    int[] clocks = checked((int)table) switch
                    {
                        0 => _cpu.cc_op,
                        1 => _cpu.cc_cb,
                        2 => _cpu.cc_ed,
                        3 => _cpu.cc_xy,
                        4 => _cpu.cc_xycb,
                        Z80InstructionCompilationConstants.ExtraTable
                            => _cpu.cc_ex,
                        _ => throw new InvalidOperationException(
                            Z80InstructionCompilationConstants.StateError)
                    };

                    uint cost = unchecked((uint)(
                        (uint)clocks[checked((int)opcode)] *
                        _cpu._cycleRatio >>
                        _cpu._cycleShift));

                    int slot =
                        (int)Z80InstructionCompilationConstants.Word.Cycles;

                    words[slot] = unchecked(words[slot] + cost);
                }
            }
            finally
            {
                ulong mode = _cpu.PortableMode;

                int offset =
                    Z80InstructionCompilationConstants.ModeOffset /
                    sizeof(uint);

                words[offset] = (uint)mode;
                words[offset + 1] = (uint)(
                    mode >> Z80InstructionCompilationConstants.StateBits);

                offset =
                    Z80InstructionCompilationConstants.VariantOffset /
                    sizeof(uint);

                words[offset] = 0;
                words[offset + 1] = 0;

                context->Location = new(
                    words[(int)Z80InstructionCompilationConstants.Word.Pc],
                    mode,
                    0,
                    0);
            }
        }
```

Cela conserve le calcul exact de `USE_CYCLES`, avec le ratio courant, sans recopier les registres pour modifier uniquement les cycles.

Dans `src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.Compilation.Builder.cs`, remplacer entièrement `Finish` :

```csharp
            private void Finish()
            {
                Store(
                    Z80InstructionCompilationConstants.Word.Continuation,
                    Const((uint)
                        Z80InstructionCompilationConstants.Stage.Boundary));

                _b.Effect(
                    Dynarec.IrOp.StoreState,
                    _b.Constant(
                        Dynarec.DataType.I64,
                        (ulong)
                            Z80InstructionCompilationConstants.Stage.Boundary),
                    Dynarec.Value.None,
                    Dynarec.Value.None,
                    auxiliary: Field(
                        Z80InstructionCompilationConstants.ModeOffset));

                _exit = Dynarec.ExitReason.None;
            }
```

La fin d’instruction devient deux écritures natives au lieu d’un callback avec import/export.

Dans `Z80.Compilation.Constants.cs`, actualiser les révisions correspondantes :

```csharp
    internal const ulong FrontendRevision = 3;
    internal const ulong HelperRevision = 4;
```

**2. Le M68000 a perdu l’exécution par blocs.**

L’ancien [`M68000X64Block.TryCompile`](https://github.com/overthetop78/Retro-Media-Lab/blob/ae54dc7f9c766a0b281bd242e5dd5e68a479b81e/src/RetroMediaLab.Chips/CPU/Motorola/M68000/Execution/Compilation/M68000X64Block.cs#L45) utilisait par défaut **64 instructions** et pouvait chaîner les blocs.

L’actuel [`PortableInstructionEmitter.Compile`](https://github.com/overthetop78/Retro-Media-Lab/blob/90ca63a4e5b2810a94221602e6aea8b5eee8d376/src/RetroMediaLab.Chips/CPU/Motorola/M68000/Execution/Services/Dynarec/M68000.Compilation.Compiler.cs#L32) termine chaque corps par :

```csharp
            Call(M68000NativeConstants.Helper.Finish);
            _b.Effect(Dynarec.IrOp.ChargeCycles, Dynarec.Value.None,
                Dynarec.Value.None, Dynarec.Value.None,
                immediate: M68000NativeConstants.BodyBudget);
            _b.Exit(Dynarec.ExitReason.Stop, CurrentDestination());
```

`BodyBudget` vaut **1**, et `ExecuteBody` appelle le runtime pour ce seul corps. Le coût de session, dispatch et sortie est donc payé instruction par instruction. Changer simplement `Stop` en `None` serait incorrect : le frontend et sa gestion des frontières sont actuellement construits autour de ce quantum unique.

**3. Le SH‑4 a perdu une partie de son calcul flottant natif.**

L’ancien `Sh4.XbyakBaseCompiler.GenerateTypedFloating` émettait les opérations SSE, collectait leur statut et conservait un repli pour les cas exceptionnels.

Dans [l’actuel `TryEmitTypedFloating`](https://github.com/overthetop78/Retro-Media-Lab/blob/90ca63a4e5b2810a94221602e6aea8b5eee8d376/src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Compilation.Floating.Status.cs#L46), toute opération marquée `HasFpscrEffects`, hors comparaisons, appelle `EmitProtectedFloating`. Celui-ci finit dans :

```csharp
Sh4OpcodeTable.ExecuteProtectedFallback(
    _driver, _context, first, second);
```

**Le chemin natif des cas ordinaires n’a pas été porté intégralement.** Le rétablir exige aussi de reprendre la gestion FPSCR de l’ancien émetteur ; retirer seulement ce garde ferait perdre la correction des flags et exceptions.

**4. Le Common amplifie ces coûts.**

Dans [`RegionOptimizer.ForwardLocals`](https://github.com/overthetop78/Retro-Media-Lab/blob/90ca63a4e5b2810a94221602e6aea8b5eee8d376/src/RetroMediaLab.Chips/Common/Dynarec/Compilation/Dynarec.Optimizations.cs#L55), tout service, lecture mémoire ou écriture mémoire efface le suivi de toutes les valeurs d’état. Même les accès dont le helper ne modifie aucun registre subissent cette perte d’information.

Les écarts retrouvés ne se réduisent donc pas à un problème de capacité ou de verrou : **le Z80 et le M68000 exécutent des fragments beaucoup plus petits, tandis que le SH‑4 renvoie davantage de calcul flottant vers le traitement géré.** Ce sont des différences établies entre les deux codes.

## Exécuter plusieurs instructions entre deux retours au runtime

Le problème à traiter est la fragmentation de l’exécution native : sessions, dispatch, helpers et copies d’état payés à une fréquence proche de celle des instructions ou de leurs phases. Augmenter une constante de taille ne suffit pas si le code revient toujours au runtime après chaque instruction.

L’orientation discutée est de traduire et d’exécuter plusieurs instructions dans un bloc, de conserver les registres et flags dans le code natif autant que leurs effets le permettent, puis de chaîner les blocs disponibles en natif. Les appels gérés restent aux points qui nécessitent réellement une intervention. Les cas normaux du SH-4 flottant doivent conserver leurs règles FPSCR ; le repli exceptionnel ne peut pas être supprimé sans les reprendre.

Pour le M68000, remplacer seulement `Stop` par `None` ne constitue pas cette adaptation : il faut reprendre ensemble la capture, la traduction, les frontières d’exécution et la gestion du budget actuellement fondées sur un seul corps d’instruction.

Pour Common, la piste signalée est d’exploiter les effets déclarés des services et des accès mémoire afin de ne perdre que les valeurs réellement invalidées. Préserver une valeur que le service peut modifier serait incorrect. Le besoin générique doit être distingué des choix propres aux traducteurs des puces.

## Où définir la longueur des blocs ?

| Niveau | Responsabilité discutée |
|---|---|
| Dynarec Common | Mécanismes génériques de compilation, d’exécution et de chaînage ; réception des paramètres fournis par les consommateurs. Aucune taille universelle imposée à toutes les puces. |
| Puce programmable | Décodage, traduction, frontières liées au jeu d’instructions et plafond par défaut adapté à son frontend. Chaque type de puce peut avoir un plafond différent. |
| Machine | Contraintes de son bus, budgets et échéances matérielles. Ajustement du plafond fourni à une puce lorsque les résultats et le montage le justifient. |
| CPU hôte | Choix du backend, instructions natives et allocation des registres. Ses caractéristiques ne déterminent pas seules la longueur des blocs invités. |

Le plafond d’instructions compilées est distinct du budget d’exécution disponible. Les interruptions et événements observables doivent être respectés sans imposer systématiquement un retour en C# à chaque instruction. Les anciennes limites de 16 instructions Z80 et de 64 instructions M68000 sont des références de comparaison, pas des valeurs universelles à recopier.

## Comparaison des plafonds proposée avec l’utilisateur

Comparer **8, 16, 32, 64 et 128 instructions maximum par bloc**, sur une seule puce d’une machine à la fois. La Master System et son Z80 ont été proposés comme premier cas ; le calendrier des essais reste décidé par l’utilisateur.

Conserver le même état initial, le même logiciel, la même scène, les mêmes ROM, la même chauffe, la même durée et les mêmes paramètres hors plafond. Les autres puces gardent leurs réglages. Comparer les résultats au fonctionnement initial, puis confirmer les meilleurs plafonds pour distinguer le bénéfice de la dispersion de charge.

| Observation | Ce qu’elle permet de distinguer |
|---|---|
| FPS de la machine | Bénéfice global ou régression du plafond essayé. |
| Longueurs réellement exécutées : moyenne et répartition, notamment les blocs longs | Utilisation effective du plafond et passages profitant de plus de 100 instructions. |
| Retours au runtime, entrées natives et callbacks | Diminution effective des transitions, au-delà d’un simple allongement de la capture. |
| Compilation et recompilations | Coût de préparation et renouvellement des blocs. |
| Taille du code produit et conservé, évictions | Pression sur le cache provoquée par les blocs plus longs. |
| Résultats invités observables | Préservation du comportement malgré le regroupement. |

Séparer autant que nécessaire le coût de compilation initial du coût d’exécution des blocs déjà compilés. Un changement de plafond ne doit pas obtenir ses FPS en supprimant des effets matériels ou en exécutant une scène différente.

### Un plafond trop grand est-il moins coûteux qu’un plafond trop petit ?

**128 est une limite autorisée, pas une longueur obligatoire.** Les frontières utiles peuvent produire des blocs plus courts. Une faible longueur moyenne ne suffit donc pas à rejeter 128 : certains passages peuvent bénéficier de plus de 100 instructions consécutives, même s’ils sont rares dans la moyenne.

Un plafond trop petit peut multiplier les passages entre blocs et les recherches de destination. Un plafond trop grand peut augmenter le travail de compilation, la taille du code et la pression sur le cache ; une partie du code compilé peut ne pas être exécutée. Le chaînage entre blocs peut lui-même rester natif : une frontière supplémentaire n’implique pas obligatoirement un retour géré.

Il faut comparer ces coûts dans leur ensemble. Aucun résultat actuel ne permet de déclarer que le plus grand plafond est toujours préférable, ni que les blocs courts suffisent partout.

## Progression par puce, puis vérification de la combinaison

Sur une machine à plusieurs puces programmables, modifier le plafond d’une seule puce, confirmer le meilleur résultat, puis conserver ce réglage avant d’examiner la puce suivante. Cette progression permet d’attribuer les gains et pertes au changement concerné.

Après les comparaisons individuelles, vérifier leur combinaison : leurs effets sur les échanges et le cache ne s’additionnent pas nécessairement. Vérifier ensuite les réglages retenus sur d’autres machines utilisant la même puce avant d’en faire son défaut général. Ne spécialiser par machine que lorsque les contraintes et les résultats le justifient.

## Correction Z80 appliquée : cycles sans copies complètes

Fichier : `src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.Dynarec.Services.cs`.

### Code remplacé
~~~csharp
        void IZ80InstructionNativeServices.Charge(Dynarec.NativeContext* context, uint table, uint opcode, uint enabled)
        {
            _cpu.ImportPortable();
            
            try
            {
                if (enabled != 0)
                {
                    int[] clocks = checked((int)table) switch
                    {
                        0 => _cpu.cc_op, 1 => _cpu.cc_cb, 2 => _cpu.cc_ed, 3 => _cpu.cc_xy,
                        4 => _cpu.cc_xycb, Z80InstructionCompilationConstants.ExtraTable => _cpu.cc_ex,
                        _ => throw new InvalidOperationException(Z80InstructionCompilationConstants.StateError)
                    };
                    _cpu.USE_CYCLES(clocks[checked((int)opcode)]);
                }
            }
            finally
            {
                try { AfterService(context, false); }
                finally {  }
            }
        }
~~~

### Nouveau code
~~~csharp
        void IZ80InstructionNativeServices.Charge(
            Dynarec.NativeContext* context,
            uint table,
            uint opcode,
            uint enabled)
        {
            uint[] words = _cpu.PortableWords;

            try
            {
                if (enabled != 0)
                {
                    int[] clocks = checked((int)table) switch
                    {
                        0 => _cpu.cc_op,
                        1 => _cpu.cc_cb,
                        2 => _cpu.cc_ed,
                        3 => _cpu.cc_xy,
                        4 => _cpu.cc_xycb,
                        Z80InstructionCompilationConstants.ExtraTable
                            => _cpu.cc_ex,
                        _ => throw new InvalidOperationException(
                            Z80InstructionCompilationConstants.StateError)
                    };

                    uint cost = unchecked((uint)(
                        (uint)clocks[checked((int)opcode)] *
                        _cpu._cycleRatio >>
                        _cpu._cycleShift));

                    int slot =
                        (int)Z80InstructionCompilationConstants.Word.Cycles;

                    words[slot] = unchecked(words[slot] + cost);
                }
            }
            finally
            {
                ulong mode = _cpu.PortableMode;

                int offset =
                    Z80InstructionCompilationConstants.ModeOffset /
                    sizeof(uint);

                words[offset] = (uint)mode;
                words[offset + 1] = (uint)(
                    mode >> Z80InstructionCompilationConstants.StateBits);

                offset =
                    Z80InstructionCompilationConstants.VariantOffset /
                    sizeof(uint);

                words[offset] = 0;
                words[offset + 1] = 0;

                context->Location = new(
                    words[(int)Z80InstructionCompilationConstants.Word.Pc],
                    mode,
                    0,
                    0);
            }
        }
~~~

## Correction Z80 appliquée : fin en code natif

Fichier : `src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.Compilation.Builder.cs`.

### Code remplacé
~~~csharp
            private void Finish()
            {
                Call(Z80InstructionCompilationConstants.FinishHelper, []);
                _exit = Dynarec.ExitReason.None;
            }
~~~

### Nouveau code
~~~csharp
            private void Finish()
            {
                Store(
                    Z80InstructionCompilationConstants.Word.Continuation,
                    Const((uint)
                        Z80InstructionCompilationConstants.Stage.Boundary));

                _b.Effect(
                    Dynarec.IrOp.StoreState,
                    _b.Constant(
                        Dynarec.DataType.I64,
                        (ulong)
                            Z80InstructionCompilationConstants.Stage.Boundary),
                    Dynarec.Value.None,
                    Dynarec.Value.None,
                    auxiliary: Field(
                        Z80InstructionCompilationConstants.ModeOffset));

                _exit = Dynarec.ExitReason.None;
            }
~~~

## Révision du frontend Z80

Fichier : `src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Constants/Z80.Compilation.Constants.cs`.

### Code remplacé
~~~csharp
    internal const ulong FrontendRevision = 2;
~~~

### Nouveau code
~~~csharp
    internal const ulong FrontendRevision = 3;
~~~

## Révision des services Z80

Fichier : `src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Constants/Z80.Compilation.Constants.cs`.

### Code remplacé
~~~csharp
    internal const ulong HelperRevision = 3;
~~~

### Nouveau code
~~~csharp
    internal const ulong HelperRevision = 4;
~~~

## Optimiseur : recevoir les effets des services

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Compilation/Dynarec.Optimizations.cs`.

### Code remplacé
~~~csharp
private static IrRegion ForwardLocals(IrRegion source)
~~~

### Nouveau code
~~~csharp
private static IrRegion ForwardLocals(IrRegion source, ServiceSet? services)
~~~

## Optimiseur : invalider seulement les champs écrits

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Compilation/Dynarec.Optimizations.cs`.

### Code remplacé
~~~csharp
                    else if (instruction.Op is IrOp.Service or IrOp.LoadMemory or IrOp.StoreMemory)
                    {
                        Array.Fill(state, Value.None); Array.Fill(stores, Limits.NoIndex);
                    }
~~~

### Nouveau code
~~~csharp
                    else if (instruction.Op is IrOp.Service or IrOp.LoadMemory or IrOp.StoreMemory)
                    {
                        // Faults and conditional exits can expose physical state.
                        // Keep preceding stores even when the helper preserves registers.
                        Array.Fill(stores, Limits.NoIndex);
                        ServiceEffects? effects = null;
                        if (services is not null)
                        {
                            int service;
                            if (instruction.Op == IrOp.Service)
                                service = source.Calls[instruction.Auxiliary].Service;
                            else
                            {
                                MemoryAccess access = source.Accesses[instruction.Auxiliary];
                                service = instruction.Op == IrOp.LoadMemory
                                    ? access.ReadService : access.WriteService;
                            }
                            if (service >= 0) effects = services[service].Effects;
                            else continue;
                        }
                        if (effects is null || effects.Writes.All)
                            Array.Fill(state, Value.None);
                        else
                            foreach (int field in effects.Writes.Fields)
                                Invalidate(field);
                    }
~~~

## Optimiseur : contrat de compilation avec effets

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Compilation/Dynarec.Optimizations.cs`.

### Code remplacé
~~~csharp
internal static IrRegion Optimize(IrRegion source)
~~~

### Nouveau code
~~~csharp
internal static IrRegion Optimize(IrRegion source, ServiceSet? services = null)
~~~

## Optimiseur : transmettre les effets au suivi local

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Compilation/Dynarec.Optimizations.cs`.

### Code remplacé
~~~csharp
source = ForwardLocals(source);
~~~

### Nouveau code
~~~csharp
source = ForwardLocals(source, services);
~~~

## Backend X64 : fournir les effets déjà déclarés

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/X64/Services/Compilation/Dynarec.X64.cs`.

### Code remplacé
~~~csharp
IrRegion region = RegionOptimizer.Optimize(source);
~~~

### Nouveau code
~~~csharp
IrRegion region = RegionOptimizer.Optimize(source, services);
~~~

## Backend X86 : fournir les effets déjà déclarés

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/X86/Services/Compilation/Dynarec.X86.cs`.

### Code remplacé
~~~csharp
IrRegion region = RegionOptimizer.Optimize(source);
~~~

### Nouveau code
~~~csharp
IrRegion region = RegionOptimizer.Optimize(source, services);
~~~

## Backend Arm64 : fournir les effets déjà déclarés

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Arm64/Services/Compilation/Dynarec.Arm64.cs`.

### Code remplacé
~~~csharp
IrRegion region = RegionOptimizer.Optimize(source);
~~~

### Nouveau code
~~~csharp
IrRegion region = RegionOptimizer.Optimize(source, services);
~~~

## SH-4 : services de publication du résultat flottant natif

Fichier : `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Constants/Sh4.Compilation.Constants.cs`.

### Code remplacé
~~~csharp
CodeRead8, CodeRead16, CodeRead32, CodeRead64
~~~

### Nouveau code
~~~csharp
CodeRead8, CodeRead16, CodeRead32, CodeRead64, FloatCommit32, FloatCommit64
~~~

## SH-4 : identifiants de reprise distincts des services

Fichier : `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Constants/Sh4.Compilation.Constants.cs`.

### Code remplacé
~~~csharp
internal const int ResumeReadWord = (int)Helper.CodeRead64 + 1;
~~~

### Nouveau code
~~~csharp
internal const int ResumeReadWord = (int)Helper.FloatCommit64 + 1;
~~~

## SH-4 : révisions du chemin flottant

Fichier : `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Constants/Sh4.Compilation.Constants.cs`.

### Code remplacé
~~~csharp
internal const ulong FrontendRevision = 3, StateRevision = 3, HelperRevision = 3;
~~~

### Nouveau code
~~~csharp
internal const ulong FrontendRevision = 4, StateRevision = 3, HelperRevision = 4;
~~~

## SH-4 : masques de statut des hôtes et de classification des résultats

Fichier : `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Constants/Sh4.Compilation.Constants.cs`.

### Code remplacé
~~~csharp
    internal const uint HostMxcsrFlushOutput = 1u << 15;
~~~

### Nouveau code
~~~csharp
    internal const uint HostMxcsrFlushOutput = 1u << 15;
    internal const uint HostMxcsrStatusMask = 0x3F, HostMxcsrInexact = 1u << 5;
    internal const ulong HostFpsrStatusMask = 0x9F, HostFpsrInexact = 1UL << 4;
    internal const ulong DoubleMagnitude = 0x7FFFFFFFFFFFFFFFUL;
    internal const ulong DoubleInfinity = 0x7FF0000000000000UL;
    internal const uint FloatExponent = 0x7F800000;
~~~

## SH-4 : vues flottantes des emplacements temporaires existants

Fichier : `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Compilation.Builder.cs`.

### Code remplacé
~~~csharp
        return fields.ToArray();
~~~

### Nouveau code
~~~csharp
        fields.Add(new(fields.Count, Sh4CompilationConstants.ResumeWordOffset, Dynarec.DataType.F32));
        fields.Add(new(fields.Count, Sh4CompilationConstants.ResumeWideOffset, Dynarec.DataType.F64));
        return fields.ToArray();
~~~

## SH-4 : contrôle après publication du résultat flottant

Fichier : `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Compilation.Builder.cs`.

### Code remplacé
~~~csharp
Sh4CompilationConstants.Helper.FloatProtected or Sh4CompilationConstants.Helper.UpdateInterrupts)
~~~

### Nouveau code
~~~csharp
Sh4CompilationConstants.Helper.FloatProtected or Sh4CompilationConstants.Helper.UpdateInterrupts or
            Sh4CompilationConstants.Helper.FloatCommit32 or Sh4CompilationConstants.Helper.FloatCommit64)
~~~

## SH-4 : reprise après résultat flottant déjà publié

Fichier : `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Compilation.Continuation.cs`.

### Code remplacé
~~~csharp
            case Sh4CompilationConstants.Helper.FloatProtected:
~~~

### Nouveau code
~~~csharp
            case Sh4CompilationConstants.Helper.FloatProtected:
            case Sh4CompilationConstants.Helper.FloatCommit32:
            case Sh4CompilationConstants.Helper.FloatCommit64:
~~~

## SH-4 : raccorder les deux services flottants au contrat existant

Fichier : `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Dynarec.Services.cs`.

### Code remplacé
~~~csharp
                Dynarec.DataType.I64, [Dynarec.DataType.I64], effects, true)
        ]);
~~~

### Nouveau code
~~~csharp
                Dynarec.DataType.I64, [Dynarec.DataType.I64], effects, true),
            new((int)Sh4CompilationConstants.Helper.FloatCommit32,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, uint, float, uint>)&FloatCommit32Service,
                Dynarec.DataType.I32, [Dynarec.DataType.I32, Dynarec.DataType.I32, Dynarec.DataType.I32, Dynarec.DataType.F32], effects, true),
            new((int)Sh4CompilationConstants.Helper.FloatCommit64,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, uint, double, uint>)&FloatCommit64Service,
                Dynarec.DataType.I32, [Dynarec.DataType.I32, Dynarec.DataType.I32, Dynarec.DataType.I32, Dynarec.DataType.F64], effects, true)
        ]);
~~~

## SH-4 : publier le statut et le résultat natif ; réserver le repli aux cas particuliers

Fichier : `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Dynarec.Floating.Native.cs`.

### Code remplacé
~~~csharp

~~~

### Nouveau code
~~~csharp
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed unsafe partial class Sh4PortableFrontend
{
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static uint FloatCommit32Service(Dynarec.NativeContext* context,
        uint opcode, uint pc, uint destination, float value)
    {
        Sh4PortableFrontend? owner = null;
        try
        {
            owner = Owner(context);
            return owner.CommitNativeFloating(context, opcode, pc, destination,
                BitConverter.SingleToUInt32Bits(value), false);
        }
        catch (Exception error)
        {
            if (owner is not null) owner.HandleServiceException(context, error);
            else Dynarec.ReportFault(context, error);
            return 0;
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static uint FloatCommit64Service(Dynarec.NativeContext* context,
        uint opcode, uint pc, uint destination, double value)
    {
        Sh4PortableFrontend? owner = null;
        try
        {
            owner = Owner(context);
            return owner.CommitNativeFloating(context, opcode, pc, destination,
                unchecked((ulong)BitConverter.DoubleToInt64Bits(value)), true);
        }
        catch (Exception error)
        {
            if (owner is not null) owner.HandleServiceException(context, error);
            else Dynarec.ReportFault(context, error);
            return 0;
        }
    }

    private uint CommitNativeFloating(Dynarec.NativeContext* context,
        uint opcode, uint pc, uint destination, ulong bits, bool wide)
    {
        PrepareService(wide ? Sh4CompilationConstants.Helper.FloatCommit64
            : Sh4CompilationConstants.Helper.FloatCommit32);
        try
        {
            uint bytes = wide ? sizeof(ulong) : sizeof(uint);
            if ((destination & (sizeof(uint) - 1)) != 0 ||
                destination > Sh4ContextLayout.Size || bytes > Sh4ContextLayout.Size - destination)
                throw new InvalidOperationException(Sh4CompilationConstants.ParameterError);

            bool arm = RuntimeInformation.ProcessArchitecture == Architecture.Arm64;
            ulong status = arm
                ? context->GuestFpsr & Sh4CompilationConstants.HostFpsrStatusMask
                : context->GuestMxcsr & Sh4CompilationConstants.HostMxcsrStatusMask;
            ulong inexact = arm ? Sh4CompilationConstants.HostFpsrInexact
                : Sh4CompilationConstants.HostMxcsrInexact;
            context->GuestMxcsr &= ~Sh4CompilationConstants.HostMxcsrStatusMask;
            context->GuestFpsr &= ~Sh4CompilationConstants.HostFpsrStatusMask;

            ulong magnitude = bits & (wide ? Sh4CompilationConstants.DoubleMagnitude
                : Sh4CompilationConstants.FloatMagnitude);
            ulong exponent = magnitude & (wide ? Sh4CompilationConstants.DoubleInfinity
                : Sh4CompilationConstants.FloatExponent);
            bool ordinary = magnitude == 0 || exponent != 0 && exponent !=
                (wide ? Sh4CompilationConstants.DoubleInfinity : Sh4CompilationConstants.FloatExponent);
            bool precision = (status & inexact) != 0;
            if (!ordinary || (status & ~inexact) != 0 ||
                precision && _context.Fpscr.EnableInexact)
            {
                uint failed = unchecked((uint)Sh4OpcodeTable.ExecuteProtectedFallback(
                    _driver, _context, opcode, pc));
                if (failed != 0) AbandonPrepayment();
                return failed;
            }

            _context.Fpscr.PublishCauses(precision ? Sh4FpuCause.Inexact : Sh4FpuCause.None);
            uint* result = (uint*)(_context.NativeAddress + destination);
            if (wide)
            {
                result[0] = unchecked((uint)(bits >> Sh4CompilationConstants.RegisterBits));
                result[1] = unchecked((uint)bits);
            }
            else result[0] = unchecked((uint)bits);
            return 0;
        }
        finally
        {
            CompleteService(context);
        }
    }
}
~~~

## SH-4 : émission des cinq opérations arithmétiques natives ordinaires

Fichier : `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Compilation.Floating.Status.cs`.

### Code remplacé
~~~csharp
    private bool TryEmitTypedFloating(Sh4ShilOpcode op)
~~~

### Nouveau code
~~~csharp
    private Dynarec.Value NativeFloatingOperand(Sh4ShilParameter parameter, bool wide)
    {
        int offset = wide ? Sh4CompilationConstants.ResumeWideOffset
            : Sh4CompilationConstants.ResumeWordOffset;
        StoreState(offset, FloatingBits(parameter, wide));
        return LoadState(offset, wide ? Dynarec.DataType.F64 : Dynarec.DataType.F32);
    }

    private void EmitNativeFloating(Sh4ShilOpcode op)
    {
        bool wide = op.DoublePrecision;
        Dynarec.DataType type = wide ? Dynarec.DataType.F64 : Dynarec.DataType.F32;
        Dynarec.IrOp operation = op.Operation switch
        {
            shop_fadd => Dynarec.IrOp.FloatAdd,
            shop_fsub => Dynarec.IrOp.FloatSubtract,
            shop_fmul => Dynarec.IrOp.FloatMultiply,
            shop_fdiv => Dynarec.IrOp.FloatDivide,
            shop_fsqrt => Dynarec.IrOp.FloatSqrt,
            _ => throw new InvalidOperationException(Sh4CompilationConstants.StateError)
        };
        Dynarec.Value first = NativeFloatingOperand(op.Source1, wide);
        Dynarec.Value second = operation == Dynarec.IrOp.FloatSqrt ? Dynarec.Value.None
            : NativeFloatingOperand(op.Source2, wide);
        Dynarec.Value result = _b.Emit(operation, type, first, second);
        uint pc = unchecked(_block.VirtualAddress + (uint)op.GuestOffset);
        ContextWord(Sh4ContextLayout.Pc, U(unchecked(pc + sizeof(ushort))));
        Dynarec.Value failed = CallValue(wide ? Sh4CompilationConstants.Helper.FloatCommit64
                : Sh4CompilationConstants.Helper.FloatCommit32,
            Dynarec.DataType.I32, U(op.GuestOpcode),
            U(unchecked(pc - (op.DelaySlot ? 1u : 0u))), U(op.Destination.GetRegisterOffset()), result);
        Guard(NonZero(failed), Destination(ContextWord(Sh4ContextLayout.Pc)),
            Dynarec.ExitReason.Stop, _instructionCycles);
    }

    private bool TryEmitTypedFloating(Sh4ShilOpcode op)
~~~

## SH-4 : cas ordinaires natifs et cas particuliers protégés

Fichier : `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Compilation.Floating.Status.cs`.

### Code remplacé
~~~csharp
        if (!op.HasFpscrEffects) return false;
        if (op.Operation is not (shop_fseteq or shop_fsetgt))
~~~

### Nouveau code
~~~csharp
        if (!op.HasFpscrEffects) return false;
        if (op.Operation is shop_fadd or shop_fsub or shop_fmul or shop_fdiv or shop_fsqrt)
        {
            bool wideArithmetic = op.DoublePrecision;
            Dynarec.Value ordinary = OrdinaryFloatingOperand(op.Source1, wideArithmetic, true);
            if (op.Operation != shop_fsqrt)
                ordinary = Binary(Dynarec.IrOp.And, ordinary,
                    OrdinaryFloatingOperand(op.Source2, wideArithmetic, true));
            BeginIf(ordinary);
            EmitNativeFloating(op);
            EndIf();
            BeginIf(Zero(ordinary));
            EmitProtectedFloating(op);
            EndIf();
            return true;
        }
        if (op.Operation is not (shop_fseteq or shop_fsetgt))
~~~

## SH-4 : type du décalage de publication double précision

Fichier : `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Dynarec.Floating.Native.cs`.

### Code remplacé
~~~csharp
bits >> Sh4CompilationConstants.RegisterBits
~~~

### Nouveau code
~~~csharp
bits >> checked((int)Sh4CompilationConstants.RegisterBits)
~~~

## Chaînage x86 : comparer les domaines dynamiques avant de revenir au runtime

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/X86/Services/Compilation/Dynarec.X86.cs`.

### Code remplacé
~~~csharp
        private void EmitExit(ExitReason reason, int mapIndex, bool preserveReason = false)
        {
            if ((uint)mapIndex >= (uint)_region.Exits.Length || !Enum.IsDefined(reason))
                throw Errors.Create(ErrorCode.Graph);
            ExitMap map = _region.Exits[mapIndex];
            foreach (StateBinding binding in map.Bindings) _materialize(binding);
            TranslationLocation target = map.Location;
            Value pc = map.Dynamic(LocationField.Pc);
            bool constantPc = pc.IsNone || _values.IsConstant(pc, out _, out _);
            ulong targetPc = target.Pc;
            if (pc.IsNone) StoreLocation(LocationOffsets.Pc, target.Pc, sizeof(ulong));
            else if (_values.IsConstant(pc, out targetPc, out _))
                StoreLocation(LocationOffsets.Pc, targetPc, sizeof(ulong));
            else StoreDynamicLocation(LocationField.Pc, pc);
            bool changed = Field(LocationField.Mode, target.Mode, _region.Location.Mode) |
                Field(LocationField.Variant, target.Variant, _region.Location.Variant) |
                Field(LocationField.MemoryView, target.MemoryView, _region.Location.MemoryView) |
                Field(LocationField.Continuation, target.Continuation, _region.Location.Continuation);
            if (reason == ExitReason.None && !changed && !preserveReason)
            {
                if (constantPc) DispatchConstant(targetPc);
                else DispatchDynamic(mapIndex);
                return;
            }
            if (preserveReason) ReturnWithExistingReason(mapIndex);
            else ReturnToHost(reason == ExitReason.None ? ExitReason.CodeMissing : reason, mapIndex);

            bool Field(LocationField field, ulong fixedValue, ulong oldValue)
            {
                Value dynamic = map.Dynamic(field);
                if (!dynamic.IsNone)
                {
                    if (!_values.IsConstant(dynamic, out fixedValue, out _))
                    {
                        StoreDynamicLocation(field, dynamic);
                        return true;
                    }
                }
                if (fixedValue == oldValue) return false;
                StoreLocation(LocationOffset(field), fixedValue,
                    field == LocationField.Continuation ? sizeof(uint) : sizeof(ulong));
                return true;
            }
        }
~~~

### Nouveau code
~~~csharp
        private void EmitExit(ExitReason reason, int mapIndex, bool preserveReason = false)
        {
            if ((uint)mapIndex >= (uint)_region.Exits.Length || !Enum.IsDefined(reason))
                throw Errors.Create(ErrorCode.Graph);
            ExitMap map = _region.Exits[mapIndex];
            foreach (StateBinding binding in map.Bindings) _materialize(binding);
            TranslationLocation target = map.Location;
            Value pc = map.Dynamic(LocationField.Pc);
            bool constantPc = pc.IsNone || _values.IsConstant(pc, out _, out _);
            ulong targetPc = target.Pc;
            if (pc.IsNone) StoreLocation(LocationOffsets.Pc, target.Pc, sizeof(ulong));
            else if (_values.IsConstant(pc, out targetPc, out _))
                StoreLocation(LocationOffsets.Pc, targetPc, sizeof(ulong));
            else StoreDynamicLocation(LocationField.Pc, pc);
            uint dynamicFields = 0;
            bool changed = Field(LocationField.Mode, target.Mode, _region.Location.Mode) |
                Field(LocationField.Variant, target.Variant, _region.Location.Variant) |
                Field(LocationField.MemoryView, target.MemoryView, _region.Location.MemoryView) |
                Field(LocationField.Continuation, target.Continuation, _region.Location.Continuation);
            if (reason == ExitReason.None && !changed && !preserveReason)
            {
                int differentDomain = dynamicFields == 0 ? -1 : _assembler.Code.Label();
                if (differentDomain >= 0)
                {
                    CompareDynamic(LocationField.Mode, _region.Location.Mode, differentDomain);
                    CompareDynamic(LocationField.Variant, _region.Location.Variant, differentDomain);
                    CompareDynamic(LocationField.MemoryView, _region.Location.MemoryView, differentDomain);
                    CompareDynamic(LocationField.Continuation, _region.Location.Continuation, differentDomain);
                }
                if (constantPc) DispatchConstant(targetPc);
                else DispatchDynamic(mapIndex);
                if (differentDomain >= 0)
                {
                    _assembler.Code.Bind(differentDomain);
                    ReturnToHost(ExitReason.CodeMissing, mapIndex);
                }
                return;
            }
            if (preserveReason) ReturnWithExistingReason(mapIndex);
            else ReturnToHost(reason == ExitReason.None ? ExitReason.CodeMissing : reason, mapIndex);

            bool Field(LocationField field, ulong fixedValue, ulong oldValue)
            {
                Value dynamic = map.Dynamic(field);
                if (!dynamic.IsNone)
                {
                    if (!_values.IsConstant(dynamic, out fixedValue, out _))
                    {
                        StoreDynamicLocation(field, dynamic);
                        dynamicFields |= 1u << (int)field;
                        return false;
                    }
                }
                if (fixedValue == oldValue) return false;
                StoreLocation(LocationOffset(field), fixedValue,
                    field == LocationField.Continuation ? sizeof(uint) : sizeof(ulong));
                return true;
            }

            void CompareDynamic(LocationField field, ulong expected, int different)
            {
                if ((dynamicFields & (1u << (int)field)) == 0) return;
                int offset = checked(ContextOffsets.Location + LocationOffset(field));
                ComparePart(offset, unchecked((uint)expected));
                if (field != LocationField.Continuation)
                    ComparePart(offset + sizeof(uint), unchecked((uint)(expected >> 32)));

                void ComparePart(int address, uint value)
                {
                    _assembler.Load(IntelRegisters.Accumulator, _layout.Context, address, sizeof(uint), false, false);
                    _assembler.MoveImmediate(IntelRegisters.Data, value, false);
                    _assembler.Compare(IntelRegisters.Accumulator, IntelRegisters.Data, false);
                    _assembler.JumpCondition(IntelEncoding.NotEqualCondition, different);
                }
            }
        }
~~~

## Chaînage ARM64 : comparer les domaines dynamiques avant de revenir au runtime

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Arm64/Services/Compilation/Dynarec.Arm64.cs`.

### Code remplacé
~~~csharp
        private void EmitExit(ExitReason reason, int mapIndex, bool preserveReason = false)
        {
            if ((uint)mapIndex >= (uint)_region.Exits.Length || !Enum.IsDefined(reason))
                throw Errors.Create(ErrorCode.Graph);
            ExitMap map = _region.Exits[mapIndex];
            foreach (StateBinding binding in map.Bindings) _materialize(binding);
            Value pc = map.Dynamic(LocationField.Pc);
            bool constantPc = pc.IsNone || _values.IsConstant(pc, out _, out _);
            ulong targetPc = map.Location.Pc;
            if (pc.IsNone) StoreLocation(LocationOffsets.Pc, targetPc, sizeof(ulong));
            else if (_values.IsConstant(pc, out targetPc, out _)) StoreLocation(LocationOffsets.Pc, targetPc, sizeof(ulong));
            else StoreDynamic(LocationField.Pc, pc);
            bool changed = Field(LocationField.Mode, map.Location.Mode, _region.Location.Mode) |
                Field(LocationField.Variant, map.Location.Variant, _region.Location.Variant) |
                Field(LocationField.MemoryView, map.Location.MemoryView, _region.Location.MemoryView) |
                Field(LocationField.Continuation, map.Location.Continuation, _region.Location.Continuation);
            if (reason == ExitReason.None && !changed && !preserveReason)
            {
                if (constantPc) DispatchConstant(targetPc);
                else DispatchDynamic(mapIndex);
            }
            else ReturnToHost(reason == ExitReason.None ? ExitReason.CodeMissing : reason, mapIndex, preserveReason);

            bool Field(LocationField field, ulong fixedValue, ulong oldValue)
            {
                Value dynamic = map.Dynamic(field);
                if (!dynamic.IsNone && !_values.IsConstant(dynamic, out fixedValue, out _))
                { StoreDynamic(field, dynamic); return true; }
                if (fixedValue == oldValue) return false;
                StoreLocation(LocationOffset(field), fixedValue,
                    field == LocationField.Continuation ? sizeof(uint) : sizeof(ulong));
                return true;
            }
        }
~~~

### Nouveau code
~~~csharp
        private void EmitExit(ExitReason reason, int mapIndex, bool preserveReason = false)
        {
            if ((uint)mapIndex >= (uint)_region.Exits.Length || !Enum.IsDefined(reason))
                throw Errors.Create(ErrorCode.Graph);
            ExitMap map = _region.Exits[mapIndex];
            foreach (StateBinding binding in map.Bindings) _materialize(binding);
            Value pc = map.Dynamic(LocationField.Pc);
            bool constantPc = pc.IsNone || _values.IsConstant(pc, out _, out _);
            ulong targetPc = map.Location.Pc;
            if (pc.IsNone) StoreLocation(LocationOffsets.Pc, targetPc, sizeof(ulong));
            else if (_values.IsConstant(pc, out targetPc, out _)) StoreLocation(LocationOffsets.Pc, targetPc, sizeof(ulong));
            else StoreDynamic(LocationField.Pc, pc);
            uint dynamicFields = 0;
            bool changed = Field(LocationField.Mode, map.Location.Mode, _region.Location.Mode) |
                Field(LocationField.Variant, map.Location.Variant, _region.Location.Variant) |
                Field(LocationField.MemoryView, map.Location.MemoryView, _region.Location.MemoryView) |
                Field(LocationField.Continuation, map.Location.Continuation, _region.Location.Continuation);
            if (reason == ExitReason.None && !changed && !preserveReason)
            {
                int differentDomain = dynamicFields == 0 ? -1 : _assembler.Code.Label();
                if (differentDomain >= 0)
                {
                    CompareDynamic(LocationField.Mode, _region.Location.Mode, differentDomain);
                    CompareDynamic(LocationField.Variant, _region.Location.Variant, differentDomain);
                    CompareDynamic(LocationField.MemoryView, _region.Location.MemoryView, differentDomain);
                    CompareDynamic(LocationField.Continuation, _region.Location.Continuation, differentDomain);
                }
                if (constantPc) DispatchConstant(targetPc);
                else DispatchDynamic(mapIndex);
                if (differentDomain >= 0)
                {
                    _assembler.Code.Bind(differentDomain);
                    ReturnToHost(ExitReason.CodeMissing, mapIndex);
                }
            }
            else ReturnToHost(reason == ExitReason.None ? ExitReason.CodeMissing : reason, mapIndex, preserveReason);

            bool Field(LocationField field, ulong fixedValue, ulong oldValue)
            {
                Value dynamic = map.Dynamic(field);
                if (!dynamic.IsNone && !_values.IsConstant(dynamic, out fixedValue, out _))
                { StoreDynamic(field, dynamic); dynamicFields |= 1u << (int)field; return false; }
                if (fixedValue == oldValue) return false;
                StoreLocation(LocationOffset(field), fixedValue,
                    field == LocationField.Continuation ? sizeof(uint) : sizeof(ulong));
                return true;
            }

            void CompareDynamic(LocationField field, ulong expected, int different)
            {
                if ((dynamicFields & (1u << (int)field)) == 0) return;
                bool wide = field != LocationField.Continuation;
                _assembler.Load(ArmEncoding.Scratch, _layout.Context,
                    checked(ContextOffsets.Location + LocationOffset(field)),
                    wide ? sizeof(ulong) : sizeof(uint), false, true);
                _assembler.MoveImmediate(ArmEncoding.SecondScratch, expected, wide);
                _assembler.Compare(ArmEncoding.Scratch, ArmEncoding.SecondScratch, wide);
                _assembler.Jump(different, ArmEncoding.NotEqualCondition);
            }
        }
~~~

## M68000 : fin native sans rappel de contrôle

Fichier : `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Execution/Services/Dynarec/M68000.Compilation.Compiler.cs`.

### Code remplacé
~~~csharp
            Call(M68000NativeConstants.Helper.Finish);
~~~

### Nouveau code
~~~csharp
            Scratch(M68000NativeConstants.Temporary.Point, Const((uint)M68000NativeConstants.Point.Complete));
            ulong completeMode = (_key.Mode & ~(ulong)byte.MaxValue) |
                (uint)M68000NativeConstants.Point.Complete;
            Store(M68000NativeConstants.ModeOffset, _b.Constant(Dynarec.DataType.I64, completeMode));
~~~

## M68000 : révision de la fin native

Fichier : `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Execution/Constants/M68000.Compilation.Constants.cs`.

### Code remplacé
~~~csharp
internal const ulong FrontendRevision = 3;
~~~

### Nouveau code
~~~csharp
internal const ulong FrontendRevision = 4;
~~~

## ARM26 : publication unique du contrôle après MergeCycle

Fichier : `src/RetroMediaLab.Chips/CPU/ARM/Common/ARM26/Services/Execution/Dynarec/Arm26.Dynarec.Services.cs`.

### Code remplacé
~~~csharp
        private void MergeCycle()
        {
            _cpu.MergeInternalCycle();
            _cpu.ExportPortableControl();
        }
~~~

### Nouveau code
~~~csharp
        private void MergeCycle()
        {
            _cpu.MergeInternalCycle();
        }
~~~

## Découpage retenu avec l’utilisateur pour ce lot

Les anciens points 1 et 7 forment un seul sujet : exécution par blocs et choix du plafond, à régler machine par machine et puce par puce. Ce lot ne change aucun plafond 8/16/32/64/128 et ne transforme pas le quantum M68000 en bloc multi-instructions. Les points 2 à 6 portent sur les transferts inutiles, copies d’état, sorties, flottant et suivi des effets ; les remplacements appliqués sont consignés ci-dessus.

## Vérification du flottant dans les frontends AcornEmu et SegaEmu

| Unité ou famille examinée | Constat dans les sources du frontend |
|---|---|
| SH-4 | Les cinq opérations `fadd`, `fsub`, `fmul`, `fdiv` et `fsqrt` disposent maintenant d’un chemin de calcul IR flottant pour les opérandes ordinaires. Les comparaisons conservent leur chemin existant. |
| SH-1 et SH-2, dont les variantes SH7034 et SH7095 | Les traducteurs examinés exécutent les opérations entières ; aucune voie IEEE F32/F64 analogue au SH-4 à rétablir dans ces frontends. Cela ne constitue pas un audit de toutes les architectures portant le nom SH. |
| ARM26 et ARM7DI intégré à AICA | Aucun chemin d’arithmétique IEEE F32/F64 dans les traducteurs examinés. Le traitement SH-4 ne doit pas leur être ajouté artificiellement. |
| Z80 et variantes, 6502 et variantes, 6809, M68000 et 80186 examinés | Aucun émetteur IEEE F32/F64 analogue au SH-4 dans ces implémentations. Cette conclusion ne couvre pas d’éventuels coprocesseurs flottants distincts ni des modèles futurs. |
| DSP SCU et SSP1601 de SVP | Opérations entières/fixes dans le raccordement considéré ; aucun transfert systématique d’une FPU IEEE vers un repli protégé identifié par cette recherche. |
| DSP AICA et SCSP | Les noms `Pack`/`Unpack` et `IntToFloat`/`FloatToInt` concernent le format compact des échantillons, avec manipulation entière du signe, de l’exposant et de la mantisse. Ce ne sont pas les opérations IEEE de la FPU SH-4. |

Sources : `CPU/Hitachi/SH4/Services/Dynarec/Sh4.Compilation.Floating*.cs`, traducteurs `CPU/Hitachi/SH2/Common`, `CPU/Hitachi/SH1/SH7034/Modules/SH1`, `CPU/ARM/Common/ARM26`, `Audio/Yamaha/AICA/Modules/ARM/ARM7DI`, et les frontends de compilation de chaque famille dans `src/RetroMediaLab.Chips`. Les formats DSP sont définis dans `Audio/Yamaha/AICA/Services/Dsp/Aica.Dsp.Sample.Format.cs` et `Audio/Yamaha/SCSP/Services/Dsp/Scsp.Dsp.SampleFormat.cs`.

### Garanties conservées pour le nouveau chemin SH-4

Les opérandes non ordinaires conservent le chemin protégé. Le calcul natif ne remplace pas immédiatement le registre invité : le service de publication examine le statut hôte sauvegardé par le pont existant. Résultat dénormalisé/non fini, statut autre que l’inexactitude ordinaire et exception d’inexactitude activée conduisent au traitement protégé sur les opérandes invités encore intacts. Le format double conserve l’ordre haut/bas des registres SH-4.

Le service normal publie les causes FPSCR et les flags accumulés, puis le résultat. Les nouvelles continuations indiquent que ce résultat est déjà publié : une reprise ne doit pas recommencer l’opération. Les identifiants et révisions ont été actualisés.

La publication du statut utilise encore un service : le contrat IR existant expose les calculs flottants, sans opération permettant au frontend de lire et d’effacer directement le statut hôte. Ce lot réutilise le contrat existant, sans ajouter d’opération à Common. Il ne prétend donc pas supprimer tous les callbacks flottants. Les opérations spéciales, notamment FMAC, les conversions et les produits vectoriels, conservent leurs traitements spécifiques ; elles ne sont pas déclarées toutes natives par ce lot.

## Services matériels et chaînage

Le backend x64 possédait déjà la comparaison des domaines dynamiques avant le retour au runtime. Le même défaut subsistait en x86 et ARM64 : ils reviennent désormais seulement si le domaine réellement calculé diffère. Un vrai changement de continuation reste un changement de domaine ; sa suppression exige le travail sur les blocs du point 1.

Les services SH-2 de cycles appellent `step`, les services ARM26 de cycles avancent le matériel et le 80186 gère notamment la prélecture et ses frontières d’instruction. Leur nom ne suffit pas à les qualifier d’inutiles. Les copies et helpers encore liés à l’exécution gérée des phases ne sont pas déclarés supprimés ; leur regroupement reste à traiter avec la traduction par blocs. Les callbacks mémoire et I/O conservent leurs effets matériels.

## État de vérification du lot

Les remplacements ont été écrits dans ce document avant application. Lecture syntaxique Roslyn des 16 fichiers C# du lot : aucun diagnostic syntaxique d’erreur. Le contrôle de diff ne signale pas d’erreur d’espacement. Ces vérifications ne constituent ni une compilation, ni une validation fonctionnelle, ni une mesure de gain. Aucun FPS nouveau ne leur est attribué.

## Effets complets de la publication flottante SH-4

Les services FloatCommit32 et FloatCommit64 peuvent appeler ExecuteProtectedFallback. Cette fonction peut entrer dans une exception, changer PC, SR et les banques de registres, et ajuster CycleCounter. Les wrappers peuvent également signaler une sortie au runtime. Les lectures et écritures restent donc déclarées sur tous les champs, avec les effets mémoire Read/Write/Observable et le changement d’environnement flottant. MayExit est désormais explicitement vrai pour les deux publications et pour FloatProtected, qui exécute le même chemin protégé. Aucun contrat limité au résultat et à FPSCR n’est introduit.

L’ajustement de CycleCounter est une écriture dans l’état invité couvert par Writes.Every ; ces services ne modifient pas les compteurs Budget/Executed du contexte Common. TimingEffects.None conserve ce contrat de temps natif.
Fichier : `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Dynarec.Services.cs`.

### Code remplacé
~~~csharp
    private static Dynarec.ServiceSet CreateServices()
    {
        var effects = new Dynarec.ServiceEffects(Dynarec.FieldSet.Every, Dynarec.FieldSet.Every,
            Dynarec.MemoryEffects.Read | Dynarec.MemoryEffects.Write | Dynarec.MemoryEffects.Observable,
            Dynarec.TimingEffects.None, false, true);
        return new([
            new((int)Sh4CompilationConstants.Helper.Read8,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&Read8Service,
                Dynarec.DataType.I32, [Dynarec.DataType.I64], effects, true),
            new((int)Sh4CompilationConstants.Helper.Read16,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&Read16Service,
                Dynarec.DataType.I32, [Dynarec.DataType.I64], effects, true),
            new((int)Sh4CompilationConstants.Helper.Read32,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&Read32Service,
                Dynarec.DataType.I32, [Dynarec.DataType.I64], effects, true),
            new((int)Sh4CompilationConstants.Helper.Read64,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, ulong>)&Read64Service,
                Dynarec.DataType.I64, [Dynarec.DataType.I64], effects, true),
            new((int)Sh4CompilationConstants.Helper.Write8,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint, void>)&Write8Service,
                null, [Dynarec.DataType.I64, Dynarec.DataType.I32], effects, true),
            new((int)Sh4CompilationConstants.Helper.Write16,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint, void>)&Write16Service,
                null, [Dynarec.DataType.I64, Dynarec.DataType.I32], effects, true),
            new((int)Sh4CompilationConstants.Helper.Write32,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint, void>)&Write32Service,
                null, [Dynarec.DataType.I64, Dynarec.DataType.I32], effects, true),
            new((int)Sh4CompilationConstants.Helper.Write64,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, ulong, void>)&Write64Service,
                null, [Dynarec.DataType.I64, Dynarec.DataType.I64], effects, true),
            new((int)Sh4CompilationConstants.Helper.SyncSr,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, void>)&SyncSrService,
                null, [], effects, true),
            new((int)Sh4CompilationConstants.Helper.SyncFpscr,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, void>)&SyncFpscrService,
                null, [], effects, true),
            new((int)Sh4CompilationConstants.Helper.Prefetch,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, void>)&PrefetchService,
                null, [Dynarec.DataType.I32], effects, true),
            new((int)Sh4CompilationConstants.Helper.Illegal,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, void>)&IllegalService,
                null, [Dynarec.DataType.I32, Dynarec.DataType.I32], effects, true),
            new((int)Sh4CompilationConstants.Helper.Debug1,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, void>)&Debug1Service,
                null, [Dynarec.DataType.I32], effects, true),
            new((int)Sh4CompilationConstants.Helper.Debug3,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, uint, void>)&Debug3Service,
                null, [Dynarec.DataType.I32, Dynarec.DataType.I32, Dynarec.DataType.I32], effects, true),
            new((int)Sh4CompilationConstants.Helper.FloatProtected,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, uint>)&FloatProtectedService,
                Dynarec.DataType.I32, [Dynarec.DataType.I32, Dynarec.DataType.I32], effects, true),
            new((int)Sh4CompilationConstants.Helper.FloatConvert,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, uint>)&FloatConvertService,
                Dynarec.DataType.I32, [Dynarec.DataType.I32, Dynarec.DataType.I32], effects, true),
            new((int)Sh4CompilationConstants.Helper.FloatInnerProduct,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, uint>)&FloatInnerProductService,
                Dynarec.DataType.I32, [Dynarec.DataType.I32, Dynarec.DataType.I32], effects, true),
            new((int)Sh4CompilationConstants.Helper.FloatTransform,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, uint, void>)&FloatTransformService,
                null, [Dynarec.DataType.I32, Dynarec.DataType.I32, Dynarec.DataType.I32], effects, true),
            new((int)Sh4CompilationConstants.Helper.FloatSineCosine,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, ulong>)&FloatSineCosineService,
                Dynarec.DataType.I64, [Dynarec.DataType.I32], effects, true),
            new((int)Sh4CompilationConstants.Helper.FloatFusedMultiplyAdd,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, uint, uint>)&FloatFusedMultiplyAddService,
                Dynarec.DataType.I32, [Dynarec.DataType.I32, Dynarec.DataType.I32, Dynarec.DataType.I32], effects, true),
            new((int)Sh4CompilationConstants.Helper.RaiseException,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, void>)&RaiseExceptionService,
                null, [Dynarec.DataType.I32, Dynarec.DataType.I32], effects, true),
            new((int)Sh4CompilationConstants.Helper.UpdateInterrupts,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong>)&UpdateInterruptsService,
                Dynarec.DataType.I64, [], effects, true),
            new((int)Sh4CompilationConstants.Helper.Fallback,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, uint>)&FallbackService,
                Dynarec.DataType.I32, [Dynarec.DataType.I32, Dynarec.DataType.I32], effects, true),
            new((int)Sh4CompilationConstants.Helper.InvalidateCode,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, void>)&InvalidateCodeService,
                null, [], effects, true),
            new((int)Sh4CompilationConstants.Helper.CodeRead8,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&CodeRead8Service,
                Dynarec.DataType.I32, [Dynarec.DataType.I64], effects, true),
            new((int)Sh4CompilationConstants.Helper.CodeRead16,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&CodeRead16Service,
                Dynarec.DataType.I32, [Dynarec.DataType.I64], effects, true),
            new((int)Sh4CompilationConstants.Helper.CodeRead32,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&CodeRead32Service,
                Dynarec.DataType.I32, [Dynarec.DataType.I64], effects, true),
            new((int)Sh4CompilationConstants.Helper.CodeRead64,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, ulong>)&CodeRead64Service,
                Dynarec.DataType.I64, [Dynarec.DataType.I64], effects, true),
            new((int)Sh4CompilationConstants.Helper.FloatCommit32,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, uint, float, uint>)&FloatCommit32Service,
                Dynarec.DataType.I32, [Dynarec.DataType.I32, Dynarec.DataType.I32, Dynarec.DataType.I32, Dynarec.DataType.F32], effects, true),
            new((int)Sh4CompilationConstants.Helper.FloatCommit64,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, uint, double, uint>)&FloatCommit64Service,
                Dynarec.DataType.I32, [Dynarec.DataType.I32, Dynarec.DataType.I32, Dynarec.DataType.I32, Dynarec.DataType.F64], effects, true)
        ]);
    }
~~~

### Nouveau code
~~~csharp
    private static Dynarec.ServiceSet CreateServices()
    {
        var effects = new Dynarec.ServiceEffects(Dynarec.FieldSet.Every, Dynarec.FieldSet.Every,
            Dynarec.MemoryEffects.Read | Dynarec.MemoryEffects.Write | Dynarec.MemoryEffects.Observable,
            Dynarec.TimingEffects.None, false, true);
        // Both publication helpers may execute the protected instruction path.
        // Its exception entry can change the entire CPU state, not only FPSCR.
        var protectedFloatingEffects = new Dynarec.ServiceEffects(
            Dynarec.FieldSet.Every, Dynarec.FieldSet.Every,
            Dynarec.MemoryEffects.Read | Dynarec.MemoryEffects.Write | Dynarec.MemoryEffects.Observable,
            Dynarec.TimingEffects.None, true, true);
        return new([
            new((int)Sh4CompilationConstants.Helper.Read8,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&Read8Service,
                Dynarec.DataType.I32, [Dynarec.DataType.I64], effects, true),
            new((int)Sh4CompilationConstants.Helper.Read16,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&Read16Service,
                Dynarec.DataType.I32, [Dynarec.DataType.I64], effects, true),
            new((int)Sh4CompilationConstants.Helper.Read32,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&Read32Service,
                Dynarec.DataType.I32, [Dynarec.DataType.I64], effects, true),
            new((int)Sh4CompilationConstants.Helper.Read64,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, ulong>)&Read64Service,
                Dynarec.DataType.I64, [Dynarec.DataType.I64], effects, true),
            new((int)Sh4CompilationConstants.Helper.Write8,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint, void>)&Write8Service,
                null, [Dynarec.DataType.I64, Dynarec.DataType.I32], effects, true),
            new((int)Sh4CompilationConstants.Helper.Write16,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint, void>)&Write16Service,
                null, [Dynarec.DataType.I64, Dynarec.DataType.I32], effects, true),
            new((int)Sh4CompilationConstants.Helper.Write32,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint, void>)&Write32Service,
                null, [Dynarec.DataType.I64, Dynarec.DataType.I32], effects, true),
            new((int)Sh4CompilationConstants.Helper.Write64,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, ulong, void>)&Write64Service,
                null, [Dynarec.DataType.I64, Dynarec.DataType.I64], effects, true),
            new((int)Sh4CompilationConstants.Helper.SyncSr,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, void>)&SyncSrService,
                null, [], effects, true),
            new((int)Sh4CompilationConstants.Helper.SyncFpscr,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, void>)&SyncFpscrService,
                null, [], effects, true),
            new((int)Sh4CompilationConstants.Helper.Prefetch,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, void>)&PrefetchService,
                null, [Dynarec.DataType.I32], effects, true),
            new((int)Sh4CompilationConstants.Helper.Illegal,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, void>)&IllegalService,
                null, [Dynarec.DataType.I32, Dynarec.DataType.I32], effects, true),
            new((int)Sh4CompilationConstants.Helper.Debug1,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, void>)&Debug1Service,
                null, [Dynarec.DataType.I32], effects, true),
            new((int)Sh4CompilationConstants.Helper.Debug3,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, uint, void>)&Debug3Service,
                null, [Dynarec.DataType.I32, Dynarec.DataType.I32, Dynarec.DataType.I32], effects, true),
            new((int)Sh4CompilationConstants.Helper.FloatProtected,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, uint>)&FloatProtectedService,
                Dynarec.DataType.I32, [Dynarec.DataType.I32, Dynarec.DataType.I32], protectedFloatingEffects, true),
            new((int)Sh4CompilationConstants.Helper.FloatConvert,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, uint>)&FloatConvertService,
                Dynarec.DataType.I32, [Dynarec.DataType.I32, Dynarec.DataType.I32], effects, true),
            new((int)Sh4CompilationConstants.Helper.FloatInnerProduct,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, uint>)&FloatInnerProductService,
                Dynarec.DataType.I32, [Dynarec.DataType.I32, Dynarec.DataType.I32], effects, true),
            new((int)Sh4CompilationConstants.Helper.FloatTransform,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, uint, void>)&FloatTransformService,
                null, [Dynarec.DataType.I32, Dynarec.DataType.I32, Dynarec.DataType.I32], effects, true),
            new((int)Sh4CompilationConstants.Helper.FloatSineCosine,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, ulong>)&FloatSineCosineService,
                Dynarec.DataType.I64, [Dynarec.DataType.I32], effects, true),
            new((int)Sh4CompilationConstants.Helper.FloatFusedMultiplyAdd,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, uint, uint>)&FloatFusedMultiplyAddService,
                Dynarec.DataType.I32, [Dynarec.DataType.I32, Dynarec.DataType.I32, Dynarec.DataType.I32], effects, true),
            new((int)Sh4CompilationConstants.Helper.RaiseException,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, void>)&RaiseExceptionService,
                null, [Dynarec.DataType.I32, Dynarec.DataType.I32], effects, true),
            new((int)Sh4CompilationConstants.Helper.UpdateInterrupts,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong>)&UpdateInterruptsService,
                Dynarec.DataType.I64, [], effects, true),
            new((int)Sh4CompilationConstants.Helper.Fallback,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, uint>)&FallbackService,
                Dynarec.DataType.I32, [Dynarec.DataType.I32, Dynarec.DataType.I32], effects, true),
            new((int)Sh4CompilationConstants.Helper.InvalidateCode,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, void>)&InvalidateCodeService,
                null, [], effects, true),
            new((int)Sh4CompilationConstants.Helper.CodeRead8,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&CodeRead8Service,
                Dynarec.DataType.I32, [Dynarec.DataType.I64], effects, true),
            new((int)Sh4CompilationConstants.Helper.CodeRead16,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&CodeRead16Service,
                Dynarec.DataType.I32, [Dynarec.DataType.I64], effects, true),
            new((int)Sh4CompilationConstants.Helper.CodeRead32,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&CodeRead32Service,
                Dynarec.DataType.I32, [Dynarec.DataType.I64], effects, true),
            new((int)Sh4CompilationConstants.Helper.CodeRead64,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, ulong>)&CodeRead64Service,
                Dynarec.DataType.I64, [Dynarec.DataType.I64], effects, true),
            new((int)Sh4CompilationConstants.Helper.FloatCommit32,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, uint, float, uint>)&FloatCommit32Service,
                Dynarec.DataType.I32, [Dynarec.DataType.I32, Dynarec.DataType.I32, Dynarec.DataType.I32, Dynarec.DataType.F32], protectedFloatingEffects, true),
            new((int)Sh4CompilationConstants.Helper.FloatCommit64,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, uint, double, uint>)&FloatCommit64Service,
                Dynarec.DataType.I32, [Dynarec.DataType.I32, Dynarec.DataType.I32, Dynarec.DataType.I32, Dynarec.DataType.F64], protectedFloatingEffects, true)
        ]);
    }
~~~

## 6809 : reconstruire la clé de continuation en natif sans copie de registres

Fichier : `src/RetroMediaLab.Chips/CPU/Motorola/M6800/6809/Services/Execution/Dynarec/Motorola.6809.Compilation.Compiler.cs`.

### Code remplacé
~~~csharp
            private void Synchronize() => Call(Cpu6809NativeConstants.SynchronizeHelper, []);
~~~

### Nouveau code
~~~csharp
            private void Synchronize()
            {
                Dynarec.Value stage = Load(Cpu6809NativeConstants.Word.Continuation);
                Dynarec.Value plain = Or(Equal(stage, Const((uint)Cpu6809NativeConstants.Stage.Boundary)),
                    Equal(stage, Const((uint)Cpu6809NativeConstants.Stage.FetchOpcode)));
                Dynarec.Value instruction = Or(
                    ShiftLeft(Load(Cpu6809NativeConstants.Word.Opcode), Cpu6809NativeConstants.OpcodeKeyShift),
                    ShiftLeft(Load(Cpu6809NativeConstants.Word.Page), Cpu6809NativeConstants.PageKeyShift));
                Dynarec.Value postStage = Or(
                    Or(Equal(stage, Const((uint)Cpu6809NativeConstants.Stage.Indexed)),
                        Equal(stage, Const((uint)Cpu6809NativeConstants.Stage.Stack))),
                    Or(Equal(stage, Const((uint)Cpu6809NativeConstants.Stage.Transfer)),
                        Equal(stage, Const((uint)Cpu6809NativeConstants.Stage.InterruptReturn))));
                Dynarec.Value low = Or(stage, Or(Choose(plain, Const(0), instruction),
                    Choose(postStage, ShiftLeft(Load(Cpu6809NativeConstants.Word.Post),
                        Cpu6809NativeConstants.PostKeyShift), Const(0))));
                Dynarec.Value wide = Unary(Dynarec.IrOp.ZeroExtend, low, Dynarec.DataType.I64);
                Dynarec.Value freeRun = Unary(Dynarec.IrOp.ZeroExtend,
                    NonZero(Load(Cpu6809NativeConstants.Word.FreeRun)), Dynarec.DataType.I64);
                freeRun = _b.Emit(Dynarec.IrOp.ShiftLeft, Dynarec.DataType.I64, freeRun,
                    Const(Cpu6809NativeConstants.FreeRunKeyShift));
                Store(Cpu6809NativeConstants.Word.ModeLow,
                    _b.Emit(Dynarec.IrOp.Or, Dynarec.DataType.I64, wide, freeRun));
                Store(Cpu6809NativeConstants.Word.VariantLow, _b.Constant(Dynarec.DataType.I64, 0));
            }
~~~

## 6809 : fin native après les cycles matériels conservés

Fichier : `src/RetroMediaLab.Chips/CPU/Motorola/M6800/6809/Services/Execution/Dynarec/Motorola.6809.Compilation.Compiler.cs`.

### Code remplacé
~~~csharp
                Call(Cpu6809NativeConstants.FinishHelper, []);
~~~

### Nouveau code
~~~csharp
                Next(Cpu6809NativeConstants.Stage.Boundary);
~~~

## 6809 : matérialiser le miroir seulement au besoin de traduction

Fichier : `src/RetroMediaLab.Chips/CPU/Motorola/M6800/6809/Services/Execution/Dynarec/Motorola.6809.Dynarec.Frontend.cs`.

### Code remplacé
~~~csharp
            EnsureOwner();
            if (location != _cpu.ExportPortable6809())
~~~

### Nouveau code
~~~csharp
            EnsureOwner();
            _cpu.ImportPortable6809();
            if (location != _cpu.ExportPortable6809())
~~~

## 6809 : révision de la continuation native

Fichier : `src/RetroMediaLab.Chips/CPU/Motorola/M6800/6809/Constants/Motorola.6809.Compilation.Constants.cs`.

### Code remplacé
~~~csharp
internal const ulong FrontendRevision = 2;
~~~

### Nouveau code
~~~csharp
internal const ulong FrontendRevision = 3;
~~~

## 6809 : utiliser la primitive booléenne déjà disponible

Fichier : `src/RetroMediaLab.Chips/CPU/Motorola/M6800/6809/Services/Execution/Dynarec/Motorola.6809.Compilation.Compiler.cs`.

### Code remplacé
~~~csharp
NonZero(Load(Cpu6809NativeConstants.Word.FreeRun))
~~~

### Nouveau code
~~~csharp
Binary(Dynarec.IrOp.LessUnsigned, Const(0), Load(Cpu6809NativeConstants.Word.FreeRun))
~~~

## Z80 bus : appliquer la fin native déjà utilisée pour les autres frontends

Fichier : `src/RetroMediaLab.Chips/CPU/Zilog/Z80/Bus/Services/Execution/Dynarec/Z80.Bus.Compilation.Compiler.cs`.

### Code remplacé
~~~csharp
            Call(Z80BusCompilationConstants.Helper.Finish);
~~~

### Nouveau code
~~~csharp
            Store(Z80BusCompilationConstants.Word.Point, (uint)Z80BusCompilationConstants.Point.Complete);
            Dynarec.Value mode = _b.Constant(Dynarec.DataType.I64, (uint)Z80BusCompilationConstants.Point.Complete);
            AddMode(Load(Z80BusCompilationConstants.Word.Flow), Z80BusCompilationConstants.FlowShift);
            AddMode(Load(Z80BusCompilationConstants.Word.Opcode), Z80BusCompilationConstants.OpcodeShift);
            AddMode(Load(Z80BusCompilationConstants.Word.Index), Z80BusCompilationConstants.IndexShift);
            AddMode(Load(Z80BusCompilationConstants.Word.Operation), Z80BusCompilationConstants.OperationShift);
            AddMode(Load(Z80BusCompilationConstants.Word.RegisterCode), Z80BusCompilationConstants.RegisterShift);
            AddMode(Load(Z80BusCompilationConstants.Word.PairCode), Z80BusCompilationConstants.PairShift);
            Dynarec.Value interruptKey = Or(Load(Z80BusCompilationConstants.Word.InterruptMode),
                Choose(NonZero(Load(Z80BusCompilationConstants.Word.InterruptSequence)),
                    C(Z80BusCompilationConstants.InterruptSequenceFlag), C(0)));
            AddMode(interruptKey, Z80BusCompilationConstants.InterruptShift);
            _b.Effect(Dynarec.IrOp.StoreState, mode, Dynarec.Value.None, Dynarec.Value.None,
                auxiliary: Field(Z80BusCompilationConstants.ModeOffset));

            void AddMode(Dynarec.Value value, int shift)
            {
                Dynarec.Value wide = Unary(Dynarec.IrOp.ZeroExtend, value, Dynarec.DataType.I64);
                wide = _b.Emit(Dynarec.IrOp.ShiftLeft, Dynarec.DataType.I64, wide, C(checked((uint)shift)));
                mode = _b.Emit(Dynarec.IrOp.Or, Dynarec.DataType.I64, mode, wide);
            }
~~~

## Z80 bus : révision de la fin native

Fichier : `src/RetroMediaLab.Chips/CPU/Zilog/Z80/Bus/Constants/Z80.Bus.Compilation.Constants.cs`.

### Code remplacé
~~~csharp
internal const ulong FrontendRevision = 2;
~~~

### Nouveau code
~~~csharp
internal const ulong FrontendRevision = 3;
~~~

## 6502 : une seule exportation à la sortie du service de préparation

Fichier : `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.Dynarec.Services.cs`.

### Code remplacé
~~~csharp
private uint PreparePhase()
        {
            Phase before = _cpu.cmos ? _cpu._cmosPhase : _cpu._nmosPhase;
            bool resetWasHeld = _cpu.cmos ? _cpu._cmosResetHeld : _cpu._nmosResetHeld;
            if (_cpu._samplesReset && _cpu.ResetInputActive)
            {
                if (_cpu._portableSinglePhase)
                {
                    if (_cpu.cmos) _cpu.HoldCmosReset();
                    else _cpu.HoldNmosReset();
                    _cpu._clockPhaseAdvanced = false;
                    _cpu.Tick();
                }
                else
                {
                    // Le reset doit également publier les fronts de l'oscillateur.
                    // Le chemin canonique ne décode aucune instruction quand RESET
                    // était actif à la préparation de ce cycle.
                    bool interpreting = _cpu._portableInterpreting;
                    _cpu._portableInterpreting = true;
                    try { _cpu.Clock(); }
                    finally { _cpu._portableInterpreting = interpreting; }
                }
                _cpu.ExportPortable6502();
                return Cpu6502CompilationConstants.PhaseConsumed;
            }
            if (_cpu.cmos)
            {
                if (_cpu._cmosResetHeld) _cpu.BeginCmosReset();
                if (_cpu._cmosPhase == Phase.Opcode)
                {
                    _cpu._cmosFlagsBefore = _cpu._p;
                    if (_cpu._nmiAccepted) _cpu.BeginCmosInterrupt(Cpu6502Constants.NmiVector);
                    else if (_cpu._irqPending) _cpu.BeginCmosInterrupt(Cpu6502Constants.IrqVector);
                    else _cpu._instructionAddress = _cpu._pc;
                }
            }
            else
            {
                if (_cpu._nmosResetHeld) _cpu.BeginNmosReset();
                if (_cpu._nmosPhase == Phase.Opcode)
                {
                    _cpu._nmosFlagsBefore = _cpu._p;
                    if (_cpu._nmiAccepted) _cpu.BeginNmosInterrupt(Cpu6502Constants.NmiVector);
                    else if (_cpu._irqPending) _cpu.BeginNmosInterrupt(Cpu6502Constants.IrqVector);
                    else _cpu._instructionAddress = _cpu._pc;
                }
            }
            Phase after = _cpu.cmos ? _cpu._cmosPhase : _cpu._nmosPhase;
            if (before != after || resetWasHeld)
            {
                _cpu.ExportPortable6502();
                return before == after ? Cpu6502CompilationConstants.PhaseReady : Cpu6502CompilationConstants.PhaseChanged;
            }
            if (before == Phase.Opcode)
            {
                _cpu.PortableWords[(int)Cpu6502CompilationConstants.Word.FlagsBefore] = _cpu.cmos ? _cpu._cmosFlagsBefore : _cpu._nmosFlagsBefore;
                _cpu.PortableWords[(int)Cpu6502CompilationConstants.Word.InstructionAddress] = _cpu._instructionAddress;
            }
            return Cpu6502CompilationConstants.PhaseReady;
        }
~~~

### Nouveau code
~~~csharp
private uint PreparePhase()
        {
            Phase before = _cpu.cmos ? _cpu._cmosPhase : _cpu._nmosPhase;
            bool resetWasHeld = _cpu.cmos ? _cpu._cmosResetHeld : _cpu._nmosResetHeld;
            if (_cpu._samplesReset && _cpu.ResetInputActive)
            {
                if (_cpu._portableSinglePhase)
                {
                    if (_cpu.cmos) _cpu.HoldCmosReset();
                    else _cpu.HoldNmosReset();
                    _cpu._clockPhaseAdvanced = false;
                    _cpu.Tick();
                }
                else
                {
                    // Le reset doit également publier les fronts de l'oscillateur.
                    // Le chemin canonique ne décode aucune instruction quand RESET
                    // était actif à la préparation de ce cycle.
                    bool interpreting = _cpu._portableInterpreting;
                    _cpu._portableInterpreting = true;
                    try { _cpu.Clock(); }
                    finally { _cpu._portableInterpreting = interpreting; }
                }
                return Cpu6502CompilationConstants.PhaseConsumed;
            }
            if (_cpu.cmos)
            {
                if (_cpu._cmosResetHeld) _cpu.BeginCmosReset();
                if (_cpu._cmosPhase == Phase.Opcode)
                {
                    _cpu._cmosFlagsBefore = _cpu._p;
                    if (_cpu._nmiAccepted) _cpu.BeginCmosInterrupt(Cpu6502Constants.NmiVector);
                    else if (_cpu._irqPending) _cpu.BeginCmosInterrupt(Cpu6502Constants.IrqVector);
                    else _cpu._instructionAddress = _cpu._pc;
                }
            }
            else
            {
                if (_cpu._nmosResetHeld) _cpu.BeginNmosReset();
                if (_cpu._nmosPhase == Phase.Opcode)
                {
                    _cpu._nmosFlagsBefore = _cpu._p;
                    if (_cpu._nmiAccepted) _cpu.BeginNmosInterrupt(Cpu6502Constants.NmiVector);
                    else if (_cpu._irqPending) _cpu.BeginNmosInterrupt(Cpu6502Constants.IrqVector);
                    else _cpu._instructionAddress = _cpu._pc;
                }
            }
            Phase after = _cpu.cmos ? _cpu._cmosPhase : _cpu._nmosPhase;
            if (before != after || resetWasHeld)
            {
                return before == after ? Cpu6502CompilationConstants.PhaseReady : Cpu6502CompilationConstants.PhaseChanged;
            }
            if (before == Phase.Opcode)
            {
                _cpu.PortableWords[(int)Cpu6502CompilationConstants.Word.FlagsBefore] = _cpu.cmos ? _cpu._cmosFlagsBefore : _cpu._nmosFlagsBefore;
                _cpu.PortableWords[(int)Cpu6502CompilationConstants.Word.InstructionAddress] = _cpu._instructionAddress;
            }
            return Cpu6502CompilationConstants.PhaseReady;
        }
~~~

## 6502 : InvalidateCode sans copie du processeur

Fichier : `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.Dynarec.Services.cs`.

### Code remplacé
~~~csharp
        private static void InvalidateCodeService(Dynarec.NativeContext* context)
        {
            try
            {
                PortableFrontend owner = Owner(context);
                owner._cpu.ImportPortable6502();
                try
                {
                    owner.InvalidateCurrentCode();
                }
                finally { context->Location = owner._cpu.ExportPortable6502(); }
            }
            catch (Exception error) { Dynarec.ReportFault(context, error); }
        }
~~~

### Nouveau code
~~~csharp
        private static void InvalidateCodeService(Dynarec.NativeContext* context)
        {
            try
            {
                PortableFrontend owner = Owner(context);
                try
                {
                    owner.InvalidateCurrentCode();
                }
                finally { context->Location = owner.StateLocation(); }
            }
            catch (Exception error) { Dynarec.ReportFault(context, error); }
        }
~~~

## 6502 : ReadDirect sans copie du processeur

Fichier : `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.Dynarec.Services.cs`.

### Code remplacé
~~~csharp
        private static uint ReadDirectService(Dynarec.NativeContext* context, ulong address)
        {
            try
            {
                PortableFrontend owner = Owner(context);
                owner._cpu.ImportPortable6502();
                try
                {
                    owner._directReadUnavailable = true;
                    owner._preciseReadAddresses.Add(owner._cpu._pc);
                    owner._runtime!.Invalidate(Cpu6502CompilationConstants.CodeSpace, owner._cpu._pc, 1);
                    context->Reason = Dynarec.ExitReason.Service;
                    return 0;
                }
                finally { context->Location = owner._cpu.ExportPortable6502(); }
            }
            catch (Exception error) { Dynarec.ReportFault(context, error); return 0; }
        }
~~~

### Nouveau code
~~~csharp
        private static uint ReadDirectService(Dynarec.NativeContext* context, ulong address)
        {
            try
            {
                PortableFrontend owner = Owner(context);
                try
                {
                    owner._directReadUnavailable = true;
                    owner._preciseReadAddresses.Add(unchecked((ushort)owner._cpu.PortableWords[(int)Cpu6502CompilationConstants.Word.Pc]));
                    owner._runtime!.Invalidate(Cpu6502CompilationConstants.CodeSpace, unchecked((ushort)owner._cpu.PortableWords[(int)Cpu6502CompilationConstants.Word.Pc]), 1);
                    context->Reason = Dynarec.ExitReason.Service;
                    return 0;
                }
                finally { context->Location = owner.StateLocation(); }
            }
            catch (Exception error) { Dynarec.ReportFault(context, error); return 0; }
        }
~~~

## 6502 : adresse de code depuis son état natif déjà publié

Fichier : `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.Dynarec.Services.cs`.

### Code remplacé
~~~csharp
_runtime!.Invalidate(Cpu6502CompilationConstants.CodeSpace, _cpu._instructionAddress, 1);
~~~

### Nouveau code
~~~csharp
_runtime!.Invalidate(Cpu6502CompilationConstants.CodeSpace, unchecked((ushort)_cpu.PortableWords[(int)Cpu6502CompilationConstants.Word.InstructionAddress]), 1);
~~~

## 6502 : résolution du vecteur avec les seuls champs concernés

Fichier : `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.Dynarec.Services.cs`.

### Code remplacé
~~~csharp
        private static void ResolveVectorService(Dynarec.NativeContext* context)
        {
            try
            {
                PortableFrontend owner = Owner(context);
                owner._cpu.ImportPortable6502();
                try
                {
                    owner.ResolveVector();
                }
                finally { context->Location = owner._cpu.ExportPortable6502(); }
            }
            catch (Exception error) { Dynarec.ReportFault(context, error); }
        }
~~~

### Nouveau code
~~~csharp
        private static void ResolveVectorService(Dynarec.NativeContext* context)
        {
            try
            {
                PortableFrontend owner = Owner(context);
                uint[] words = owner._cpu.PortableWords;
                ushort vector = unchecked((ushort)words[(int)Cpu6502CompilationConstants.Word.Vector]);
                bool hardware = words[(int)Cpu6502CompilationConstants.Word.HardwareInterrupt] != 0;
                if (owner._cpu.cmos)
                {
                    owner._cpu._cmosVector = vector;
                    owner._cpu._cmosHardwareInterrupt = hardware;
                }
                else
                {
                    owner._cpu._nmosVector = vector;
                    owner._cpu._nmosHardwareInterrupt = hardware;
                }
                try { owner.ResolveVector(); }
                finally
                {
                    words[(int)Cpu6502CompilationConstants.Word.Vector] = owner._cpu.cmos
                        ? owner._cpu._cmosVector : owner._cpu._nmosVector;
                    context->Location = owner.StateLocation();
                }
            }
            catch (Exception error) { Dynarec.ReportFault(context, error); }
        }
~~~

## 80186 : publier la localisation sans recopier les registres

Fichier : `src/RetroMediaLab.Chips/CPU/Intel/MCS80x86/80186/Services/Execution/Dynarec/Cpu.80186.Dynarec.State.cs`.

### Code remplacé
~~~csharp
        ulong mode = Portable80186Mode;
        int modeWord = Cpu80186CompilationConstants.ModeOffset / sizeof(uint);
        words[modeWord] = (uint)mode;
        words[modeWord + 1] = (uint)(mode >> Cpu80186CompilationConstants.StateBits);
        int variantWord = Cpu80186CompilationConstants.VariantOffset / sizeof(uint);
        words[variantWord] = _segments[Constants.Cpu80186Constants.Cs];
        words[variantWord + 1] = 0;
        return new(IP, mode, _segments[Constants.Cpu80186Constants.Cs], 0);
    }
~~~

### Nouveau code
~~~csharp
        return PublishPortable80186Location();
    }

    private Dynarec.TranslationLocation PublishPortable80186Location()
    {
        uint[] words = Portable80186Words;
        ulong mode = Portable80186Mode;
        int modeWord = Cpu80186CompilationConstants.ModeOffset / sizeof(uint);
        words[modeWord] = (uint)mode;
        words[modeWord + 1] = (uint)(mode >> Cpu80186CompilationConstants.StateBits);
        int variantWord = Cpu80186CompilationConstants.VariantOffset / sizeof(uint);
        words[variantWord] = unchecked((ushort)words[(int)Cpu80186CompilationConstants.Word.Cs]);
        words[variantWord + 1] = 0;
        return new(unchecked((ushort)words[(int)Cpu80186CompilationConstants.Word.Ip]), mode, unchecked((ushort)words[(int)Cpu80186CompilationConstants.Word.Cs]), 0);
    }
~~~

## 80186 : vidage de prélecture avec CS et IP seulement

Fichier : `src/RetroMediaLab.Chips/CPU/Intel/MCS80x86/80186/Services/Execution/Dynarec/Cpu.80186.Dynarec.Services.cs`.

### Code remplacé
~~~csharp
        private void Flush(Dynarec.NativeContext* context)
        {
            _cpu.ImportPortable80186();
            try
            {
                _cpu.FlushPrefetch();
            }
            finally { context->Location = _cpu.ExportPortable80186(); }
        }
~~~

### Nouveau code
~~~csharp
        private void Flush(Dynarec.NativeContext* context)
        {
            uint[] words = _cpu.Portable80186Words;
            _cpu.IP = unchecked((ushort)words[(int)Cpu80186CompilationConstants.Word.Ip]);
            _cpu._segments[Cpu80186Constants.Cs] = unchecked((ushort)words[(int)Cpu80186CompilationConstants.Word.Cs]);
            try { _cpu.FlushPrefetch(); }
            finally { context->Location = _cpu.PublishPortable80186Location(); }
        }
~~~

## 80186 : fin de préfixes sans aller-retour des registres

Fichier : `src/RetroMediaLab.Chips/CPU/Intel/MCS80x86/80186/Services/Execution/Dynarec/Cpu.80186.Dynarec.Services.cs`.

### Code remplacé
~~~csharp
        private void FinishPrefixes(Dynarec.NativeContext* context)
        {
            _cpu.ImportPortable80186();
            try
            {
                _cpu.FinishPortable80186Prefixes();
            }
            finally { context->Location = _cpu.ExportPortable80186(); }
        }
~~~

### Nouveau code
~~~csharp
        private void FinishPrefixes(Dynarec.NativeContext* context)
        {
            try { _cpu.FinishPortable80186Prefixes(); }
            finally
            {
                _cpu.Portable80186Words[(int)Cpu80186CompilationConstants.Word.PrefixPending] = _cpu._prefixPending ? 1u : 0u;
                context->Location = _cpu.PublishPortable80186Location();
            }
        }
~~~

## 6502 : même qualification des cycles depuis les deux représentations de contrôle

Fichier : `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.Dynarec.Direct.Memory.cs`.

### Code remplacé
~~~csharp
    private bool CanDeferReadCycles => !cmos && bus.SupportsDeferredReadCycles
        && _cyclePins is null && !HasClockReceiver && !_externalClockDriven
        && !_samplesReady && !_samplesReset && !_samplesOverflow && !_samplesDataEnable && !_publishesSync
        && !_nmosOpcodeHeld && !_nmosResetHeld && !_nmosHeldSync
        && !_irqPending && !_nmiAccepted;
~~~

### Nouveau code
~~~csharp
    private bool CanDeferReadCycles => CanDeferReadCyclesFor(_nmosOpcodeHeld, _nmosResetHeld, _nmosHeldSync);

    private bool CanDeferReadCyclesFor(bool opcodeHeld, bool resetHeld, bool heldSync)
        => !cmos && bus.SupportsDeferredReadCycles
        && _cyclePins is null && !HasClockReceiver && !_externalClockDriven
        && !_samplesReady && !_samplesReset && !_samplesOverflow && !_samplesDataEnable && !_publishesSync
        && !opcodeHeld && !resetHeld && !heldSync
        && !_irqPending && !_nmiAccepted;
~~~

## 6502 : publier une clé exacte sans recopier les registres

Fichier : `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.Dynarec.State.cs`.

### Code remplacé
~~~csharp
        ulong modeKey = Portable6502Mode;
        ulong variant = (_clockPresentOnly ? Cpu6502CompilationConstants.PresentOnlyVariant : 0UL)
            | (_portableSinglePhase ? Cpu6502CompilationConstants.SinglePhaseVariant : 0UL)
            | (_portableAtomicInstructions ? Cpu6502CompilationConstants.AtomicReadVariant : 0UL)
            | (_portableAtomicInstructions && (cmos ? _cmosPhase : _nmosPhase) == Phase.Opcode
                && !CanDeferReadCycles ? Cpu6502CompilationConstants.PreciseReadVariant : 0UL);
        words[(int)Cpu6502CompilationConstants.Word.ModeLow] = (uint)modeKey;
        words[(int)Cpu6502CompilationConstants.Word.ModeHigh] = (uint)(modeKey >> Cpu6502CompilationConstants.StateWordBits);
        words[(int)Cpu6502CompilationConstants.Word.VariantLow] = (uint)variant;
        words[(int)Cpu6502CompilationConstants.Word.VariantHigh] = (uint)(variant >> Cpu6502CompilationConstants.StateWordBits);
        return new((cmos ? _cmosPhase : _nmosPhase) == Phase.Opcode
            ? _pc : Cpu6502CompilationConstants.PhaseRecipeKeyPc, modeKey, variant, 0);
    }
~~~

### Nouveau code
~~~csharp
        return PublishPortable6502Location();
    }

    private Dynarec.TranslationLocation PublishPortable6502Location()
    {
        uint[] words = PortableWords;
        uint phase = words[(int)Cpu6502CompilationConstants.Word.Phase];
        bool opcode = phase == (uint)Phase.Opcode;
        ulong modeKey = (uint)Variant
            | ((words[(int)Cpu6502CompilationConstants.Word.P] & Decimal) != 0
                ? 1UL << Cpu6502CompilationConstants.DecimalKeyShift : 0UL)
            | (_samplesReset ? 1UL << Cpu6502CompilationConstants.ResetSamplingKeyShift : 0UL)
            | ((ulong)phase << Cpu6502CompilationConstants.PhaseKeyShift);
        if (!opcode)
            modeKey |= (ulong)words[(int)Cpu6502CompilationConstants.Word.Operation] << Cpu6502CompilationConstants.OperationKeyShift
                | (ulong)words[(int)Cpu6502CompilationConstants.Word.AddressMode] << Cpu6502CompilationConstants.AddressModeKeyShift
                | (ulong)words[(int)Cpu6502CompilationConstants.Word.RepeatedCycles] << Cpu6502CompilationConstants.RepeatedKeyShift;
        bool direct = CanDeferReadCyclesFor(
            words[(int)Cpu6502CompilationConstants.Word.OpcodeHeld] != 0,
            words[(int)Cpu6502CompilationConstants.Word.ResetHeld] != 0,
            words[(int)Cpu6502CompilationConstants.Word.HeldSync] != 0);
        ulong variant = (_clockPresentOnly ? Cpu6502CompilationConstants.PresentOnlyVariant : 0UL)
            | (_portableSinglePhase ? Cpu6502CompilationConstants.SinglePhaseVariant : 0UL)
            | (_portableAtomicInstructions ? Cpu6502CompilationConstants.AtomicReadVariant : 0UL)
            | (_portableAtomicInstructions && opcode && !direct
                ? Cpu6502CompilationConstants.PreciseReadVariant : 0UL);
        words[(int)Cpu6502CompilationConstants.Word.ModeLow] = (uint)modeKey;
        words[(int)Cpu6502CompilationConstants.Word.ModeHigh] = (uint)(modeKey >> Cpu6502CompilationConstants.StateWordBits);
        words[(int)Cpu6502CompilationConstants.Word.VariantLow] = (uint)variant;
        words[(int)Cpu6502CompilationConstants.Word.VariantHigh] = (uint)(variant >> Cpu6502CompilationConstants.StateWordBits);
        return new(opcode ? unchecked((ushort)words[(int)Cpu6502CompilationConstants.Word.Pc])
            : Cpu6502CompilationConstants.PhaseRecipeKeyPc, modeKey, variant, 0);
    }
~~~

## 6502 : clé fraîche après ResolveVector sans retour au snapshot complet

Fichier : `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.Dynarec.Services.cs`.

### Code remplacé
~~~csharp
        private static void ResolveVectorService(Dynarec.NativeContext* context)
        {
            try
            {
                PortableFrontend owner = Owner(context);
                uint[] words = owner._cpu.PortableWords;
                ushort vector = unchecked((ushort)words[(int)Cpu6502CompilationConstants.Word.Vector]);
                bool hardware = words[(int)Cpu6502CompilationConstants.Word.HardwareInterrupt] != 0;
                if (owner._cpu.cmos)
                {
                    owner._cpu._cmosVector = vector;
                    owner._cpu._cmosHardwareInterrupt = hardware;
                }
                else
                {
                    owner._cpu._nmosVector = vector;
                    owner._cpu._nmosHardwareInterrupt = hardware;
                }
                try { owner.ResolveVector(); }
                finally
                {
                    words[(int)Cpu6502CompilationConstants.Word.Vector] = owner._cpu.cmos
                        ? owner._cpu._cmosVector : owner._cpu._nmosVector;
                    context->Location = owner.StateLocation();
                }
            }
            catch (Exception error) { Dynarec.ReportFault(context, error); }
        }
~~~

### Nouveau code
~~~csharp
        private static void ResolveVectorService(Dynarec.NativeContext* context)
        {
            try
            {
                PortableFrontend owner = Owner(context);
                uint[] words = owner._cpu.PortableWords;
                ushort vector = unchecked((ushort)words[(int)Cpu6502CompilationConstants.Word.Vector]);
                bool hardware = words[(int)Cpu6502CompilationConstants.Word.HardwareInterrupt] != 0;
                if (owner._cpu.cmos)
                {
                    owner._cpu._cmosVector = vector;
                    owner._cpu._cmosHardwareInterrupt = hardware;
                }
                else
                {
                    owner._cpu._nmosVector = vector;
                    owner._cpu._nmosHardwareInterrupt = hardware;
                }
                try { owner.ResolveVector(); }
                finally
                {
                    words[(int)Cpu6502CompilationConstants.Word.Vector] = owner._cpu.cmos
                        ? owner._cpu._cmosVector : owner._cpu._nmosVector;
                    context->Location = owner._cpu.PublishPortable6502Location();
                }
            }
            catch (Exception error) { Dynarec.ReportFault(context, error); }
        }
~~~

## 6502 : clé fraîche après InvalidateCode sans retour au snapshot complet

Fichier : `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.Dynarec.Services.cs`.

### Code remplacé
~~~csharp
        private static void InvalidateCodeService(Dynarec.NativeContext* context)
        {
            try
            {
                PortableFrontend owner = Owner(context);
                try
                {
                    owner.InvalidateCurrentCode();
                }
                finally { context->Location = owner.StateLocation(); }
            }
            catch (Exception error) { Dynarec.ReportFault(context, error); }
        }
~~~

### Nouveau code
~~~csharp
        private static void InvalidateCodeService(Dynarec.NativeContext* context)
        {
            try
            {
                PortableFrontend owner = Owner(context);
                try
                {
                    owner.InvalidateCurrentCode();
                }
                finally { context->Location = owner._cpu.PublishPortable6502Location(); }
            }
            catch (Exception error) { Dynarec.ReportFault(context, error); }
        }
~~~

## 6502 : clé fraîche après ReadDirect sans retour au snapshot complet

Fichier : `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.Dynarec.Services.cs`.

### Code remplacé
~~~csharp
        private static uint ReadDirectService(Dynarec.NativeContext* context, ulong address)
        {
            try
            {
                PortableFrontend owner = Owner(context);
                try
                {
                    owner._directReadUnavailable = true;
                    owner._preciseReadAddresses.Add(unchecked((ushort)owner._cpu.PortableWords[(int)Cpu6502CompilationConstants.Word.Pc]));
                    owner._runtime!.Invalidate(Cpu6502CompilationConstants.CodeSpace, unchecked((ushort)owner._cpu.PortableWords[(int)Cpu6502CompilationConstants.Word.Pc]), 1);
                    context->Reason = Dynarec.ExitReason.Service;
                    return 0;
                }
                finally { context->Location = owner.StateLocation(); }
            }
            catch (Exception error) { Dynarec.ReportFault(context, error); return 0; }
        }
~~~

### Nouveau code
~~~csharp
        private static uint ReadDirectService(Dynarec.NativeContext* context, ulong address)
        {
            try
            {
                PortableFrontend owner = Owner(context);
                try
                {
                    owner._directReadUnavailable = true;
                    owner._preciseReadAddresses.Add(unchecked((ushort)owner._cpu.PortableWords[(int)Cpu6502CompilationConstants.Word.Pc]));
                    owner._runtime!.Invalidate(Cpu6502CompilationConstants.CodeSpace, unchecked((ushort)owner._cpu.PortableWords[(int)Cpu6502CompilationConstants.Word.Pc]), 1);
                    context->Reason = Dynarec.ExitReason.Service;
                    return 0;
                }
                finally { context->Location = owner._cpu.PublishPortable6502Location(); }
            }
            catch (Exception error) { Dynarec.ReportFault(context, error); return 0; }
        }
~~~

## 6502 : fin de reset avec les seuls effets de contrôle

Fichier : `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.Dynarec.Services.cs`.

### Code remplacé
~~~csharp
        private static void ResetCompleteService(Dynarec.NativeContext* context)
        {
            try
            {
                PortableFrontend owner = Owner(context);
                owner._cpu.ImportPortable6502();
                try
                {
                    owner._cpu._irqPending = false;
                    owner._cpu._nmiAccepted = owner._cpu._nmiPrevious;
                    if (owner._cpu.cmos) owner._cpu._cmosPhase = Phase.Opcode;
                    else owner._cpu._nmosPhase = Phase.Opcode;
                }
                finally { context->Location = owner._cpu.ExportPortable6502(); }
            }
            catch (Exception error) { Dynarec.ReportFault(context, error); }
        }
~~~

### Nouveau code
~~~csharp
        private static void ResetCompleteService(Dynarec.NativeContext* context)
        {
            try
            {
                PortableFrontend owner = Owner(context);
                owner._cpu._irqPending = false;
                owner._cpu._nmiAccepted = owner._cpu._nmiPrevious;
                owner._cpu.PortableWords[(int)Cpu6502CompilationConstants.Word.Phase] = (uint)Phase.Opcode;
                context->Location = owner._cpu.PublishPortable6502Location();
            }
            catch (Exception error) { Dynarec.ReportFault(context, error); }
        }
~~~

## 6502 : conserver le court-circuit de la qualification de lecture

Fichier : `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.Dynarec.State.cs`.

### Code remplacé
~~~csharp
        bool direct = CanDeferReadCyclesFor(
~~~

### Nouveau code
~~~csharp
        bool direct = !_portableAtomicInstructions || !opcode || CanDeferReadCyclesFor(
~~~

## 6502 : décodage sans importation doublée ni exportation des registres

Fichier : `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.Dynarec.Services.cs`.

### Code remplacé
~~~csharp
        private static void DecodeActualOpcodeService(Dynarec.NativeContext* context, uint opcode)
        {
            try
            {
                PortableFrontend owner = Owner(context);
                owner._cpu.ImportPortable6502();
                try
                {
                    owner.DecodeActualOpcode(opcode);
                }
                finally { context->Location = owner._cpu.ExportPortable6502(); }
            }
            catch (Exception error) { Dynarec.ReportFault(context, error); }
        }
~~~

### Nouveau code
~~~csharp
        private static void DecodeActualOpcodeService(Dynarec.NativeContext* context, uint opcode)
        {
            try
            {
                PortableFrontend owner = Owner(context);
                try
                {
                    owner.DecodeActualOpcode(opcode);
                }
                finally { context->Location = owner._cpu.PublishPortable6502Location(); }
            }
            catch (Exception error) { Dynarec.ReportFault(context, error); }
        }
~~~

## SSP1601 : dimension de la pile interne native

Fichier : `src/RetroMediaLab.Chips/Controllers/Sega/SVP/Modules/Samsung/SSP1601/Constants/Ssp1601.Dynarec.Constants.cs`.

### Code remplacé
~~~csharp
    internal const int StackBase = 0x448;
~~~

### Nouveau code
~~~csharp
    internal const int StackBase = 0x448;
    internal const int StackWords = 6;
~~~

## SSP1601 : révision de la pile native

Fichier : `src/RetroMediaLab.Chips/Controllers/Sega/SVP/Modules/Samsung/SSP1601/Constants/Ssp1601.Dynarec.Constants.cs`.

### Code remplacé
~~~csharp
internal const int Revision = 2;
~~~

### Nouveau code
~~~csharp
internal const int Revision = 3;
~~~

## SSP1601 : exposer les cellules de pile au traducteur interne

Fichier : `src/RetroMediaLab.Chips/Controllers/Sega/SVP/Modules/Samsung/SSP1601/Services/Dynarec/Ssp1601.Compilation.Registers.cs`.

### Code remplacé
~~~csharp
        fields.Add(new(fields.Count, SspConstants.RawPcOffset, Dynarec.DataType.I32));
~~~

### Nouveau code
~~~csharp
        for (int word = 0; word < SspConstants.StackWords; word++)
            fields.Add(new(fields.Count, SspConstants.StackBase + word * sizeof(ushort), Dynarec.DataType.I16));
        fields.Add(new(fields.Count, SspConstants.RawPcOffset, Dynarec.DataType.I32));
~~~

## SSP1601 : pousser la pile en natif selon le même rebouclage

Fichier : `src/RetroMediaLab.Chips/Controllers/Sega/SVP/Modules/Samsung/SSP1601/Services/Dynarec/Ssp1601.Compilation.Registers.cs`.

### Code remplacé
~~~csharp
    private Dynarec.Value ReadRegister(int register)
~~~

### Nouveau code
~~~csharp
    private void PushStackValue(Dynarec.Value value)
    {
        Dynarec.Value pointer = High(5);
        pointer = Select(B(Dynarec.IrOp.LessUnsigned, pointer, U(SspConstants.StackWords)), pointer, U(0));
        High(5, B(Dynarec.IrOp.Add, pointer, U(1)));
        Dynarec.Value word = Unary(Dynarec.IrOp.Truncate, Word(value), Dynarec.DataType.I16);
        for (int index = 0; index < SspConstants.StackWords; index++)
        {
            BeginIf(Eq(pointer, U(checked((uint)index))));
            StoreState(SspConstants.StackBase + index * sizeof(ushort), word);
            EndIf();
        }
    }

    private Dynarec.Value ReadRegister(int register)
~~~

## SSP1601 : écriture du registre pile sans callback

Fichier : `src/RetroMediaLab.Chips/Controllers/Sega/SVP/Modules/Samsung/SSP1601/Services/Dynarec/Ssp1601.Compilation.Registers.cs`.

### Code remplacé
~~~csharp
                Call(SspConstants.Helper.StackWrite, value);
~~~

### Nouveau code
~~~csharp
                PushStackValue(value);
~~~

## SSP1601 : appel de sous-programme avec pile native

Fichier : `src/RetroMediaLab.Chips/Controllers/Sega/SVP/Modules/Samsung/SSP1601/Services/Dynarec/Ssp1601.Compilation.Instructions.cs`.

### Code remplacé
~~~csharp
if (group == 0x24) Call(SspConstants.Helper.StackWrite, Pc);
~~~

### Nouveau code
~~~csharp
if (group == 0x24) PushStackValue(Pc);
~~~

## ARM26 : publication unique au debut de chaque instruction

Fichier : `src/RetroMediaLab.Chips/CPU/ARM/Common/ARM26/Services/Execution/Dynarec/Arm26.Dynarec.Services.cs`.

### Code remplacé
~~~csharp
        private uint BeginInstruction(uint address, uint expectedInstruction)
        {
            if (_canContinue?.Invoke() != true || _invalidated)
            {
                _cpu.ExportPortableControl();
                return Arm26CompilationConstants.BeginBudget;
            }
            if (!_cpu._pipelineReady || _cpu._deferredOperandMode.HasValue)
                return Arm26CompilationConstants.BeginInterpret;
            if (_cpu._address != address || _cpu._pipeline[0] != expectedInstruction)
            {
                Invalidate();
                return Arm26CompilationConstants.BeginInterpret;
            }
            if (_cpu.PortableInterruptPending)
                return Arm26CompilationConstants.BeginInterrupt;
            bool ready = _cpu.TryBeginInstruction(out uint instruction);
            _cpu.ExportPortableControl();
            if (!ready) return Arm26CompilationConstants.BeginInterpret;
            if (instruction != expectedInstruction)
                throw new InvalidOperationException(Arm26CompilationConstants.StateInvariant);
            _cpu.CompiledInstructions++;
            _cpu.NativeInstructions++;
            return Arm26CompilationConstants.BeginReady;
        }
~~~

### Nouveau code
~~~csharp
        private uint BeginInstruction(uint address, uint expectedInstruction)
        {
            if (_canContinue?.Invoke() != true || _invalidated)
            {
                return Arm26CompilationConstants.BeginBudget;
            }
            if (!_cpu._pipelineReady || _cpu._deferredOperandMode.HasValue)
                return Arm26CompilationConstants.BeginInterpret;
            if (_cpu._address != address || _cpu._pipeline[0] != expectedInstruction)
            {
                Invalidate();
                return Arm26CompilationConstants.BeginInterpret;
            }
            if (_cpu.PortableInterruptPending)
                return Arm26CompilationConstants.BeginInterrupt;
            bool ready = _cpu.TryBeginInstruction(out uint instruction);
            if (!ready) return Arm26CompilationConstants.BeginInterpret;
            if (instruction != expectedInstruction)
                throw new InvalidOperationException(Arm26CompilationConstants.StateInvariant);
            _cpu.CompiledInstructions++;
            _cpu.NativeInstructions++;
            return Arm26CompilationConstants.BeginReady;
        }
~~~

## 6502 : effets des helpers prives limites aux champs ecrits

Fichier : `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.Dynarec.Services.cs`.

### Code remplacé
~~~csharp
            return new([
~~~

### Nouveau code
~~~csharp
            Dynarec.ServiceEffects ControlEffects(bool mayExit, params Cpu6502CompilationConstants.Word[] written)
            {
                var fields = new int[written.Length + 4];
                fields[0] = (int)Cpu6502CompilationConstants.Word.ModeLow;
                fields[1] = (int)Cpu6502CompilationConstants.Word.ModeHigh;
                fields[2] = (int)Cpu6502CompilationConstants.Word.VariantLow;
                fields[3] = (int)Cpu6502CompilationConstants.Word.VariantHigh;
                for (int index = 0; index < written.Length; index++) fields[index + 4] = (int)written[index];
                return new(Dynarec.FieldSet.Every, new Dynarec.FieldSet(false, fields),
                    Dynarec.MemoryEffects.Observable, Dynarec.TimingEffects.None, mayExit, false);
            }
            var locationEffects = ControlEffects(true);
            var vectorEffects = ControlEffects(false, Cpu6502CompilationConstants.Word.Vector);
            var resetEffects = ControlEffects(false, Cpu6502CompilationConstants.Word.Phase);
            var decodeEffects = ControlEffects(false,
                Cpu6502CompilationConstants.Word.Operation, Cpu6502CompilationConstants.Word.AddressMode,
                Cpu6502CompilationConstants.Word.RepeatedCycles, Cpu6502CompilationConstants.Word.NopRemaining,
                Cpu6502CompilationConstants.Word.Phase);
            return new([
~~~

## 6502 : effets exacts de ResolveVectorHelper

Fichier : `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.Dynarec.Services.cs`.

### Code remplacé
~~~csharp
                new(Cpu6502CompilationConstants.ResolveVectorHelper,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, void>)&ResolveVectorService,
                    null, [], effects, true)
~~~

### Nouveau code
~~~csharp
                new(Cpu6502CompilationConstants.ResolveVectorHelper,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, void>)&ResolveVectorService,
                    null, [], vectorEffects, true)
~~~

## 6502 : effets exacts de ResetCompleteHelper

Fichier : `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.Dynarec.Services.cs`.

### Code remplacé
~~~csharp
                new(Cpu6502CompilationConstants.ResetCompleteHelper,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, void>)&ResetCompleteService,
                    null, [], effects, true)
~~~

### Nouveau code
~~~csharp
                new(Cpu6502CompilationConstants.ResetCompleteHelper,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, void>)&ResetCompleteService,
                    null, [], resetEffects, true)
~~~

## 6502 : effets exacts de InvalidateCodeHelper

Fichier : `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.Dynarec.Services.cs`.

### Code remplacé
~~~csharp
                new(Cpu6502CompilationConstants.InvalidateCodeHelper,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, void>)&InvalidateCodeService,
                    null, [], effects, true)
~~~

### Nouveau code
~~~csharp
                new(Cpu6502CompilationConstants.InvalidateCodeHelper,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, void>)&InvalidateCodeService,
                    null, [], locationEffects, true)
~~~

## 6502 : effets exacts de ReadDirectHelper

Fichier : `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.Dynarec.Services.cs`.

### Code remplacé
~~~csharp
                new(Cpu6502CompilationConstants.ReadDirectHelper,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&ReadDirectService,
                    Dynarec.DataType.I32, [Dynarec.DataType.I64], effects, true)
~~~

### Nouveau code
~~~csharp
                new(Cpu6502CompilationConstants.ReadDirectHelper,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&ReadDirectService,
                    Dynarec.DataType.I32, [Dynarec.DataType.I64], locationEffects, true)
~~~

## 6502 : effets exacts de DecodeActualOpcodeHelper

Fichier : `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.Dynarec.Services.cs`.

### Code remplacé
~~~csharp
                new(Cpu6502CompilationConstants.DecodeActualOpcodeHelper,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, void>)&DecodeActualOpcodeService,
                    null, [Dynarec.DataType.I32], effects, true)
~~~

### Nouveau code
~~~csharp
                new(Cpu6502CompilationConstants.DecodeActualOpcodeHelper,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, void>)&DecodeActualOpcodeService,
                    null, [Dynarec.DataType.I32], decodeEffects, true)
~~~

## 6502 : version des effets et synchronisations cibles

Fichier : `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Constants/Mos.6502.Compilation.Constants.cs`.

### Code remplacé
~~~csharp
internal const ulong HelperRevision = 13;
~~~

### Nouveau code
~~~csharp
internal const ulong HelperRevision = 14;
~~~

## 80186 : version des synchronisations de controle

Fichier : `src/RetroMediaLab.Chips/CPU/Intel/MCS80x86/80186/Constants/Cpu.80186.Compilation.Constants.cs`.

### Code remplacé
~~~csharp
internal const ulong HelperRevision = 2;
~~~

### Nouveau code
~~~csharp
internal const ulong HelperRevision = 3;
~~~

## SH-4 : constantes des conversions natives et gardes vectorielles

Fichier : `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Constants/Sh4.Compilation.Constants.cs`.

### Code remplacé
~~~csharp
    internal const uint FloatExponent = 0x7F800000;
~~~

### Nouveau code
~~~csharp
    internal const uint FloatExponent = 0x7F800000;
    internal const uint FloatFraction = 0x007FFFFF, FloatHiddenBit = 0x00800000;
    internal const int FloatFractionBits = 23, FloatExponentBias = 127;
    internal const int DoubleFractionBits = 52, DoubleExponentBias = 1023;
    internal const ulong DoubleFraction = 0x000FFFFFFFFFFFFFUL, DoubleHiddenBit = 0x0010000000000000UL;
    internal const ulong FloatIntegerBoundary = 0x4F000000UL;
    internal const ulong DoubleIntegerPositiveBoundary = 0x41E0000000000000UL;
    internal const ulong DoubleIntegerNegativeBoundary = 0x41E0000000200000UL;
    internal const uint VectorFloatingExceptionEnables = 0xB80;
~~~

## SH-4 : conversions natives par les operations entieres du moteur existant

Fichier : `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Compilation.Floating.Conversions.cs`.

### Code remplacé
~~~csharp

~~~

### Nouveau code
~~~csharp
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using static RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4ShilOperation;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed partial class Sh4PortableEmitter
{
    private void PublishNativeFloatingCauses(Dynarec.Value causes)
    {
        Dynarec.Value previous = ContextWord(Sh4ContextLayout.Fpscr);
        ContextWord(Sh4ContextLayout.Fpscr, Or(And(previous, ~(0x3Fu << 12)),
            Or(Binary(Dynarec.IrOp.ShiftLeft, causes, U(12)),
                Binary(Dynarec.IrOp.ShiftLeft, And(causes, 0x1F), U(2)))));
    }

    private Dynarec.Value IntegerTopBit(Dynarec.Value value)
    {
        Dynarec.Value top = U(0);
        for (int shift = 16; shift != 0; shift >>= 1)
        {
            Dynarec.Value upper = Binary(Dynarec.IrOp.ShiftRight, value, U((uint)shift));
            Dynarec.Value present = NonZero(upper);
            top = Choose(present, Add(top, U((uint)shift)), top);
            value = Choose(present, upper, value);
        }
        return top;
    }

    private bool TryEmitNativeConversion(Sh4ShilOpcode op)
    {
        if (op.Operation == shop_cvt_f2i_t)
        {
            EmitNativeFloatToInteger(op);
            return true;
        }
        if (op.Operation is not (shop_cvt_i2f_n or shop_cvt_i2f_z)) return false;
        Dynarec.Value value = Read(op.Source1);
        Dynarec.Value sign = And(value, Sh4CompilationConstants.FloatSign);
        Dynarec.Value magnitude = Choose(NonZero(sign), Sub(U(0), value), value);
        Dynarec.Value top = IntegerTopBit(magnitude);
        if (op.DoublePrecision)
        {
            Dynarec.Value fraction = EmitUnary(Dynarec.IrOp.ZeroExtend, magnitude, Dynarec.DataType.I64);
            fraction = EmitBinary(Dynarec.IrOp.ShiftLeft, fraction,
                Sub(U(Sh4CompilationConstants.DoubleFractionBits), top), Dynarec.DataType.I64);
            fraction = EmitBinary(Dynarec.IrOp.And, fraction, Constant(Sh4CompilationConstants.DoubleFraction), Dynarec.DataType.I64);
            Dynarec.Value exponent = EmitUnary(Dynarec.IrOp.ZeroExtend,
                Add(top, U(Sh4CompilationConstants.DoubleExponentBias)), Dynarec.DataType.I64);
            exponent = EmitBinary(Dynarec.IrOp.ShiftLeft, exponent,
                U(Sh4CompilationConstants.DoubleFractionBits), Dynarec.DataType.I64);
            Dynarec.Value wideSign = EmitUnary(Dynarec.IrOp.ZeroExtend, sign, Dynarec.DataType.I64);
            wideSign = EmitBinary(Dynarec.IrOp.ShiftLeft, wideSign, U(Sh4CompilationConstants.RegisterBits), Dynarec.DataType.I64);
            Dynarec.Value bits = EmitBinary(Dynarec.IrOp.Or, wideSign,
                EmitBinary(Dynarec.IrOp.Or, exponent, fraction, Dynarec.DataType.I64), Dynarec.DataType.I64);
            PublishNativeFloatingCauses(U(0));
            WriteFloatingBits(op.Destination, Choose(NonZero(magnitude), bits, Constant(0UL)), true);
            return true;
        }
        Dynarec.Value shiftCount = Choose(Binary(Dynarec.IrOp.LessUnsigned,
            U(Sh4CompilationConstants.FloatFractionBits), top), Sub(top, U(Sh4CompilationConstants.FloatFractionBits)), U(0));
        Dynarec.Value retained = Binary(Dynarec.IrOp.ShiftRight, magnitude, shiftCount);
        Dynarec.Value lost = Sub(magnitude, Binary(Dynarec.IrOp.ShiftLeft, retained, shiftCount));
        Dynarec.Value half = Binary(Dynarec.IrOp.ShiftLeft, U(1), Sub(shiftCount, U(1)));
        Dynarec.Value roundUp = Binary(Dynarec.IrOp.And,
            Binary(Dynarec.IrOp.Equal, And(ContextWord(Sh4ContextLayout.Fpscr), 3), U(0)),
            Binary(Dynarec.IrOp.And, NonZero(shiftCount), Or(
                Binary(Dynarec.IrOp.LessUnsigned, half, lost), Binary(Dynarec.IrOp.And,
                    Binary(Dynarec.IrOp.Equal, lost, half), And(retained, 1)))));
        retained = Add(retained, roundUp);
        Dynarec.Value carry = NonZero(Binary(Dynarec.IrOp.ShiftRight, retained,
            U(Sh4CompilationConstants.FloatFractionBits + 1)));
        retained = Choose(carry, Binary(Dynarec.IrOp.ShiftRight, retained, U(1)), retained);
        top = Add(top, carry);
        Dynarec.Value result = Or(sign, Or(And(retained, Sh4CompilationConstants.FloatFraction),
            Binary(Dynarec.IrOp.ShiftLeft, Add(top, U(Sh4CompilationConstants.FloatExponentBias)),
                U(Sh4CompilationConstants.FloatFractionBits))));
        result = Choose(NonZero(magnitude), result, U(0));
        Dynarec.Value precise = NonZero(lost);
        Dynarec.Value protectedPath = Binary(Dynarec.IrOp.And, precise,
            NonZero(And(ContextWord(Sh4ContextLayout.Fpscr), 1u << 7)));
        BeginIf(Zero(protectedPath));
        PublishNativeFloatingCauses(Choose(precise, U((uint)Sh4FpuCause.Inexact), U(0)));
        WriteFloatingBits(op.Destination, result, false);
        EndIf();
        BeginIf(protectedPath);
        EmitProtectedFloating(op);
        EndIf();
        return true;
    }

    private void EmitNativeFloatToInteger(Sh4ShilOpcode op)
    {
        bool wide = op.DoublePrecision;
        Dynarec.Value bits = FloatingBits(op.Source1, wide);
        if (!wide) bits = EmitUnary(Dynarec.IrOp.ZeroExtend, bits, Dynarec.DataType.I64);
        Dynarec.Value magnitude = EmitBinary(Dynarec.IrOp.And, bits,
            Constant(wide ? Sh4CompilationConstants.DoubleMagnitude : Sh4CompilationConstants.FloatMagnitude), Dynarec.DataType.I64);
        Dynarec.Value negative = Zero(EmitBinary(Dynarec.IrOp.Equal,
            EmitBinary(Dynarec.IrOp.And, bits, Constant(wide ? 0x8000000000000000UL : Sh4CompilationConstants.FloatSign), Dynarec.DataType.I64),
            Constant(0UL), Dynarec.DataType.I32));
        Dynarec.Value limit = Constant(wide ? Sh4CompilationConstants.DoubleIntegerPositiveBoundary : Sh4CompilationConstants.FloatIntegerBoundary);
        Dynarec.Value valid = EmitBinary(Dynarec.IrOp.LessUnsigned, magnitude, limit, Dynarec.DataType.I32);
        Dynarec.Value negativeValid = wide
            ? EmitBinary(Dynarec.IrOp.LessUnsigned, magnitude, Constant(Sh4CompilationConstants.DoubleIntegerNegativeBoundary), Dynarec.DataType.I32)
            : Zero(EmitBinary(Dynarec.IrOp.LessUnsigned, limit, magnitude, Dynarec.DataType.I32));
        valid = Choose(negative, negativeValid, valid);
        uint fractionBits = (uint)(wide ? Sh4CompilationConstants.DoubleFractionBits : Sh4CompilationConstants.FloatFractionBits);
        uint bias = (uint)(wide ? Sh4CompilationConstants.DoubleExponentBias : Sh4CompilationConstants.FloatExponentBias);
        Dynarec.Value exponent = EmitUnary(Dynarec.IrOp.Truncate,
            EmitBinary(Dynarec.IrOp.ShiftRight, magnitude, U(fractionBits), Dynarec.DataType.I64), Dynarec.DataType.I32);
        exponent = Sub(exponent, U(bias));
        Dynarec.Value mantissa = EmitBinary(Dynarec.IrOp.Or,
            EmitBinary(Dynarec.IrOp.And, magnitude, Constant(wide ? Sh4CompilationConstants.DoubleFraction : Sh4CompilationConstants.FloatFraction), Dynarec.DataType.I64),
            Constant(wide ? Sh4CompilationConstants.DoubleHiddenBit : Sh4CompilationConstants.FloatHiddenBit), Dynarec.DataType.I64);
        Dynarec.Value integer = Choose(Binary(Dynarec.IrOp.LessSigned, exponent, U(fractionBits)),
            EmitBinary(Dynarec.IrOp.ShiftRight, mantissa, Sub(U(fractionBits), exponent), Dynarec.DataType.I64),
            EmitBinary(Dynarec.IrOp.ShiftLeft, mantissa, Sub(exponent, U(fractionBits)), Dynarec.DataType.I64));
        integer = Choose(Binary(Dynarec.IrOp.LessSigned, exponent, U(0)), Constant(0UL), integer);
        Dynarec.Value result = EmitUnary(Dynarec.IrOp.Truncate, integer, Dynarec.DataType.I32);
        result = Choose(negative, Sub(U(0), result), result);
        Dynarec.Value nan = EmitBinary(Dynarec.IrOp.LessUnsigned,
            Constant(wide ? Sh4CompilationConstants.DoubleInfinity : Sh4CompilationConstants.FloatInfinity), magnitude, Dynarec.DataType.I32);
        result = Choose(valid, result, Choose(Binary(Dynarec.IrOp.And, Zero(negative), Zero(nan)), U(0x7FFFFFFF), U(0x80000000)));
        Dynarec.Value protectedPath = Binary(Dynarec.IrOp.And, Zero(valid),
            NonZero(And(ContextWord(Sh4ContextLayout.Fpscr), 1u << 11)));
        BeginIf(Zero(protectedPath));
        PublishNativeFloatingCauses(Choose(valid, U(0), U((uint)Sh4FpuCause.Invalid)));
        Write(op.Destination, result);
        EndIf();
        BeginIf(protectedPath);
        EmitProtectedFloating(op);
        EndIf();
    }
}
~~~

## SH-4 : raccorder les conversions natives et restaurer la garde historique FIPR FTRV

Fichier : `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Compilation.Floating.Status.cs`.

### Code remplacé
~~~csharp
        if (!op.HasFpscrEffects) return false;
~~~

### Nouveau code
~~~csharp
        if (!op.HasFpscrEffects) return false;
        if (TryEmitNativeConversion(op)) return true;
        if (op.Operation is shop_fipr or shop_ftrv)
        {
            Dynarec.Value ordinary = Zero(And(ContextWord(Sh4ContextLayout.Fpscr),
                Sh4CompilationConstants.VectorFloatingExceptionEnables));
            BeginIf(ordinary);
            if (!TryEmitSpecialFloating(op)) throw new InvalidOperationException(Sh4CompilationConstants.StateError);
            EndIf();
            BeginIf(Zero(ordinary));
            EmitProtectedFloating(op);
            EndIf();
            return true;
        }
~~~

## SH-4 : classification de la racine reciproque approximative

Fichier : `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Constants/Sh4.Compilation.Constants.cs`.

### Code remplacé
~~~csharp
    internal const uint VectorFloatingExceptionEnables = 0xB80;
~~~

### Nouveau code
~~~csharp
    internal const uint VectorFloatingExceptionEnables = 0xB80;
    internal const uint ReciprocalSqrtOpcodeMask = 0xF0FF, ReciprocalSqrtOpcode = 0xF07D;
~~~

## SH-4 : revisions des conversions et chemins specialises

Fichier : `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Constants/Sh4.Compilation.Constants.cs`.

### Code remplacé
~~~csharp
internal const ulong FrontendRevision = 4, StateRevision = 3, HelperRevision = 4;
~~~

### Nouveau code
~~~csharp
internal const ulong FrontendRevision = 5, StateRevision = 3, HelperRevision = 5;
~~~

## SH-4 : racine native pour FSRRA

Fichier : `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Compilation.Floating.Status.cs`.

### Code remplacé
~~~csharp
            shop_fsqrt => Dynarec.IrOp.FloatSqrt,
~~~

### Nouveau code
~~~csharp
            shop_fsqrt => Dynarec.IrOp.FloatSqrt,
            shop_fsrra => Dynarec.IrOp.FloatSqrt,
~~~

## SH-4 : reciprocal natif apres la racine comme dans le calcul existant

Fichier : `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Compilation.Floating.Status.cs`.

### Code remplacé
~~~csharp
        Dynarec.Value result = _b.Emit(operation, type, first, second);
~~~

### Nouveau code
~~~csharp
        Dynarec.Value result = _b.Emit(operation, type, first, second);
        if (op.Operation == shop_fsrra)
            result = _b.Emit(Dynarec.IrOp.FloatDivide, type,
                _b.Constant(Dynarec.DataType.F32, 0x3F800000), result);
~~~

## SH-4 : limiter le chemin FSRRA natif aux entrees positives normales

Fichier : `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Compilation.Floating.Status.cs`.

### Code remplacé
~~~csharp
        if (op.Operation is shop_fadd or shop_fsub or shop_fmul or shop_fdiv or shop_fsqrt)
~~~

### Nouveau code
~~~csharp
        if (op.Operation == shop_fsrra && !op.DoublePrecision)
        {
            Dynarec.Value bits = FloatingBits(op.Source1, false);
            Dynarec.Value ordinary = Binary(Dynarec.IrOp.And,
                OrdinaryFloatingOperand(op.Source1, false, false),
                Zero(And(bits, Sh4CompilationConstants.FloatSign)));
            BeginIf(ordinary);
            EmitNativeFloating(op);
            EndIf();
            BeginIf(Zero(ordinary));
            EmitProtectedFloating(op);
            EndIf();
            return true;
        }
        if (op.Operation is shop_fadd or shop_fsub or shop_fmul or shop_fdiv or shop_fsqrt)
~~~

## SH-4 : conserver le flag Inexact obligatoire de FSRRA

Fichier : `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Dynarec.Floating.Native.cs`.

### Code remplacé
~~~csharp
            bool precision = (status & inexact) != 0;
~~~

### Nouveau code
~~~csharp
            bool precision = (status & inexact) != 0 ||
                (opcode & Sh4CompilationConstants.ReciprocalSqrtOpcodeMask) == Sh4CompilationConstants.ReciprocalSqrtOpcode;
~~~

## SH-4 : effets et sorties du service FloatInnerProduct

Fichier : `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Dynarec.Services.cs`.

### Code remplacé
~~~csharp
            new((int)Sh4CompilationConstants.Helper.FloatInnerProduct,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, uint>)&FloatInnerProductService,
                Dynarec.DataType.I32, [Dynarec.DataType.I32, Dynarec.DataType.I32], effects, true)
~~~

### Nouveau code
~~~csharp
            new((int)Sh4CompilationConstants.Helper.FloatInnerProduct,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, uint>)&FloatInnerProductService,
                Dynarec.DataType.I32, [Dynarec.DataType.I32, Dynarec.DataType.I32], protectedFloatingEffects, true)
~~~

## SH-4 : effets et sorties du service FloatTransform

Fichier : `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Dynarec.Services.cs`.

### Code remplacé
~~~csharp
            new((int)Sh4CompilationConstants.Helper.FloatTransform,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, uint, void>)&FloatTransformService,
                null, [Dynarec.DataType.I32, Dynarec.DataType.I32, Dynarec.DataType.I32], effects, true)
~~~

### Nouveau code
~~~csharp
            new((int)Sh4CompilationConstants.Helper.FloatTransform,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, uint, void>)&FloatTransformService,
                null, [Dynarec.DataType.I32, Dynarec.DataType.I32, Dynarec.DataType.I32], protectedFloatingEffects, true)
~~~

## SSP1601 : depilage natif sans callback sur les etats valides

Fichier : `src/RetroMediaLab.Chips/Controllers/Sega/SVP/Modules/Samsung/SSP1601/Services/Dynarec/Ssp1601.Compilation.Registers.cs`.

### Code remplacé
~~~csharp
    private void PushStackValue(Dynarec.Value value)
~~~

### Nouveau code
~~~csharp
    private Dynarec.Value PopStackValue()
    {
        Dynarec.Value pointer = Word(B(Dynarec.IrOp.Subtract, High(5), U(1)));
        pointer = Select(B(Dynarec.IrOp.LessSigned,
            B(Dynarec.IrOp.ShiftLeft, pointer, U(SspConstants.HighShift)), U(0)),
            U(SspConstants.StackWords - 1), pointer);
        int direct = _b.CreateBlock(), invalid = _b.CreateBlock(), done = _b.CreateBlock();
        _b.Branch(B(Dynarec.IrOp.LessUnsigned, pointer, U(SspConstants.StackWords)), direct, invalid);
        _b.SelectBlock(direct);
        High(5, pointer);
        Dynarec.Value result = U(0);
        for (int index = 0; index < SspConstants.StackWords; index++)
        {
            Dynarec.Value word = Unary(Dynarec.IrOp.ZeroExtend,
                LoadState(SspConstants.StackBase + index * sizeof(ushort), Dynarec.DataType.I16), Dynarec.DataType.I32);
            result = Select(Eq(pointer, U(checked((uint)index))), word, result);
        }
        _b.Jump(done);
        _b.SelectBlock(invalid);
        // Preserve the original pointer update and exception for an invalid context.
        Dynarec.Value failed = CallValue(SspConstants.Helper.StackRead);
        _b.Jump(done);
        _b.SelectBlock(done);
        return _b.Phi(Dynarec.DataType.I32, [new(direct, result), new(invalid, failed)]);
    }

    private void PushStackValue(Dynarec.Value value)
~~~

## SSP1601 : raccorder la lecture native du registre pile

Fichier : `src/RetroMediaLab.Chips/Controllers/Sega/SVP/Modules/Samsung/SSP1601/Services/Dynarec/Ssp1601.Compilation.Registers.cs`.

### Code remplacé
~~~csharp
case 5: return CallValue(SspConstants.Helper.StackRead);
~~~

### Nouveau code
~~~csharp
case 5: return PopStackValue();
~~~

## Bilan du complement frontend par frontend

La comparaison directe utilise ae54dc7f9c lorsqu’un ancien émetteur correspondant existe. À défaut, les corrections reproduisent les mécanismes déjà corrigés dans les autres frontends : fin native, publication ciblée du contrôle, conservation des effets matériels. L’absence de vieux fichier n’est pas assimilée à la preuve d’une régression.

| Frontend | Parcours normal et correction ou conclusion |
|---|---|
| MOS 6502 NMOS/CMOS | Suppression des exportations doublées de PreparePhase. Résolution du vecteur limitée à ses champs. Invalidation et échec de lecture directe travaillent depuis les mots natifs. Décodage sans double importation. Fin de reset sans copie de tous les registres. Les clés sont recalculées depuis les mots natifs, avec la même qualification des lectures différées. Les effets déclarés couvrent précisément leurs écritures de contrôle. |
| Motorola 6809 | Les deux sites de Synchronize reconstruisent la clé en natif. FinishHelper est remplacé par la continuation Boundary native, après le Pad matériel conservé. Le miroir C# est matérialisé pour Translate si une région manque, ainsi qu’aux frontières déjà présentes. |
| Z80 à instructions | Fin native et mise à jour des cycles sans import/export complet déjà appliquées dans le premier lot. Les accès I/O et interruptions conservent leurs effets. |
| Z80 à séquenceur de bus et variantes | Finish ne recopie plus les registres : Point et Mode sont construits en natif à partir des champs effectifs. Les cycles de broches, les prises d’interruption et les opérations du séquenceur restent dans leurs helpers matériels. |
| Intel 80186 | Flush ne synchronise que CS et IP nécessaires à la prélecture. FinishPrefixes ne recopie plus les registres et publie le contrôle depuis les mots natifs. Finish de l’instruction conserve la prélecture, les pénalités de bus et la prise de single-step : ce n’est pas un simple marqueur supprimable. |
| Motorola M68000 Execution | Fin native déjà appliquée. ALU, multiplication, division et décalages sont traduits par les émetteurs IR existants. La session par corps d’instruction reste le sujet du point 1 ; ce lot ne la présente pas comme un bloc multi-instructions. |
| Motorola C68k | Les groupes arithmétiques/logiques, multiplications/divisions et décalages possèdent leurs émetteurs IR. Les accès de bus, fautes et timing ne sont pas assimilés à des calculs vides. Aucun ancien appel arithmétique supplémentaire n’a été supprimé par simple analogie. |
| ARM26 | Publication doublée retirée de MergeCycle puis de BeginInstruction. Les registres sont déjà dans le stockage natif partagé. Les cycles internes, transferts, modes privilégiés et banques sont traités selon leurs effets matériels. |
| ARM7DI intégré à AICA | Les cycles et la fin sont déjà écrits en natif. Les groupes de données et de multiplication sont traduits ; les helpers portent les accès mémoire et changements d’état privilégié. Pas de nouvelle paire import/export à supprimer sur cette fin. |
| SH-1 | Les helpers du traducteur portent les accès mémoire, waits, BIOS et accès de registres ; les groupes entiers possèdent leur émission IR. Le contrôle de bus ne doit pas être retiré comme s’il s’agissait d’une addition vide. |
| SH-2 | L’arithmétique entière est émise en IR. Charge appelle step et avance le matériel ; ce n’est pas la mise à jour pure USE_CYCLES du Z80. Les registres et le contrôle utilisent l’état partagé, sans copie intégrale semblable au 6502 dans ce service. |
| SSP1601 de SVP | Pile interne native en écriture et lecture sur les états valides, avec le même rebouclage. L’ancien helper de lecture reste seulement pour préserver l’erreur d’un contexte invalide. ShouldYield conserve le budget de la puce, la notification de programme modifié, l’arrêt coopératif et la demande du bus. |
| DSP SCU | Compilation de plusieurs instructions déjà présente. Calcul et données internes natifs ; services distincts DMA et interruption de fin. Les effets des accès de données distinguent déjà mémoire et état. |
| DSP AICA et SCSP | Programme DSP traduit en IR ; accès directs mappés et services mémoire de secours avec effets lecture/écriture distincts. Pas d’import/export complet de registres CPU à chaque addition DSP. Leur format compact d’échantillons ne doit pas être confondu avec la FPU IEEE du SH-4. |
| SH-4 | Calculs flottants ordinaires, conversions et garde des opérations vectorielles traités ci-dessous. Les exceptions et leurs effets complets restent préservés. |

Ces conclusions portent sur les mécanismes de compilation et les services examinés, pas sur une certification de chaque opcode, de chaque périphérique ou des performances. Les regroupements de tranches et plafonds restent séparés au point 1.

## SH-4 : FMAC, conversions, FIPR et FTRV compares a la reference

| Chemin | ae54dc7f9c | Avant ce complement | Correction ou constat |
|---|---|---|---|
| Entier vers flottant, simple/double | GenerateTypedFloating émettait une conversion SSE et son statut. | HasFpscrEffects conduisait au traitement protégé ; le service canonique FloatConvert subsistait par ailleurs. | Conversion désormais émise avec les opérations entières de Common : signe, bit de tête, arrondi nearest-even ou vers zéro, empaquetage IEEE et publication FPSCR. La conversion double est exacte pour l’entier signé 32 bits. Les exceptions activées conservent le chemin protégé. |
| Flottant vers entier, simple/double | Conversion native avec contrôles des limites. | Repli protégé pour les opcodes avec effets FPSCR. | Extraction native de l’exposant/mantisse, troncature et saturation selon les bornes du traitement actuel. La borne négative double conserve le cas -2147483648,5 qui devient -2147483648 après troncature. NaN et dépassements publient Invalid ; une exception activée utilise le traitement protégé. |
| FIPR/FTRV | GenerateTypedFloatingOpcode testait 0xB80 puis appelait Sh4ShilCanonical.Compile. Les fonctions Compile_fipr et Compile_ftrv émettaient déjà un CanonicalCall vers Execute_fipr/Execute_ftrv : le calcul n’était donc pas entièrement produit dans le bloc natif. | La garde générale HasFpscrEffects forçait le traitement protégé avant de pouvoir utiliser les services spécialisés déjà présents. | La garde historique est rétablie ; le cas autorisé rejoint FloatInnerProduct/FloatTransform, et les exceptions activées restent protégées. Ordre des produits/sommes, calcul intermédiaire et publication des résultats restent ceux de CalculateInnerProduct/Transform. Les effets des deux services restent larges et MayExit est vrai. |
| FSRRA | Le générateur typé possédait un chemin dédié. | Repli protégé. | Chemin sqrt puis reciprocal natif pour les entrées positives normales en simple précision ; le flag Inexact obligatoire est publié même lorsque le calcul hôte est exact. Zéros, signes négatifs, dénormalisés, non-finis et mode double restent protégés. |
| FMAC | GenerateTypedFloating autorisait le calcul fusionné seulement si Fma.IsSupported et sans rollback ; sinon il utilisait le repli. | Repli protégé systématique. | Le manque est confirmé : IrOp ne contient aucune multiplication-addition fusionnée. FloatMultiply suivi de FloatAdd produit deux arrondis et ne remplace pas FMAC. Le helper FloatFusedMultiplyAdd existant ne constitue pas un remplacement complet avec FPSCR et les exceptions. FMAC reste donc ouvert. |

Sources historiques : `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.XbyakBaseCompiler.cs`, méthode GenerateTypedFloating ; `Sh4.X64.Recompiler.cs`, GenerateTypedFloatingOpcode ; `Sh4.ShilCanonical.cs`, Compile_fipr/Compile_ftrv et Execute_fipr/Execute_ftrv, au commit ae54dc7f9c. Sources courantes : `Sh4.Interpreter.Fpu.cs`, `Sh4.Compilation.Floating.Status.cs`, `Sh4.Compilation.Floating.Special.cs`, `Sh4.Compilation.Floating.Conversions.cs`, `Sh4.Dynarec.Floating.Native.cs` et `Common/Dynarec/Enums/Dynarec.Enums.cs`.

### FMAC : evolution generique necessaire pour retrouver la voie FMA materielle

Pour restaurer cette voie matérielle dans le moteur partagé, il faut une opération IR fusionnée à trois opérandes, sa validation et son émission dans les backends concernés, avec sélection selon les capacités de l’hôte. La puce garderait ses gardes FPSCR, ses contraintes de rollback et son traitement exceptionnel. Cela dépasse la seule correction des déclarations d’effets et n’a pas été ajouté silencieusement à Common.

Une émulation entière du calcul fusionné pourrait aussi être traduite en IR ; elle ne rétablit pas l’instruction FMA matérielle de l’ancien chemin et ne doit pas être présentée comme une amélioration équivalente sans mesure. Les conversions ci-dessus, elles, utilisent directement les opérations déjà disponibles : aucune extension de Common n’a été nécessaire pour les rétablir.

## Compilation : conversion explicite de la largeur flottante

Fichier : `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Dynarec.Floating.Native.cs`.

### Code remplacé
~~~csharp
uint bytes = wide ? sizeof(ulong) : sizeof(uint);
~~~

### Nouveau code
~~~csharp
uint bytes = checked((uint)(wide ? sizeof(ulong) : sizeof(uint)));
~~~

## Compilation : utiliser le contrat Get existant de ServiceSet

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Compilation/Dynarec.Optimizations.cs`.

### Code remplacé
~~~csharp
effects = services[service].Effects;
~~~

### Nouveau code
~~~csharp
effects = services.Get(service).Effects;
~~~

## FMA - operation IR ternaire

Fichier : src/RetroMediaLab.Chips/Common/Dynarec/Enums/Dynarec.Enums.cs

### Code remplace
~~~csharp
Service, BudgetGuard, ChargeCycles, Guard
~~~

### Nouveau code
~~~csharp
Service, BudgetGuard, ChargeCycles, Guard,
        // A * B + C with one rounding in the active floating environment.
        FloatMultiplyAdd
~~~

## FMA - capacite materielle de l hote

Fichier : src/RetroMediaLab.Chips/Common/Dynarec/Contracts/Dynarec.Execution.Contracts.cs

### Code remplace
~~~csharp
    internal static INativeBackend CreateBackend()
~~~

### Nouveau code
~~~csharp
    internal static bool SupportsFusedMultiplyAdd => HostTarget.Current.Architecture switch
    {
        HostArchitecture.X86 or HostArchitecture.X64
            => System.Runtime.Intrinsics.X86.Fma.IsSupported,
        HostArchitecture.Arm64 => System.Runtime.Intrinsics.Arm.AdvSimd.Arm64.IsSupported,
        _ => false
    };

    internal static INativeBackend CreateBackend()
~~~

## FMA - verification des trois operandes

Fichier : src/RetroMediaLab.Chips/Common/Dynarec/Compilation/Dynarec.Compiler.cs

### Code remplace
~~~csharp
                        case IrOp.FloatSqrt:
~~~

### Nouveau code
~~~csharp
                        case IrOp.FloatMultiplyAdd:
                            Require(!r.IsNone && !a.IsNone && !b.IsNone && !c.IsNone &&
                                Floating(r.Type) && r.Type == a.Type &&
                                r.Type == b.Type && r.Type == c.Type);
                            break;
                        case IrOp.FloatSqrt:
~~~

## FMA - constantes VEX

Fichier : src/RetroMediaLab.Chips/Common/Dynarec/Constants/Dynarec.Intel.Constants.cs

### Code remplace
~~~csharp
        internal const int LowRegisterMask = 7;
~~~

### Nouveau code
~~~csharp
        internal const byte Vex3 = 0xC4;
        internal const byte VexMap0F38 = 2;
        internal const byte VexNoIndex = 0x40;
        internal const byte VexScalar66 = 1;
        internal const byte VexWide = 0x80;
        internal const byte FusedMultiplyAdd213 = 0xA9;
        internal const int VexRegisterMask = 15;
        internal const int VexSourceShift = 3;
        internal const int VexDestinationShift = 7;
        internal const int VexBaseShift = 5;
        internal const int LowRegisterMask = 7;
~~~

## FMA - emission VFMADD213SS et SD

Fichier : src/RetroMediaLab.Chips/Common/Dynarec/Compilation/Dynarec.Intel.cs

### Code remplace
~~~csharp
        internal void SseArithmetic(IrOp operation, DataType type, int destination, int source)
~~~

### Nouveau code
~~~csharp
        private void FmaPrefix(DataType type, int destination, int multiplier, int operand)
        {
            if (!System.Runtime.Intrinsics.X86.Fma.IsSupported)
                throw Errors.Create(ErrorCode.Target);
            if (type is not (DataType.F32 or DataType.F64))
                throw Errors.Create(ErrorCode.Code);
            Register(destination); Register(multiplier); Register(operand);
            Code.Byte(IntelEncoding.Vex3);
            Code.Byte((byte)(((destination < IntelEncoding.ExtendedRegister ? 1 : 0)
                    << IntelEncoding.VexDestinationShift) |
                IntelEncoding.VexNoIndex |
                ((operand < IntelEncoding.ExtendedRegister ? 1 : 0)
                    << IntelEncoding.VexBaseShift) | IntelEncoding.VexMap0F38));
            Code.Byte((byte)((type == DataType.F64 ? IntelEncoding.VexWide : 0) |
                ((~multiplier & IntelEncoding.VexRegisterMask) << IntelEncoding.VexSourceShift) |
                IntelEncoding.VexScalar66));
            Code.Byte(IntelEncoding.FusedMultiplyAdd213);
        }

        internal void FusedMultiplyAdd(DataType type, int destination, int multiplier, int addend)
        {
            FmaPrefix(type, destination, multiplier, addend);
            Code.Byte((byte)(IntelEncoding.ModRegister |
                (Low(destination) << IntelEncoding.RegFieldShift) | Low(addend)));
        }

        internal void FusedMultiplyAddMemory(DataType type, int destination,
            int multiplier, int address, int displacement)
        {
            FmaPrefix(type, destination, multiplier, address);
            MemoryOperand(destination, address, displacement);
        }

        internal void SseArithmetic(IrOp operation, DataType type, int destination, int source)
~~~

## FMA - espace temporaire X64

Fichier : src/RetroMediaLab.Chips/Common/Dynarec/X64/Services/Compilation/Dynarec.X64.cs

### Code remplace
~~~csharp
        internal X64FloatingEmitter(IrRegion region, HostLayout layout, X64ValueEmitter values)
~~~

### Nouveau code
~~~csharp
        private readonly int _copyScratchOffset;

        internal X64FloatingEmitter(IrRegion region, HostLayout layout, X64ValueEmitter values, int copyScratchOffset)
~~~

## FMA - initialisation X64

Fichier : src/RetroMediaLab.Chips/Common/Dynarec/X64/Services/Compilation/Dynarec.X64.cs

### Code remplace
~~~csharp
                (1UL << IntelEncoding.SecondVectorScratch))) != 0)
                throw Errors.Create(ErrorCode.Layout);
            _region = region; _layout = layout; _values = values; _assembler = values.Assembler;
~~~

### Nouveau code
~~~csharp
                (1UL << IntelEncoding.SecondVectorScratch))) != 0)
                throw Errors.Create(ErrorCode.Layout);
            _region = region; _layout = layout; _values = values; _assembler = values.Assembler;
            _copyScratchOffset = copyScratchOffset;
~~~

## FMA - raccordement X64

Fichier : src/RetroMediaLab.Chips/Common/Dynarec/X64/Services/Compilation/Dynarec.X64.cs

### Code remplace
~~~csharp
new X64FloatingEmitter(region, layout, values)
~~~

### Nouveau code
~~~csharp
new X64FloatingEmitter(region, layout, values, preservation.CopyScratchOffset)
~~~

## FMA - trois sources et spills X64

Fichier : src/RetroMediaLab.Chips/Common/Dynarec/X64/Services/Compilation/Dynarec.X64.cs

### Code remplace
~~~csharp
                case IrOp.FloatSqrt:
~~~

### Nouveau code
~~~csharp
                case IrOp.FloatMultiplyAdd:
                {
                    bool memoryAddend = _values.IsConstant(instruction.C, out _, out _) ||
                        _values.Allocation[instruction.C].IsSpilled;
                    int addend = memoryAddend ? IntelEncoding.SecondVectorScratch
                        : _values.Allocation[instruction.C].Register;
                    if (memoryAddend)
                    {
                        Read(instruction.C, addend);
                        _assembler.SseMemory(result.Type, false, addend,
                            _layout.Spills, _copyScratchOffset);
                    }
                    int first = Read(instruction.A, IntelEncoding.VectorScratch);
                    if (first != IntelEncoding.VectorScratch)
                        _assembler.SseMove(result.Type, IntelEncoding.VectorScratch, first);
                    int multiplier = Read(instruction.B, IntelEncoding.SecondVectorScratch);
                    if (memoryAddend)
                        _assembler.FusedMultiplyAddMemory(result.Type, IntelEncoding.VectorScratch,
                            multiplier, _layout.Spills, _copyScratchOffset);
                    else
                        _assembler.FusedMultiplyAdd(result.Type, IntelEncoding.VectorScratch,
                            multiplier, addend);
                    Write(result, IntelEncoding.VectorScratch);
                    return true;
                }
                case IrOp.FloatSqrt:
~~~

## FMA - espace temporaire X86

Fichier : src/RetroMediaLab.Chips/Common/Dynarec/X86/Services/Compilation/Dynarec.X86.cs

### Code remplace
~~~csharp
        internal X86FloatingEmitter(IrRegion region, HostLayout layout, X86ValueEmitter values)
~~~

### Nouveau code
~~~csharp
        private readonly int _copyScratchOffset;

        internal X86FloatingEmitter(IrRegion region, HostLayout layout, X86ValueEmitter values, int copyScratchOffset)
~~~

## FMA - initialisation X86

Fichier : src/RetroMediaLab.Chips/Common/Dynarec/X86/Services/Compilation/Dynarec.X86.cs

### Code remplace
~~~csharp
                (1UL << IntelEncoding.SecondVectorScratch))) != 0)
                throw Errors.Create(ErrorCode.Layout);
            _region = region; _layout = layout; _values = values; _assembler = values.Assembler;
~~~

### Nouveau code
~~~csharp
                (1UL << IntelEncoding.SecondVectorScratch))) != 0)
                throw Errors.Create(ErrorCode.Layout);
            _region = region; _layout = layout; _values = values; _assembler = values.Assembler;
            _copyScratchOffset = copyScratchOffset;
~~~

## FMA - raccordement X86

Fichier : src/RetroMediaLab.Chips/Common/Dynarec/X86/Services/Compilation/Dynarec.X86.cs

### Code remplace
~~~csharp
new X86FloatingEmitter(region, layout, values)
~~~

### Nouveau code
~~~csharp
new X86FloatingEmitter(region, layout, values, preservation.CopyScratchOffset)
~~~

## FMA - trois sources et spills X86

Fichier : src/RetroMediaLab.Chips/Common/Dynarec/X86/Services/Compilation/Dynarec.X86.cs

### Code remplace
~~~csharp
                case IrOp.FloatSqrt:
~~~

### Nouveau code
~~~csharp
                case IrOp.FloatMultiplyAdd:
                {
                    bool memoryAddend = _values.IsConstant(instruction.C, out _, out _) ||
                        _values.Allocation[instruction.C].IsSpilled;
                    int addend = memoryAddend ? IntelEncoding.SecondVectorScratch
                        : _values.Allocation[instruction.C].Register;
                    if (memoryAddend)
                    {
                        Read(instruction.C, addend);
                        _assembler.SseMemory(result.Type, false, addend,
                            _layout.Spills, _copyScratchOffset);
                    }
                    int first = Read(instruction.A, IntelEncoding.VectorScratch);
                    if (first != IntelEncoding.VectorScratch)
                        _assembler.SseMove(result.Type, IntelEncoding.VectorScratch, first);
                    int multiplier = Read(instruction.B, IntelEncoding.SecondVectorScratch);
                    if (memoryAddend)
                        _assembler.FusedMultiplyAddMemory(result.Type, IntelEncoding.VectorScratch,
                            multiplier, _layout.Spills, _copyScratchOffset);
                    else
                        _assembler.FusedMultiplyAdd(result.Type, IntelEncoding.VectorScratch,
                            multiplier, addend);
                    Write(result, IntelEncoding.VectorScratch);
                    return true;
                }
                case IrOp.FloatSqrt:
~~~

## FMA - constantes ARM64

Fichier : src/RetroMediaLab.Chips/Common/Dynarec/Constants/Dynarec.Arm64.Constants.cs

### Code remplace
~~~csharp
        internal const int RegisterMask = 31;
~~~

### Nouveau code
~~~csharp
        internal const uint FloatMultiplyAdd32 = 0x1F000000;
        internal const int AddendRegisterShift = 10;
        internal const int FmaBorrowedVector = 2;
        internal const int RegisterMask = 31;
~~~

## FMA - instruction FMADD ARM64

Fichier : src/RetroMediaLab.Chips/Common/Dynarec/Arm64/Services/Compilation/Dynarec.Arm64.cs

### Code remplace
~~~csharp
        internal void FloatingArithmetic(IrOp operation, DataType type, int destination, int left, int right)
~~~

### Nouveau code
~~~csharp
        internal void FusedMultiplyAdd(DataType type, int destination, int first, int second, int addend)
        {
            if (type is not (DataType.F32 or DataType.F64))
                throw Errors.Create(ErrorCode.Code);
            uint opcode = ArmEncoding.FloatMultiplyAdd32;
            if (type == DataType.F64) opcode |= ArmEncoding.ScalarDoubleBit;
            Code.UInt32(opcode |
                ((uint)Register(second) << ArmEncoding.SecondRegisterShift) |
                ((uint)Register(addend) << ArmEncoding.AddendRegisterShift) |
                ((uint)Register(first) << ArmEncoding.RegisterShift) |
                (uint)Register(destination));
        }

        internal void FloatingArithmetic(IrOp operation, DataType type, int destination, int left, int right)
~~~

## FMA - espace temporaire ARM64

Fichier : src/RetroMediaLab.Chips/Common/Dynarec/Arm64/Services/Compilation/Dynarec.Arm64.cs

### Code remplace
~~~csharp
        internal ArmFloatingEmitter(IrRegion region, HostLayout layout, ArmValueEmitter values)
~~~

### Nouveau code
~~~csharp
        private readonly int _copyScratchOffset;

        internal ArmFloatingEmitter(IrRegion region, HostLayout layout, ArmValueEmitter values, int copyScratchOffset)
~~~

## FMA - initialisation ARM64

Fichier : src/RetroMediaLab.Chips/Common/Dynarec/Arm64/Services/Compilation/Dynarec.Arm64.cs

### Code remplace
~~~csharp
            if ((values.Allocation.UsedVector & Limits.VectorScratchMask) != 0) throw Errors.Create(ErrorCode.Layout);
            _region = region; _layout = layout; _values = values; _assembler = values.Assembler;
~~~

### Nouveau code
~~~csharp
            if ((values.Allocation.UsedVector & Limits.VectorScratchMask) != 0) throw Errors.Create(ErrorCode.Layout);
            _region = region; _layout = layout; _values = values; _assembler = values.Assembler;
            _copyScratchOffset = copyScratchOffset;
~~~

## FMA - raccordement ARM64

Fichier : src/RetroMediaLab.Chips/Common/Dynarec/Arm64/Services/Compilation/Dynarec.Arm64.cs

### Code remplace
~~~csharp
new ArmFloatingEmitter(region, layout, values)
~~~

### Nouveau code
~~~csharp
new ArmFloatingEmitter(region, layout, values, preservation.CopyScratchOffset)
~~~

## FMA - trois sources et spills ARM64

Fichier : src/RetroMediaLab.Chips/Common/Dynarec/Arm64/Services/Compilation/Dynarec.Arm64.cs

### Code remplace
~~~csharp
                case IrOp.FloatAdd: case IrOp.FloatSubtract: case IrOp.FloatMultiply: case IrOp.FloatDivide:
~~~

### Nouveau code
~~~csharp
                case IrOp.FloatMultiplyAdd:
                {
                    if (location.IsSpilled)
                        _assembler.VectorMemory(DataType.V128, false, ArmEncoding.FmaBorrowedVector,
                            _layout.Spills, _copyScratchOffset);
                    int first = Read(instruction.A, 0);
                    if (first != 0) _assembler.VectorMove(result.Type, 0, first);
                    int second = Read(instruction.B, 1);
                    if (second != 1) _assembler.VectorMove(result.Type, 1, second);
                    int addend = Read(instruction.C,
                        location.IsSpilled ? ArmEncoding.FmaBorrowedVector : target);
                    _assembler.FusedMultiplyAdd(result.Type, target, 0, 1, addend);
                    if (location.IsSpilled)
                        _assembler.VectorMemory(DataType.V128, true, ArmEncoding.FmaBorrowedVector,
                            _layout.Spills, _copyScratchOffset);
                    Write(result, target);
                    return true;
                }
                case IrOp.FloatAdd: case IrOp.FloatSubtract: case IrOp.FloatMultiply: case IrOp.FloatDivide:
~~~

## FMAC - identite du mode rollback

Fichier : src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Constants/Sh4.Compilation.Constants.cs

### Code remplace
~~~csharp
    internal const ulong MmuMode = 1UL << 32;
~~~

### Nouveau code
~~~csharp
    internal const ulong MmuMode = 1UL << 32;
    internal const ulong RollbackMode = 1UL << 33;
    internal const ulong ConfigurationModeMask = MmuMode | RollbackMode;
~~~

## FMAC - revision du frontend

Fichier : src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Constants/Sh4.Compilation.Constants.cs

### Code remplace
~~~csharp
FrontendRevision = 5, StateRevision = 3, HelperRevision = 5
~~~

### Nouveau code
~~~csharp
FrontendRevision = 6, StateRevision = 3, HelperRevision = 5
~~~

## FMAC - cle distincte avec rollback

Fichier : src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Dynarec.State.cs

### Code remplace
~~~csharp
        if (_driver.Mmu.Enabled) mode |= Sh4CompilationConstants.MmuMode;
~~~

### Nouveau code
~~~csharp
        if (_driver.Mmu.Enabled) mode |= Sh4CompilationConstants.MmuMode;
        if (_driver.AddressSpace.Configuration.RollbackEnabled)
            mode |= Sh4CompilationConstants.RollbackMode;
~~~

## FMAC - conservation du mode aux sorties

Fichier : src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Compilation.Control.cs

### Code remplace
~~~csharp
Constant(Sh4CompilationConstants.MmuMode)
~~~

### Nouveau code
~~~csharp
Constant(Sh4CompilationConstants.ConfigurationModeMask)
~~~

## FMAC - selection IR fusionnee

Fichier : src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Compilation.Floating.Status.cs

### Code remplace
~~~csharp
            shop_fmul => Dynarec.IrOp.FloatMultiply,
~~~

### Nouveau code
~~~csharp
            shop_fmul => Dynarec.IrOp.FloatMultiply,
            shop_fmac => Dynarec.IrOp.FloatMultiplyAdd,
~~~

## FMAC - ordre des trois operandes

Fichier : src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Compilation.Floating.Status.cs

### Code remplace
~~~csharp
        Dynarec.Value result = _b.Emit(operation, type, first, second);
~~~

### Nouveau code
~~~csharp
        // SHIL FMAC stores the accumulator in Source1, and its factors in Source2/3.
        Dynarec.Value result = operation == Dynarec.IrOp.FloatMultiplyAdd
            ? _b.Emit(operation, type, second, NativeFloatingOperand(op.Source3, wide), first)
            : _b.Emit(operation, type, first, second);
~~~

## FMAC - capacite hote rollback et operandes exceptionnels

Fichier : src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Compilation.Floating.Status.cs

### Code remplace
~~~csharp
        if (TryEmitNativeConversion(op)) return true;
~~~

### Nouveau code
~~~csharp
        if (TryEmitNativeConversion(op)) return true;
        if (op.Operation == shop_fmac)
        {
            if (op.DoublePrecision || !Dynarec.SupportsFusedMultiplyAdd ||
                (_key.Mode & Sh4CompilationConstants.RollbackMode) != 0)
            {
                EmitProtectedFloating(op);
                return true;
            }
            Dynarec.Value ordinary = Binary(Dynarec.IrOp.And,
                OrdinaryFloatingOperand(op.Source1, false, true),
                Binary(Dynarec.IrOp.And,
                    OrdinaryFloatingOperand(op.Source2, false, true),
                    OrdinaryFloatingOperand(op.Source3, false, true)));
            BeginIf(ordinary);
            EmitNativeFloating(op);
            EndIf();
            BeginIf(Zero(ordinary));
            EmitProtectedFloating(op);
            EndIf();
            return true;
        }
~~~

## Bilan du lot FMA applique

- [x] Ajouter la FMA generique a Common.
  - [x] Modifier Enums/Dynarec.Enums.cs, Contracts/Dynarec.Execution.Contracts.cs et Compilation/Dynarec.Compiler.cs : FloatMultiplyAdd(A, B, C) calcule A * B + C avec un seul arrondi ; verifier trois operandes F32/F64 de meme type et exposer la capacite hote.
  - [x] Modifier Compilation/Dynarec.Intel.cs, Constants/Dynarec.Intel.Constants.cs et X64/X86/Services/Compilation/Dynarec.X64.cs et Dynarec.X86.cs : emission VFMADD213SS/SD et traitement des constantes/spills dans l espace temporaire existant.
  - [x] Modifier Arm64/Services/Compilation/Dynarec.Arm64.cs et Constants/Dynarec.Arm64.Constants.cs : FMADD F32/F64 et preservation des valeurs allouees lorsque trois sources doivent etre rechargees.
- [x] Raccorder le SH-4.
  - [x] Modifier Sh4.Compilation.Floating.Status.cs : les facteurs SHIL Source2/Source3 et l accumulateur Source1 alimentent la FMA ; les nombres non ordinaires conservent le traitement protege.
  - [x] Modifier Sh4.Compilation.Constants.cs, Sh4.Dynarec.State.cs et Sh4.Compilation.Control.cs : conserver le choix rollback dans la cle des blocs et leurs sorties ; le mode rollback utilise le traitement protege historique.
- [x] Compiler le lot cible.
  - [x] Recreer src/RetroMediaLab.Chips/bin/Debug/net10.0/retromedialab.chips.dll avec dotnet build src/RetroMediaLab.Chips/RetroMediaLab.Chips.csproj --configuration Debug --no-restore --nologo -v:minimal : 0 erreur, 0 avertissement, 8,66 s.

La mention anterieure de FMA absente de Common est desormais resolue par cet ajout autorise. Le service FloatCommit32 deja documente conserve ses effets larges : il peut reprendre le traitement protege, publier FPSCR ou lever une exception SH-4. Le manque de support FMA sur un hote ne provoque aucune decomposition multiplication puis addition.

La compilation couvre les sources des trois backends ; elle ne valide pas leur execution native ni leurs performances. Aucun test fonctionnel ni benchmark effectue pour ce lot. Les limites de blocs et leur calibrage restent reportes au travail machine par machine demande.

References d encodage :
- [Intel, VFMADD213SS/SD, manuel des instructions](https://www.intel.fr/content/dam/www/public/us/en/documents/manuals/64-ia-32-architectures-software-developer-vol-2c-manual.pdf).
- [Arm, FMADD scalaire](https://support.arm.com/documentation/111181/2025-09_ASL1/SIMD-FP-Instructions/FMADD--Floating-point-fused-multiply-add--scalar--).
