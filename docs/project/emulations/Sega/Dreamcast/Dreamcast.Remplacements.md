# Dreamcast — nouveaux remplacements

Statut de ce lot : remplacements appliqués aux sources sur demande utilisateur. Le contrôle statique des raccordements et `git diff --check` sont effectués ; compilation, comportement et performances ne sont pas encore validés. Les validations de l'ancien `Dreamcast.Corrections.md` ne valident pas ce nouveau code. Les codes ci-dessous restent conservés avec leurs corrections jusqu'au commit.

Premier build de la campagne Optimisation 1 : erreur CS1513 dans `Dynarec.Execution.cs`. Le remplacement automatique de l'acquisition des handles a été appliqué à `ExecutionReferences.Acquire()` au lieu de `RunCore()`, supprimant les définitions intermédiaires. Correction d'intégration : rétablir la structure, le constructeur et les entrées `Run`, puis appliquer la rétention uniquement dans `RunCore`. Les méthodes après `Invoke`, les modifications GuestCounter déjà présentes et les autres changements du worktree sont conservés.

Après cette réparation, le build Debug du banc Dreamcast et de ses dépendances réussit : 0 erreur ; avertissement NU1900 lié à l'impossibilité d'obtenir les données de vulnérabilité NuGet. Les FPS de la nouvelle campagne sont publiés dans la ligne `Optimisation 1`, sans remplacer `Blocs 16`. Le passage Debug interpréteur est lancé avec le protocole existant de chauffe 10 s et mesure 30 s.

Le premier passage dynarec échoue dans `ControlFlow.VerifyOperations()`. Cause relevée dans `CheckCapturedBlock()` ARM7 : le snapshot de succès de `LoadMemory` portait `EffectCommitted=false`, alors que le contrat IR exige une sortie avant effet non engagée et une sortie après effet engagée. La source et le code ci-dessous utilisent maintenant `Snapshot(true)` pour `high`. Le vérificateur Common reste inchangé. Le diagnostic temporaire du banc est retiré après identification.

Échec suivant au rendez-vous audio ARM7 : la demande reçue était `4AD8/A00000602/13/0/0`, alors que l'état courant fournissait `4AD8/1/13/0/0` (PC/mode/variante/vue/continuation). Le mode demandé encodait une instruction terminée au lieu d'une entrée exécutable. Le chemin `audioBoundary` publie maintenant le prochain PC et `Point.Execute` avant `AdvanceSample`; la sortie explicite vers le propriétaire rétablit `Point.Complete`. Cela maintient le contrat de fin d'instruction sans demander au runtime de compiler cette fin comme une nouvelle instruction. Cette correction reste côté frontend ARM7.

Le périmètre comprend les raccordements de la board, le scheduler et les échanges mémoire ; les parcours interpréteur et dynarec SH‑4 ; les parcours ARM7DI ; le DSP et la synthèse AICA. Les remplacements restent dans ce document commun, séparé des anciens essais. Les paragraphes d'analyse ne tiennent pas lieu de code de remplacement.

Les sujets discutés à couvrir sont le découpage des échéances et callbacks, le calcul et la conservation des résultats audio, les accès partagés et DMA, les contrôles par instruction remplacés par des contrôles de blocs, la cohérence du code modifié, les chemins natifs SH‑4 et les tables précalculées des unités concernées. Le MMU a été écarté du problème mesuré et reste hors de ce lot. La sortie PCM ne présente pas d'attente de consommation dans le trajet vérifié ; aucune correction d'une telle attente n'est donc proposée. La série seule n'est pas considérée comme preuve d'un défaut.

## AICA — timers : conserver le chemin effectivement utilisé

`TimeStep()` appelle trois fois `StepOneSample()`. Le `StepTimer(uint samples)` en boucle n'a aucun appelant dans AICA. Le remplacer par une formule ne retire donc aucun travail du passage actuel. Les méthodes proposées `AdvanceTimerState()` et `SamplesUntilInterruptChange()` n'étaient pas raccordées à un chemin supprimant une répétition démontrée : elles sont retirées du lot. Aucun nouveau calcul de prochaine échéance ni aucune division n'est ajouté par échantillon. Le calcul actuel des timers, leurs registres et leurs interruptions restent inchangés.
## SH‑4 — remplacer le callback FSCA par la lecture native de la table existante

La table complète existe déjà dans `Sh4.Rom.cs` : `SineTable` contient 65 536 paires, est épinglée et possède `NativeAddress`. Aucune deuxième table et aucun recalcul trigonométrique ne sont nécessaires. Le remplacement ci-dessous conserve exactement ses bits. Il supprime le callback du parcours normal de FSCA ; il ne prétend pas résoudre seul la chute globale des FPS.

### Constants/Sh4.Compilation.Constants.cs

Ajouter ces constantes dans `Sh4CompilationConstants` :

~~~csharp
    internal const ulong FscaSpace = 6;
    internal const int FscaAddressBits = 19;
    internal const int FscaTableBytes = 0x10000 * sizeof(ulong);
~~~

Remplacer entièrement l'énumération `Helper` par celle-ci. Le membre inutilisé `FloatSineCosine` disparaît ; la liste de services doit conserver exactement cet ordre, car `ServiceSet` impose `definition.Id == index`.

~~~csharp
    internal enum Helper
    {
        Read8, Read16, Read32, Read64,
        Write8, Write16, Write32, Write64,
        SyncSr, SyncFpscr, Prefetch, Illegal,
        Debug1, Debug3, FloatProtected, FloatConvert, FloatInnerProduct,
        FloatTransform, FloatFusedMultiplyAdd, RaiseException,
        UpdateInterrupts, Fallback, InvalidateCode,
        CodeRead8, CodeRead16, CodeRead32, CodeRead64,
        FloatCommit32, FloatCommit64, SynchronizeTime, ReadFsca64
    }
~~~

Remplacer la ligne de révisions par :

~~~csharp
    internal const ulong FrontendRevision = 9, StateRevision = 3, HelperRevision = 7;
~~~

### Services/Dynarec/Sh4.Dynarec.Frontend.cs — vue de la table et durée de vie

Ajouter le champ suivant dans `Sh4PortableFrontend` :

~~~csharp
    private NativeMemoryView? _fscaView;
~~~

Dans la liste `MemorySpaceSpec` passée à `AttachMemory`, après `ContinuationCodeSpace`, ajouter :

~~~csharp
                new(Sh4CompilationConstants.FscaSpace,
                    Sh4CompilationConstants.FscaAddressBits,
                    Sh4CompilationConstants.FscaAddressBits)
~~~

Après le retour de `AttachMemory(...)`, avant la création des services et du runtime, ajouter :

~~~csharp
            _fscaView = new NativeMemoryView(
                (nint)Sh4FscaTable.NativeAddress,
                Sh4CompilationConstants.FscaTableBytes);
            _memory!.MapRom(Sh4CompilationConstants.FscaSpace, 0, _fscaView.Memory);
~~~

Dans le `finally` de `Dispose()`, avant `Release(_storeQueueView)`, ajouter :

~~~csharp
                    Release(_fscaView);
                    _fscaView = null;
~~~

La vue est libérée après le runtime et `GuestMemory`, y compris si le constructeur échoue. Elle emprunte la table statique immuable ; elle ne libère pas son stockage. Sa géométrie place toute la table dans une vue, sans parcourir plusieurs niveaux de pages pour choisir une paire.

### Services/Dynarec/Sh4.Dynarec.Services.cs — service de lecture typé

Ajouter cette entrée à la fin de la liste de `CreateServices()`, après `SynchronizeTime`, en réutilisant `codeReadEffects`. Supprimer l'ancienne entrée `FloatSineCosine` comme indiqué plus bas, pour conserver des identifiants denses et ordonnés :

~~~csharp
            new((int)Sh4CompilationConstants.Helper.ReadFsca64,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, ulong>)&ReadFsca64Service,
                Dynarec.DataType.I64, [Dynarec.DataType.I64], codeReadEffects, true),
~~~

Ajouter la méthode suivante dans `Sh4PortableFrontend`. Ce service fournit le chemin typé exigé par `LoadMemory` ; lorsque la vue mappée est utilisée, l'exécution native ne l'appelle pas.

~~~csharp
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static ulong ReadFsca64Service(Dynarec.NativeContext* context, ulong address)
    {
        try
        {
            if ((address & (sizeof(ulong) - 1)) != 0 ||
                address > (ulong)(Sh4CompilationConstants.FscaTableBytes - sizeof(ulong)))
            {
                throw new InvalidOperationException(Sh4CompilationConstants.ParameterError);
            }

            return SineCosine((uint)(address / sizeof(ulong)));
        }
        catch (Exception error)
        {
            Dynarec.ReportFault(context, error);
            return 0;
        }
    }
~~~

`SineCosine(uint)` est la méthode existante de `Sh4.Dynarec.Floating.cs` ; elle réutilise `Sh4FscaTable.GetPair()` et assemble les deux valeurs sans modifier FPSCR ni les registres invités. Ne pas recopier une deuxième implémentation.

### Services/Dynarec/Sh4.Compilation.Floating.Special.cs — remplacer entièrement le cas shop_fsca

~~~csharp
            case shop_fsca:
            {
                Dynarec.Value phase = And(Read(op.Source1), ushort.MaxValue);
                Dynarec.Value offset = Binary(Dynarec.IrOp.ShiftLeft, phase, U(3));
                Dynarec.Value pair = ReadNativeMemory(
                    Extend(offset, false),
                    Dynarec.DataType.I64,
                    new Dynarec.MemoryAccess(
                        Sh4CompilationConstants.FscaSpace,
                        sizeof(ulong), sizeof(ulong), false, false,
                        (int)Sh4CompilationConstants.Helper.ReadFsca64));
                Write(op.Destination, Low(pair), 0);
                Write(op.Destination, High(pair), 1);
                return true;
            }
~~~

Le masque borne l'indice à 65 535 et le décalage donne une adresse alignée sur huit octets, toujours dans les 524 288 octets mappés. Le résultat est chargé une fois en natif puis partagé entre les deux registres flottants. `ReadNativeMemory()` conserve le mécanisme de reprise existant `ResumeReadWide`, qui écrit déjà les deux destinations sans rejouer la lecture.

### Supprimer l'ancien raccordement devenu inutilisé

Dans `Sh4.Dynarec.Services.cs`, supprimer l'entrée de service `Helper.FloatSineCosine` et la méthode `FloatSineCosineService()` correspondante. Conserver la fonction pure `SineCosine(uint)` utilisée par `ReadFsca64Service()`.

Dans `Sh4.Compilation.Continuation.cs`, supprimer le cas `Helper.FloatSineCosine` de `CompleteResumedOperation()` : le nouveau parcours utilise le cas `ResumeReadWide` déjà présent. L'énumération complète donnée plus haut retire ce membre et ajoute `ReadFsca64` à la fin. Ne pas conserver une valeur réservée sans définition de service. Le frontend et les services changent de révision comme indiqué plus haut, car les identifiants suivants sont renumérotés.

Les fichiers de coefficients `Sh4.Fsca.Table.cs`, la construction de `SineTable`, l'interpréteur FSCA et le Common restent inchangés.

## ARM7DI — validation aux entrées de blocs, sans suivi supplémentaire des écritures

Ce remplacement retient une solution plus simple que la file d'écritures envisagée pendant l'analyse. Le code est vérifié à chaque entrée native de la région, y compris les entrées internes. Une instruction susceptible d'écrire en RAM termine la capture ; le bloc suivant possède son propre contrôle. Le callback de fin d'échantillon rejoint déjà une entrée native après le travail DSP. Les écritures SH‑4 et DMA extérieures interviennent sur le propriétaire selon le raccordement machine ; ce remplacement ne rend pas licite une écriture concurrente non coordonnée dans la RAM ARM7.

### Constants/Arm7Di.Compilation.Constants.cs

Fichier : `src/RetroMediaLab.Chips/Audio/Yamaha/AICA/Modules/ARM/ARM7DI/Constants/Arm7Di.Compilation.Constants.cs`.

Ajouter `FetchOpcodePair` à la fin de `Helper`, après `AdvanceSample`, puis remplacer les révisions par :

~~~csharp
    internal const ulong FrontendRevision = 7, StateRevision = 1, HelperRevision = 6;
~~~

### Services/Dynarec/Arm7Di.Dynarec.Frontend.cs — remplacer Translate

~~~csharp
        public Dynarec.IrRegion Translate(
            Dynarec.TranslationLocation location,
            Dynarec.GuestMemory memory)
        {
            if (location != _cpu.GetPortableKey() ||
                location.MemoryView != 0 || location.Continuation != 0 ||
                (Arm7DiCompilationConstants.Point)
                    (location.Mode & Arm7DiCompilationConstants.PointMask) !=
                    Arm7DiCompilationConstants.Point.Execute)
            {
                throw new InvalidOperationException(Arm7DiCompilationConstants.StateError);
            }

            var opcodes = new List<uint>(Arm7DiCompilationConstants.BlockInstructions);
            for (int i = 0; i < Arm7DiCompilationConstants.BlockInstructions; i++)
            {
                uint address = unchecked((uint)location.Pc +
                    (uint)(i * Arm7DiCompilationConstants.InstructionBytes));
                if (i != 0 && _runtime!.HasEntry(
                    new(address, location.Mode, location.Variant, 0)))
                    break;

                uint opcode = _cpu.CPUReadMemoryQuick(address);
                opcodes.Add(opcode);
                uint group = (opcode >> 25) & 7;
                bool store =
                    ((opcode & 0x0C100000u) == 0x04000000u) ||
                    ((opcode & 0x0E100000u) == 0x08000000u) ||
                    ((opcode & 0x0FB00FF0u) == 0x01000090u);

                if (store || group >= 4 || ((opcode >> 12) & 15) == 15 ||
                    (opcode & 0x0F900000u) == 0x01000000u)
                    break;
            }
            return new PortableInstructionEmitter(
                location, opcodes.ToArray(), _cpu._aica.Port.RamMask).Compile();
        }
~~~

Les trois tests `store` couvrent les transferts simples vers la mémoire, les transferts multiples vers la mémoire et `SWP`. Les formes non prises en charge conservent leur traitement d'instruction indéfinie ; aucun repli interpréteur n'est ajouté. La capture coupe après l'instruction, pas au milieu de ses écritures ou de sa mise à jour des registres.

Dans la branche `Invalidated` de `ExecuteBody()`, remplacer l'invalidation courante par :

~~~csharp
                        _runtime.Invalidate(
                            Arm7DiCompilationConstants.GuestMemorySpace,
                            _cpu.PortableWord(Arm7DiCompilationConstants.FetchWord) &
                                _cpu._aica.Port.RamMask,
                            Arm7DiCompilationConstants.InstructionBytes);
~~~

Les dépendances deviennent physiques dans le compilateur ci-dessous ; cette normalisation permet de retirer aussi la région atteinte par un alias de RAM.

### Services/Dynarec/Arm7Di.Dynarec.Callbacks.cs — lecture double pour les validations

Ajouter à la fin de la liste de `CreateServices()`, après `AdvanceSample`, cette définition aux effets précis. Le membre a été ajouté à la fin de l'énumération : sa définition doit donc être également la dernière.

~~~csharp
                new((int)Arm7DiCompilationConstants.Helper.FetchOpcodePair,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, ulong>)&FetchOpcodePairService,
                    Dynarec.DataType.I64, [Dynarec.DataType.I64],
                    new Dynarec.ServiceEffects(
                        Dynarec.FieldSet.Empty, Dynarec.FieldSet.Empty,
                        Dynarec.MemoryEffects.Read, Dynarec.TimingEffects.None,
                        false, false), true),
~~~

Ajouter la méthode suivante dans `PortableFrontend` :

~~~csharp
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static ulong FetchOpcodePairService(
            Dynarec.NativeContext* context, ulong address)
        {
            try
            {
                Arm7Di cpu = Cpu(context);
                uint first = cpu.CPUReadMemoryQuick(unchecked((uint)address));
                uint second = cpu.CPUReadMemoryQuick(
                    unchecked((uint)address + sizeof(uint)));
                return first | ((ulong)second << 32);
            }
            catch (Exception error)
            {
                Dynarec.ReportFault(context, error);
                return 0;
            }
        }
~~~

Le parcours normal utilise la vue RAM contiguë déjà mappée dans `DataReadSpace`, sans appeler ce service. Une paire n'est lue en une fois que si elle ne franchit pas la fin physique de la RAM.

### Services/Dynarec/Arm7Di.Compilation.Compiler.cs — remplacer Compile et ajouter le contrôle d'entrée

Conserver `ChainNext()` ; remplacer entièrement `Compile()` et ajouter `CheckCapturedBlock()` dans la même classe `PortableInstructionEmitter` :

~~~csharp
        private void CheckCapturedBlock(uint entryAddress)
        {
            StoreWord(Arm7DiCompilationConstants.FetchWord, U(entryAddress));
            StoreWord(Arm7DiCompilationConstants.PointWord,
                U((uint)Arm7DiCompilationConstants.Point.Execute));
            StoreState(Arm7DiCompilationConstants.ModeWord * sizeof(uint),
                Constant((ulong)Arm7DiCompilationConstants.Point.Execute));

            uint first = unchecked(entryAddress - (uint)_key.Pc) /
                Arm7DiCompilationConstants.InstructionBytes;
            if (first >= (uint)_opcodes.Length)
                throw new InvalidOperationException(Arm7DiCompilationConstants.StateError);

            for (int i = (int)first; i < _opcodes.Length;)
            {
                uint address = unchecked((uint)_key.Pc + (uint)(i * sizeof(uint))) & _ramMask;
                bool pair = i + 1 < _opcodes.Length && address <= _ramMask - 7u;
                int bytes = pair ? sizeof(ulong) : sizeof(uint);
                Dynarec.Value expected = pair
                    ? Constant(_opcodes[i] | ((ulong)_opcodes[i + 1] << 32))
                    : U(_opcodes[i]);
                Dynarec.Value actual = _b.Emit(
                    Dynarec.IrOp.LoadMemory,
                    pair ? Dynarec.DataType.I64 : Dynarec.DataType.I32,
                    Constant((ulong)address),
                    immediate: (ulong)Snapshot(false),
                    high: (ulong)Snapshot(true),
                    auxiliary: _b.AddMemoryAccess(new(
                        Arm7DiCompilationConstants.DataReadSpace,
                        bytes, 1, false, false,
                        (int)(pair
                            ? Arm7DiCompilationConstants.Helper.FetchOpcodePair
                            : Arm7DiCompilationConstants.Helper.FetchOpcode))));

                int valid = _b.CreateBlock();
                int changed = _b.CreateBlock();
                _b.Branch(Binary(Dynarec.IrOp.Equal, actual, expected), valid, changed);
                _b.SelectBlock(changed);
                _b.Exit(Dynarec.ExitReason.Invalidated, Snapshot(false));
                _b.SelectBlock(valid);
                i += pair ? 2 : 1;
            }
        }

        internal Dynarec.IrRegion Compile()
        {
            CheckCapturedBlock(checked((uint)_key.Pc));
            for (int index = 0; index < _opcodes.Length; index++)
            {
                uint address = unchecked((uint)_key.Pc +
                    (uint)(index * Arm7DiCompilationConstants.InstructionBytes));
                if (index != 0)
                {
                    int body = _b.CreateBlock();
                    _b.Jump(body);
                    int entry = _b.CreateBlock();
                    _b.AddEntry(new(address, _key.Mode, _key.Variant, 0), entry);
                    _b.SelectBlock(entry);
                    CheckCapturedBlock(address);
                    _b.Jump(body);
                    _b.SelectBlock(body);
                }

                _opcode = _opcodes[index];
                _b.AddDependency(new(
                    Arm7DiCompilationConstants.GuestMemorySpace,
                    address & _ramMask,
                    Arm7DiCompilationConstants.InstructionBytes,
                    _opcode));
                StoreWord(Arm7DiCompilationConstants.FetchWord, U(address));
                StoreWord(Arm7DiCompilationConstants.PointWord,
                    U((uint)Arm7DiCompilationConstants.Point.Execute));
                StoreState(Arm7DiCompilationConstants.ModeWord * sizeof(uint),
                    Constant((ulong)Arm7DiCompilationConstants.Point.Execute));
                Register(15, U(unchecked(address + Arm7DiCompilationConstants.PcOperandAdvance)));
                Register(Arm7Register.R15_ARM_NEXT,
                    U(unchecked(address + Arm7DiCompilationConstants.InstructionBytes)));
                StoreWord(Arm7DiCompilationConstants.OpcodeWord, U(_opcode));

                _instructionExit = _b.CreateBlock();
                Charge(Arm7DiCompilationConstants.BaseCycles);
                BeginIf(Condition());
                if (!(TryEmitStatus() || TryEmitSwap() || TryEmitMultiply() ||
                      TryEmitSignedTransfer() || TryEmitSingleTransfer() ||
                      TryEmitMultipleTransfer() || TryEmitControl() || TryEmitData()))
                {
                    Call(Arm7DiCompilationConstants.Helper.Undefined, U(_opcode));
                    Complete();
                }
                EndIf();
                Complete();
                _b.SelectBlock(_instructionExit);
                _ended = false;

                if (index + 1 < _opcodes.Length && IsStraightArithmetic(_opcode))
                    continue;

                Dynarec.Value running = Binary(Dynarec.IrOp.And,
                    Binary(Dynarec.IrOp.LessSigned,
                        U(0), Register(Arm7Register.CYCL_CNT)),
                    Equal(Register(Arm7Register.INTR_PEND), 0));
                int continueBlock = _b.CreateBlock(), stop = _b.CreateBlock();
                _b.Branch(running, continueBlock, stop);
                _b.SelectBlock(stop);
                int audioBoundary = _b.CreateBlock(), returnToOwner = _b.CreateBlock();
                _b.Branch(Binary(Dynarec.IrOp.LessSigned,
                    U(0), Register(Arm7Register.CYCL_CNT)),
                    returnToOwner, audioBoundary);
                _b.SelectBlock(audioBoundary);
                StoreWord(Arm7DiCompilationConstants.FetchWord, Register(Arm7Register.R15_ARM_NEXT));
                StoreWord(Arm7DiCompilationConstants.PointWord,
                    U((uint)Arm7DiCompilationConstants.Point.Execute));
                StoreState(Arm7DiCompilationConstants.ModeWord * sizeof(uint),
                    Constant((ulong)Arm7DiCompilationConstants.Point.Execute));
                Dynarec.Value nextSample = CallValue(
                    Arm7DiCompilationConstants.Helper.AdvanceSample);
                int chain = _b.CreateBlock();
                _b.Branch(Binary(Dynarec.IrOp.And, nextSample,
                    Equal(Register(Arm7Register.INTR_PEND), 0)), chain, returnToOwner);
                _b.SelectBlock(chain);
                ChainNext();
                _b.SelectBlock(returnToOwner);
                StoreWord(Arm7DiCompilationConstants.PointWord,
                    U((uint)Arm7DiCompilationConstants.Point.Complete));
                StoreState(Arm7DiCompilationConstants.ModeWord * sizeof(uint),
                    Constant((ulong)Arm7DiCompilationConstants.Point.Complete |
                        ((ulong)_opcode << Arm7DiCompilationConstants.PointBits)));
                _b.Exit(Dynarec.ExitReason.Stop, Snapshot(true));
                _b.SelectBlock(continueBlock);
                if (index + 1 < _opcodes.Length)
                {
                    int sequential = _b.CreateBlock(), branch = _b.CreateBlock();
                    _b.Branch(Equal(Register(Arm7Register.R15_ARM_NEXT),
                        unchecked(address + Arm7DiCompilationConstants.InstructionBytes)),
                        sequential, branch);
                    _b.SelectBlock(branch);
                    ChainNext();
                    _b.SelectBlock(sequential);
                }
                else ChainNext();
            }
            return _b.Finish(_entry);
        }

        private static bool IsStraightArithmetic(uint opcode)
        {
            if ((opcode >> 28) == 15 || (opcode & 0x0C000000u) != 0 ||
                (opcode & 0x0F900000u) == 0x01000000u)
                return false;

            bool immediate = (opcode & (1u << 25)) != 0;
            if (!immediate && (opcode & 0x90u) == 0x90u)
            {
                uint form = opcode & 0x0F8000F0u;
                bool extended = form == 0x00800090u;
                if (!extended && form != 0x00000090u)
                    return false;
                if (((opcode >> 16) & 15u) == 15u)
                    return false;
                return !extended || ((opcode >> 12) & 15u) != 15u;
            }

            uint operation = (opcode >> 21) & 15u;
            bool test = operation is >= 8 and <= 11;
            if (test && (opcode & (1u << 20)) == 0)
                return false;
            return ((opcode >> 12) & 15u) != 15u;
        }
~~~

Le parcours séquentiel saute directement au corps de l'instruction suivante, sans répéter la validation d'entrée. Une entrée interne atteinte depuis le dispatch valide uniquement les instructions restantes à partir de cette entrée, pas le préfixe qui ne sera pas exécuté. Les écritures terminent la région après leurs effets ; les modifications par DSP durant le callback audio sont suivies d'un chaînage qui repasse également par une entrée validée.

Supprimer les anciens `LoadMemory` de relecture et comparaisons placés dans chaque corps d'instruction : ils sont remplacés par `CheckCapturedBlock()`. Ne pas ajouter de file d'écritures ni de suivi de sources audio.

`IsStraightArithmetic()` est évalué à la compilation uniquement. Dans un bloc de seize instructions droites pures, les quinze premiers groupes de contrôles cycles/interruption/prochain-PC ne sont plus émis. Le débit de cycles reste calculé pour chaque opération ; aucune instruction n'est rejouée ni exécutée en interpréteur. Les transferts mémoire, changements de statut, instructions indéfinies et changements de PC conservent leur frontière de contrôle.

**Choix temporel explicite :** les opérations arithmétiques sans accès matériel peuvent finir leur bloc avant le traitement de l'échéance audio. Le retard éventuel est borné par la portion droite du bloc ; il reste dans `CYCL_CNT`, puis est repris par `AdvanceNativeSample()`. Ce regroupement retrouve le principe de contrôle par bloc de l'ancien backend ; il ne revendique pas une interruption à l'instruction exacte. Pour seize opérations ALU de six cycles, le contrôle passe de seize occurrences à une, avec au plus quinze opérations supplémentaires après le franchissement de l'échéance. Les instructions dont le coût varie gardent leur débit effectif, pas un coût remplacé par six. Le regroupement ne supprime pas le calcul audio et ne change pas sa fréquence moyenne.

## ARM7DI — remplacer les effets indifférenciés des services

### Services/Dynarec/Arm7Di.Compilation.Builder.cs

Ajouter cette méthode dans `PortableInstructionEmitter`, pour utiliser les identifiants réels de champs de l'IR. Les indices ne sont pas assimilés arbitrairement aux numéros de mots, car Mode et Variant occupent chacun 64 bits.

~~~csharp
        internal static Dynarec.FieldSet ServiceFields(IEnumerable<int> words)
            => new(false, words.Select(word => Field(
                word * sizeof(uint),
                word is Arm7DiCompilationConstants.ModeWord or
                    Arm7DiCompilationConstants.VariantWord
                    ? Dynarec.DataType.I64 : Dynarec.DataType.I32))
                .Distinct().ToArray());
~~~

### Services/Dynarec/Arm7Di.Dynarec.Callbacks.cs — remplacer CreateServices entièrement

~~~csharp
        private static Dynarec.ServiceSet CreateServices()
        {
            int[] keyReads = [
                Arm7DiCompilationConstants.PointWord,
                Arm7DiCompilationConstants.OpcodeWord,
                Arm7DiCompilationConstants.FetchWord];
            int[] keyWrites = [
                Arm7DiCompilationConstants.ModeWord,
                Arm7DiCompilationConstants.VariantWord];
            int[] modeWords = Enumerable.Range(8, 13)
                .Where(word => word != 15)
                .Concat(Enumerable.Range(26, 20))
                .Append((int)Arm7Register.INTR_PEND).ToArray();

            static Dynarec.FieldSet Fields(IEnumerable<int> words)
                => PortableInstructionEmitter.ServiceFields(words);
            static Dynarec.ServiceEffects Effects(
                IEnumerable<int> reads, IEnumerable<int> writes,
                Dynarec.MemoryEffects memory)
                => new(Fields(reads), Fields(writes), memory,
                    Dynarec.TimingEffects.None, false, false);

            Dynarec.MemoryEffects hardwareMemory = Dynarec.MemoryEffects.Read |
                Dynarec.MemoryEffects.Write | Dynarec.MemoryEffects.Observable;
            var fetch = new Dynarec.ServiceEffects(
                Dynarec.FieldSet.Empty, Dynarec.FieldSet.Empty,
                Dynarec.MemoryEffects.Read, Dynarec.TimingEffects.None, false, false);
            var read = new Dynarec.ServiceEffects(
                Dynarec.FieldSet.Empty, Dynarec.FieldSet.Empty,
                hardwareMemory, Dynarec.TimingEffects.None, false, false);
            var write = Effects(
                Enumerable.Range(0, (int)Arm7Register.RN_ARM_REG_COUNT).Concat(keyReads),
                Enumerable.Range(0, (int)Arm7Register.RN_ARM_REG_COUNT).Concat(keyWrites),
                hardwareMemory);
            var updateCpsr = Effects(
                keyReads.Concat([(int)Arm7Register.RN_CPSR, (int)Arm7Register.RN_PSR_FLAGS]),
                keyWrites.Append((int)Arm7Register.RN_CPSR), Dynarec.MemoryEffects.None);
            var savedStatus = Effects(
                keyReads.Append((int)Arm7Register.RN_SPSR),
                keyWrites.Append((int)Arm7Register.RN_SPSR), Dynarec.MemoryEffects.None);
            var mode = Effects(modeWords.Concat(keyReads),
                modeWords.Concat(keyWrites), Dynarec.MemoryEffects.None);
            var exception = Effects(
                modeWords.Concat(keyReads).Append((int)Arm7Register.R15_ARM_NEXT),
                modeWords.Concat(keyWrites).Append((int)Arm7Register.R15_ARM_NEXT),
                Dynarec.MemoryEffects.None);
            var sample = Effects(
                keyReads.Append((int)Arm7Register.CYCL_CNT),
                keyWrites.Concat([(int)Arm7Register.CYCL_CNT, (int)Arm7Register.INTR_PEND]),
                hardwareMemory);

            return new([
                new((int)Arm7DiCompilationConstants.Helper.FetchOpcode,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&FetchOpcodeService,
                    Dynarec.DataType.I32, [Dynarec.DataType.I64], fetch, true),
                new((int)Arm7DiCompilationConstants.Helper.Read8,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&ReadByteService,
                    Dynarec.DataType.I32, [Dynarec.DataType.I64], read, true),
                new((int)Arm7DiCompilationConstants.Helper.Read16,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&ReadHalfWordService,
                    Dynarec.DataType.I32, [Dynarec.DataType.I64], read, true),
                new((int)Arm7DiCompilationConstants.Helper.Read32,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&ReadWordService,
                    Dynarec.DataType.I32, [Dynarec.DataType.I64], read, true),
                new((int)Arm7DiCompilationConstants.Helper.ReadSigned16,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&ReadSignedHalfWordService,
                    Dynarec.DataType.I32, [Dynarec.DataType.I64], read, true),
                new((int)Arm7DiCompilationConstants.Helper.Write8,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint, void>)&WriteByteService,
                    null, [Dynarec.DataType.I64, Dynarec.DataType.I32], write, true),
                new((int)Arm7DiCompilationConstants.Helper.Write16,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint, void>)&WriteHalfWordService,
                    null, [Dynarec.DataType.I64, Dynarec.DataType.I32], write, true),
                new((int)Arm7DiCompilationConstants.Helper.Write32,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint, void>)&WriteWordService,
                    null, [Dynarec.DataType.I64, Dynarec.DataType.I32], write, true),
                new((int)Arm7DiCompilationConstants.Helper.UpdateCpsr,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, void>)&UpdateCpsrService,
                    null, [], updateCpsr, true),
                new((int)Arm7DiCompilationConstants.Helper.RestoreCpsr,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, void>)&RestoreCpsrService,
                    null, [], mode, true),
                new((int)Arm7DiCompilationConstants.Helper.MsrCpsr,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, void>)&WriteCpsrService,
                    null, [Dynarec.DataType.I32, Dynarec.DataType.I32], mode, true),
                new((int)Arm7DiCompilationConstants.Helper.MsrSpsr,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, void>)&WriteSpsrService,
                    null, [Dynarec.DataType.I32, Dynarec.DataType.I32], savedStatus, true),
                new((int)Arm7DiCompilationConstants.Helper.SoftwareInterrupt,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, void>)&SoftwareInterruptService,
                    null, [Dynarec.DataType.I32], exception, true),
                new((int)Arm7DiCompilationConstants.Helper.Undefined,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, void>)&UndefinedService,
                    null, [Dynarec.DataType.I32], exception, true),
                new((int)Arm7DiCompilationConstants.Helper.AdvanceSample,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint>)&AdvanceSampleService,
                    Dynarec.DataType.I32, [], sample, true),
                new((int)Arm7DiCompilationConstants.Helper.FetchOpcodePair,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, ulong>)&FetchOpcodePairService,
                    Dynarec.DataType.I64, [Dynarec.DataType.I64], fetch, true)
            ]);
        }
~~~

Supprimer l'ancienne variable `hardware` et toutes les utilisations de `FieldSet.Every` de cette méthode. Le seul remplacement de `CreateServices()` ci-dessus inclut déjà le nouveau service `FetchOpcodePair` : ne pas ajouter sa définition une deuxième fois.

Les lectures de registres AICA peuvent modifier le monitor ou une FIFO, mais ne réécrivent pas les registres généraux ARM ; leurs effets mémoire restent observables. Les callbacks de lecture doivent être remplacés par les corps ci-dessous pour supprimer aussi leur reconstruction de clé. Les écritures matérielles gardent explicitement les registres du cœur : un DMA interne vers les registres peut atteindre le reset ARM. Elles n'annoncent plus l'écriture des temporaires privés de traduction. Les changements de mode conservent leurs effets de banques et de drapeaux ; les exceptions ajoutent le prochain PC. Le callback d'échantillon peut modifier le compteur et l'interruption, pas tous les registres du cœur.

Les ensembles sont construits une fois lors de la création des services du propriétaire, sans allocation supplémentaire par callback. Le layout mémoire reste identique ; les révisions ARM7 du remplacement précédent s'appliquent à l'ensemble de ce lot.

### Remplacer les quatre callbacks de lecture sans reconstruction de clé

Toujours dans `Arm7Di.Dynarec.Callbacks.cs`, remplacer les méthodes existantes, sans conserver une seconde version :

~~~csharp
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static uint ReadByteService(Dynarec.NativeContext* context, ulong address)
        {
            try { return Cpu(context).CPUReadByte(unchecked((uint)address)); }
            catch (Exception error) { Dynarec.ReportFault(context, error); return 0; }
        }

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static uint ReadHalfWordService(Dynarec.NativeContext* context, ulong address)
        {
            try { return Cpu(context).CPUReadHalfWord(unchecked((uint)address)); }
            catch (Exception error) { Dynarec.ReportFault(context, error); return 0; }
        }

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static uint ReadWordService(Dynarec.NativeContext* context, ulong address)
        {
            try { return Cpu(context).CPUReadMemory(unchecked((uint)address)); }
            catch (Exception error) { Dynarec.ReportFault(context, error); return 0; }
        }

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static uint ReadSignedHalfWordService(
            Dynarec.NativeContext* context, ulong address)
        {
            try
            {
                return unchecked((uint)Cpu(context).CPUReadHalfWordSigned(
                    unchecked((uint)address)));
            }
            catch (Exception error) { Dynarec.ReportFault(context, error); return 0; }
        }
~~~

Supprimer leurs anciens `finally { context->Location = cpu.GetPortableKey(); }`. Ces lectures n'appellent ni changement de mode, ni reset, ni avancement ARM7 ; les quatre méthodes de lecture de `AicaArmMemory` renvoient la RAM ou les registres AICA. Les effets des FIFOs et du monitor restent ceux de ces mêmes méthodes, sans nouvelle copie de données ni nouvelle lecture de l'adresse.

## DSP — préparer les ressources stables sans second moteur d'exécution

Le Common retient déjà `ServiceSet` et les vues mémoire durant la vie du runtime. Ne pas ajouter des leases concurrentes pour ces objets. L'évolution générique ci-dessous concerne seulement les handles d'état et de propriétaire des callbacks : lorsqu'ils sont fixes pour une instance de runtime, les retenir une fois, puis réutiliser le parcours `RunCore()` / `Invoke()` existant. Présentée avant application, elle est maintenant appliquée avec le lot demandé ; elle ne contient aucune fréquence, taille de lot ni règle AICA.

Les sessions d'exécution active restent bornées aux appels natifs : conserver artificiellement `IsExecuting` entre deux programmes DSP empêcherait les invalidations et préparations légitimes pendant l'avancement ARM7. La préparation des ressources ne remplace donc pas les contrôles d'exécution active.

### Common/Dynarec/Runtime/Dynarec.Execution.cs — rétention réutilisée par le parcours existant

Dans `NativeRuntime`, ajouter cette structure privée et les deux champs qui suivent :

~~~csharp
        private struct ExecutionReferences : IDisposable
        {
            private SafeHandle? _state;
            private SafeHandle? _service;
            private bool _stateReference;
            private bool _serviceReference;
            internal nint StateAddress { get; private set; }
            internal nint ServiceAddress { get; private set; }

            internal static ExecutionReferences Acquire(
                SafeHandle state, SafeHandle? serviceOwner)
            {
                var references = new ExecutionReferences
                {
                    _state = state,
                    _service = serviceOwner
                };
                try
                {
                    state.DangerousAddRef(ref references._stateReference);
                    if (state.IsInvalid) throw Errors.Create(ErrorCode.State);
                    references.StateAddress = state.DangerousGetHandle();
                    if (serviceOwner is not null)
                    {
                        serviceOwner.DangerousAddRef(ref references._serviceReference);
                        if (serviceOwner.IsInvalid) throw Errors.Create(ErrorCode.Service);
                        references.ServiceAddress = serviceOwner.DangerousGetHandle();
                    }
                    return references;
                }
                catch
                {
                    references.Dispose();
                    throw;
                }
            }

            internal bool Matches(SafeHandle state, SafeHandle? serviceOwner)
                => ReferenceEquals(_state, state) && ReferenceEquals(_service, serviceOwner);

            public void Dispose()
            {
                SafeHandle? state = _state;
                SafeHandle? service = _service;
                bool releaseState = _stateReference;
                bool releaseService = _serviceReference;
                _state = null;
                _service = null;
                _stateReference = false;
                _serviceReference = false;
                StateAddress = 0;
                ServiceAddress = 0;
                try
                {
                    if (releaseService) service!.DangerousRelease();
                }
                finally
                {
                    if (releaseState) state!.DangerousRelease();
                }
            }
        }

        private ExecutionReferences _boundReferences;
        private bool _hasBoundReferences;
~~~

Modifier la signature du constructeur existant, sans ajouter un second constructeur d'exécution :

~~~csharp
        internal NativeRuntime(ExecutionStorage execution, GuestMemory memory,
            ServiceSet services, IRegionFrontend frontend, INativeBackend backend,
            DispatchGeometry dispatch, int arenaBytes,
            bool guestFloatingEnvironment, bool usesVectorRegisters,
            ExecutionGroup? group = null,
            SafeHandle? boundState = null,
            SafeHandle? boundServiceOwner = null)
~~~

Au début de ce constructeur, après les contrôles de nullité existants, ajouter :

~~~csharp
            if (boundState is null && boundServiceOwner is not null)
                throw Errors.Create(ErrorCode.Session);
~~~

À la fin de son `try`, après la création de `_missing`, ajouter :

~~~csharp
                if (boundState is not null)
                {
                    _boundReferences = ExecutionReferences.Acquire(boundState, boundServiceOwner);
                    _hasBoundReferences = true;
                }
~~~

Dans `RunCore()`, conserver les validations, l'entrée de groupe et toute la boucle existante. Remplacer les deux booléens `stateReference` / `serviceReference` par :

~~~csharp
            ExecutionReferences references = default;
~~~

Remplacer uniquement le bloc qui appelle actuellement `DangerousAddRef()` et obtient les deux adresses par :

~~~csharp
                nint stateAddress;
                nint serviceAddress;
                if (_hasBoundReferences)
                {
                    if (!_boundReferences.Matches(state, serviceOwner))
                        throw Errors.Create(ErrorCode.Session);
                    stateAddress = _boundReferences.StateAddress;
                    serviceAddress = _boundReferences.ServiceAddress;
                }
                else
                {
                    references = ExecutionReferences.Acquire(state, serviceOwner);
                    stateAddress = references.StateAddress;
                    serviceAddress = references.ServiceAddress;
                }
~~~

Remplacer le `finally` de `RunCore()` qui libère ces deux références par :

~~~csharp
            finally
            {
                try { references.Dispose(); }
                finally { _running = false; }
            }
~~~

Le chemin non lié garde sa rétention par appel, sans allocation d'un nouvel objet : `ExecutionReferences` est une structure locale. Le chemin lié utilise les mêmes `RunCore`, `Invoke`, compteurs, entrées de groupe, invalidations et sorties. Il ne duplique pas la boucle d'exécution.

**Travail supprimé et travail ajouté :** chaque appel lié évite deux `DangerousAddRef()` et deux `DangerousRelease()` lorsque l'état et le propriétaire des services sont présents. Ces quatre opérations sont remplacées par une branche sur `_hasBoundReferences`, deux comparaisons d'identité de références et la lecture des deux adresses conservées. Les rétentions sont payées une fois à la construction et rendues à la destruction. Pour seize appels DSP sur le même runtime, les 64 opérations de rétention/libération du parcours par appel disparaissent du lot ; elles ne sont pas remplacées par 64 copies d'état. Le parcours non lié paie la branche ajoutée et garde ses rétentions : cette évolution n'est pas décrite comme gratuite pour tous les consommateurs.

Dans `Dispose()`, remplacer le dernier `finally` qui libère `_arena` et pose `_disposed` par :

~~~csharp
                            finally
                            {
                                try
                                {
                                    Release(_arena);
                                    _arena = null;
                                }
                                finally
                                {
                                    try { _boundReferences.Dispose(); }
                                    catch (Exception error)
                                    {
                                        first = first is null ? error :
                                            new AggregateException(first, error);
                                    }
                                    finally
                                    {
                                        _hasBoundReferences = false;
                                        _disposed = true;
                                    }
                                }
                            }
~~~

Les handles liés sont libérés après les ressources natives susceptibles d'utiliser leur état, y compris si le constructeur ou la destruction rencontre une erreur. Les validations de propriétaire, la non-réentrance et les messages pending restent ceux du runtime existant. Le stockage d'exécution conserve aussi son entrée/sortie actuelle ; aucune suppression de contrôle de durée de vie n'est cachée dans cette modification.

### AICA/Services/Dsp/Aica.Dsp.Compilation.Frontend.cs — ressources liées et vues validées par lot

Dans le constructeur de `PortableFrontend`, remplacer la création de `_runtime` par :

~~~csharp
                _runtime = new(_execution, _memory, _services, this, Dynarec.CreateBackend(),
                    new(PortablePageShift, 0), PortableArenaBytes, false, false,
                    boundState: _state, boundServiceOwner: _serviceOwner);
~~~

Ajouter le champ et les méthodes suivants à `PortableFrontend` :

~~~csharp
        private bool _batchPrepared;

        internal void PrepareBatch()
        {
            if (_batchPrepared) return;
            EnsureIdle();
            if (_owner._aica.Port.RamMask != _ramMask ||
                _views[PortableSpace.State].Storage.Address != (nint)_owner.StateAddress ||
                _views[PortableSpace.Data].Storage.Address != (nint)_owner._aica.Memory.DspData ||
                _views[PortableSpace.Ram].Storage.Address != (nint)_owner._aica.Port.Ram)
                throw new InvalidOperationException(PortableStateError);
            _batchPrepared = true;
        }

        internal void EndBatch()
        {
            EnsureIdle();
            _batchPrepared = false;
        }
~~~

Remplacer entièrement `Execute()` par :

~~~csharp
        internal void Execute()
        {
            EnsureIdle();
            bool standalone = !_batchPrepared;
            if (standalone) PrepareBatch();
            _running = true;
            try
            {
                Dynarec.NativeExecutionResult result = _runtime!.Run(
                    _state!, StateBytes, _serviceOwner,
                    new(0, _ramMask, 0, 0), Dynarec.FloatingEnvironment.Default);
                if (_owner._termRequested) return;
                if (result.Reason != Dynarec.ExitReason.Stop ||
                    result.Location.Pc != PortableSteps || result.Executed != PortableSteps)
                    throw new InvalidOperationException(PortableStateError);
            }
            finally
            {
                try
                {
                    _running = false;
                    if (standalone) EndBatch();
                }
                finally { GC.KeepAlive(this); }
            }
        }
~~~

Dans le `try` de `PortableFrontend.Dispose()`, avant `Release(_runtime)`, ajouter :

~~~csharp
                EndBatch();
~~~

### AICA/Services/Dsp/Aica.Dsp.Dynarec.cs — début et fin du lot propriétaire

Ajouter dans `AicaDsp` :

~~~csharp
    private bool _batchActive;

    internal void BeginBatch()
    {
        if (_batchActive || _executing)
            throw new InvalidOperationException(PortableStateError);
        _batchActive = true;
    }

    internal void EndBatch()
    {
        try { _portable?.EndBatch(); }
        finally { _batchActive = false; }
    }
~~~

Remplacer `RunDynarecStep()` par :

~~~csharp
    private void RunDynarecStep()
    {
        PortableFrontend frontend = _portable ??= new PortableFrontend(this);
        if (_batchActive) frontend.PrepareBatch();
        frontend.Execute();
    }
~~~

Remplacer `ClosePortableFrontend()` par :

~~~csharp
    private void ClosePortableFrontend()
    {
        PortableFrontend? frontend = Interlocked.Exchange(ref _portable, null);
        if (frontend is null) return;
        try { frontend.EndBatch(); }
        finally { frontend.Dispose(); }
    }
~~~

Le DSP arrêté n'atteint pas `RunDynarecStep()` ; ce code ne crée pas un runtime pour un programme qui ne travaille pas. Un changement de programme conserve son invalidation existante ; il ne rend pas les adresses du backing différentes. Un remplacement de RAM ou un changement d'owner exige de terminer le lot avant la commande, comme les ressources empruntées existantes.

### ARM7DI/Services/Dynarec/Arm7Di.Dynarec.Execution.cs — raccorder le lot AICA

Dans `RunSelected()`, après `PortableFrontend? frontend = null`, ajouter :

~~~csharp
            bool dspBatch = false;
~~~

Au début de son `try`, avant la sélection interpréteur/dynarec, ajouter :

~~~csharp
                _aica.Dsp.BeginBatch();
                dspBatch = true;
~~~

Remplacer le `finally` de ce `try` par :

~~~csharp
            finally
            {
                try
                {
                    if (dspBatch) _aica.Dsp.EndBatch();
                }
                finally
                {
                    try { frontend?.EndBatch(); }
                    finally
                    {
                        _portableRunning = false;
                        if (_portableTermPending)
                            ClosePortableFrontend();
                    }
                }
            }
~~~

L'encadrement DSP est commun aux deux modes ARM7, car un ARM interprété peut être associé au DSP natif. Aucun ordonnanceur AICA n'est déplacé dans Common. Les vues sont contrôlées une fois par lot ; les références stables des handles sont conservées par le runtime jusqu'à sa destruction ; l'exécution native et ses contrôles de pause restent ceux déjà présents.

Pour un lot de N exécutions DSP, les trois recherches dans `_views` passent de 3 × N à 3. Le chemin préparé ajoute un test booléen par appel, mais ne refait pas ces recherches. `EnsureIdle()`, les validations de propriétaire et la session active par appel restent présentes : elles ne sont pas comptées parmi les coûts supprimés. Un lot d'un seul appel ne bénéficie pas de l'amortissement des recherches ; le code conserve ce cas autonome sans lui attribuer un gain.

## SH‑4 — ne pas recalculer deux fois le même état du scheduler

Fichier : `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Scheduler.cs`.

Le remplacement réutilise `RecomputeNext()` au lieu d'introduire un second ordonnanceur. Un résultat est réutilisable uniquement si aucun événement n'a changé et si l'horloge 64 bits est identique. Un callback qui réarme son événement et recalcule déjà la prochaine échéance ne provoque donc pas le même parcours une seconde fois dans le `finally` de `Tick()`. Les callbacks imbriqués ne sont ni différés ni réordonnés.

### Champs et méthode RecomputeNext

Ajouter ces champs dans `Sh4Scheduler` :

~~~csharp
    private bool _eventsChanged = true;
    private ulong _resolvedAt;
~~~

Remplacer entièrement `RecomputeNext()` par :

~~~csharp
    internal void RecomputeNext()
    {
        ulong now64 = Now64();
        if (!_eventsChanged && _resolvedAt == now64)
            return;

        uint difference = uint.MaxValue;
        int slot = -1;
        uint now = unchecked((uint)now64);
        for (int id = 0; id < _entries.Count; id++)
        {
            uint remaining = Remaining(_entries[id], now);
            if (remaining < difference)
            {
                difference = remaining;
                slot = id;
            }
        }

        _nextId = slot;
        context.SchedulerNext = slot != -1
            ? unchecked((int)difference)
            : MainClock;
        _futureBase = unchecked(now64 + (ulong)context.SchedulerNext);
        _resolvedAt = now64;
        _eventsChanged = false;
    }
~~~

L'identité de l'horloge est conservée : après le changement de prochaine échéance, `Now64()` vaut toujours `now64`, y compris avec l'arithmétique non signée déjà employée par le scheduler. Le choix du premier événement en cas d'égalité reste celui de l'ancien parcours.

Quand le réarmement d'un callback a déjà recalculé la prochaine échéance, le second `RecomputeNext()` de `Tick()` remplace un parcours de toutes les entrées par les tests du drapeau et de l'horloge. Les appels qui doivent réellement recalculer paient ces tests en plus du parcours : le bénéfice décrit est l'élimination du second parcours dans le cas identifié, pas la suppression de tous les coûts du scheduler.

### Raccorder toutes les modifications d'événements

Ajouter la ligne suivante aux emplacements précis ci-dessous :

~~~csharp
        _eventsChanged = true;
~~~

- Dans `Register()`, avant la création de `entry`, qui peut remplacer un slot ou en ajouter un.
- Dans `Unregister()`, après le retour anticipé `if (id == -1) return;`, avant la modification du slot.
- Dans `Request()`, après la vérification des arguments, avant les écritures de `Start/End`. Conserver son chemin de retour anticipé existant ; ce retour laisse le drapeau à `true` si aucun recalcul n'a eu lieu.
- Dans `HandleCallback()`, juste avant `_entries[id] = entry`, qui retire temporairement l'échéance en cours avant d'appeler le callback.
- Dans le bloc `if (hard)` de `Reset()`, avant les remises à zéro.
- Au début de `Deserialize(BinaryReader reader, int id)`.
- Au début de `DeserializeState()`, avant de remplacer `_futureBase` et les événements. Cela couvre également sa branche de compatibilité qui désactive directement l'ancien événement DMA.

Le `finally` de `Tick()` conserve `TrimCancelledSuffix()` et l'appel existant à `RecomputeNext()`. Le retrait des seuls slots annulés en fin de liste ne change aucune échéance active ni son identifiant ; il ne rend donc pas caduc un résultat déjà calculé à la même date. Les champs de réutilisation sont dérivés : ne pas les ajouter au format sérialisé.

Ce remplacement n'annonce pas qu'un réarmement effectue toujours deux parcours : le chemin d'évitement déjà présent dans `Request()` est conservé. Il retire le parcours final seulement lorsqu'il est effectivement redondant.

## DSP — accès spécialisés aux champs internes à indice constant

### AICA/Services/Dsp/Aica.Dsp.Compilation.Program.cs — déclarer les champs contigus du contexte

Remplacer l'initialiseur actuel de `Fields` par :

~~~csharp
        private static readonly Dynarec.StateField[] Fields = CreateFields();

        private static Dynarec.StateField[] CreateFields()
        {
            int bytes = StateOffset(nameof(DspState.Stopped));
            var fields = new Dynarec.StateField[bytes / sizeof(uint)];
            for (int field = 0; field < fields.Length; field++)
                fields[field] = new(field, field * sizeof(uint), Dynarec.DataType.I32);
            return fields;
        }
~~~

Tous les champs précédant `Stopped` sont des mots de 32 bits dans `DspState`, y compris ses tableaux fixes. Les booléens terminaux ne sont pas déclarés comme des mots arbitraires. Le buffer et le format des sauvegardes restent ceux de `DspState`.

Remplacer `ScalarField()` par cette résolution directe, faite pendant la compilation :

~~~csharp
        private static int StateWordField(int offset)
        {
            if ((offset & (sizeof(uint) - 1)) != 0 ||
                (uint)(offset / sizeof(uint)) >= (uint)Fields.Length)
                throw new InvalidOperationException(PortableStateError);
            return offset / sizeof(uint);
        }

        private static int ScalarField(string name)
            => StateWordField(StateOffset(name));
~~~

Ajouter ces surcharges pour les seuls indices connus à la traduction :

~~~csharp
        private Dynarec.Value StateArray(string name, uint index)
        {
            int offset = checked(StateOffset(name) + checked((int)index * sizeof(uint)));
            return _builder.Emit(Dynarec.IrOp.LoadState, Dynarec.DataType.I32,
                auxiliary: StateWordField(offset));
        }

        private void StateArray(string name, uint index, Dynarec.Value value)
        {
            int offset = checked(StateOffset(name) + checked((int)index * sizeof(uint)));
            _builder.Effect(Dynarec.IrOp.StoreState, value,
                Dynarec.Value.None, Dynarec.Value.None,
                auxiliary: StateWordField(offset));
        }
~~~

Conserver les surcharges `StateArray(string, Dynarec.Value, ...)` pour les indices dynamiques de `TEMP`. Dans `Compile()`, remplacer les accès constants suivants, afin de sélectionner les nouvelles surcharges :

~~~csharp
            for (int i = 0; i < memory.Length; i++)
                memory[i] = first == 0 ? U(0)
                    : StateArray(nameof(DspState.MEMVAL), (uint)i);
~~~

Remplacer la déclaration de `inputs` et l'écriture `IWT` par :

~~~csharp
                Dynarec.Value inputs = op.IRA <= 0x1F
                    ? StateArray(nameof(DspState.MEMS), (uint)op.IRA)
                    : op.IRA <= 0x2F
                        ? Shl(StateArray(nameof(DspState.MIXS), (uint)op.IRA - 0x20), 4)
                        : op.IRA <= 0x31
                            ? Shl(DataArray(nameof(AicaDspData.EXTS), (uint)op.IRA - 0x30), 8)
                            : U(0);
                if (op.IWT)
                    StateArray(nameof(DspState.MEMS), (uint)op.IWA, memory[step & 3]);
~~~

Dans la sauvegarde des temporaires en fin de région, remplacer la boucle de stockage de `MEMVAL` par :

~~~csharp
                for (int i = 0; i < memory.Length; i++)
                    StateArray(nameof(DspState.MEMVAL), (uint)i, memory[i]);
~~~

Les accès `MEMS`, `MIXS` et `MEMVAL` ci-dessus deviennent des `LoadState/StoreState` avec offsets fixes, sans recherche de page, permissions mémoire invitée, service de secours ni snapshot d'accès mémoire pour ces opérations. Les indices variables de `TEMP` ne sont pas présentés comme constants.

### AICA/Services/Dsp/Aica.Dsp.Compilation.Frontend.cs — vue contiguë des données DSP

`COEF`, `MADRS`, `EXTS` et `EFREG` appartiennent à `AicaDspData`, un autre backing que le contexte DSP. Ne pas leur donner de faux offsets dans `DspState`, ni figer leurs valeurs à la compilation : l'ARM7 peut les modifier.

Dans la liste des `MemorySpaceSpec`, remplacer la spécification de `PortableSpace.Data` par :

~~~csharp
                    new((ulong)PortableSpace.Data,
                        PortableDataAddressBits, PortableDataAddressBits),
~~~

Remplacer la boucle qui mappe `_views` par :

~~~csharp
                foreach (var pair in _views)
                {
                    int pageShift = pair.Key == PortableSpace.Data
                        ? PortableDataAddressBits : PortablePageShift;
                    int pageBytes = 1 << pageShift;
                    Memory<byte> memory = pair.Value.Storage.Memory;
                    for (int offset = 0; offset < memory.Length; offset += pageBytes)
                        _memory.MapRam((ulong)pair.Key, (ulong)offset,
                            memory.Slice(offset, Math.Min(pageBytes, memory.Length - offset)));
                }
~~~

Les adresses constantes de `DataArray()` restent des offsets directs dans cette vue contiguë. Le parcours de plusieurs niveaux de pages disparaît pour ces données ; les contrôles génériques de permission et de longueur restent émis par Common. Ne pas annoncer leur suppression : ce remplacement ne modifie pas le backend et n'introduit pas une nouvelle opération de mémoire hôte.

Remplacer l'identité du frontend DSP par :

~~~csharp
        internal static readonly Dynarec.TranslationIdentity FrontendIdentity =
            new(new Guid(PortableFrontendId), 5, 3, 1);
~~~

La nouvelle identité distingue les champs IR et accès émis de l'ancienne version, sans modifier le format de contexte sérialisé.

## AICA — remplacer le parcours des 64 canaux par un masque actif

Le masque appartient à chaque instance du générateur sonore. Il conserve l'ordre croissant des canaux et est dérivé de leur état existant ; aucune nouvelle donnée n'est ajoutée au format de sauvegarde.

### Services/SoundGenerator/Aica.Sound.Generator.cs

Ajouter dans `AicaSoundGenerator` :

~~~csharp
    private ulong _activeChannels;
~~~

Dans son constructeur, remplacer la création des canaux par :

~~~csharp
        for (int index = 0; index < Channels.Length; index++)
            Channels[index] = new Channel(this, index);
~~~

### Services/SoundGenerator/Aica.Sound.Generator.Channel.cs

Remplacer le constructeur de `Channel` par :

~~~csharp
        internal Channel(AicaSoundGenerator owner, int channelNumber)
        {
            _owner = owner;
            ChannelNumber = channelNumber;
        }
~~~

Remplacer les champs `Enabled` et `ChannelNumber` par :

~~~csharp
        private bool _enabled;
        internal bool Enabled
        {
            get => _enabled;
            set
            {
                _enabled = value;
                ulong bit = 1UL << ChannelNumber;
                if (value) _owner._activeChannels |= bit;
                else
                {
                    _owner._activeChannels &= ~bit;
                }
            }
        }
        internal readonly int ChannelNumber;
~~~

Supprimer l'affectation `ChannelNumber = channel;` dans `Init()` : l'identité est désormais fixée à la création du canal.

### Services/SoundGenerator/Aica.Sound.Generator.Mixer.cs

Remplacer `Channel.StepAll()` et retirer seulement le garde redondant de `Channel.Step()` indiqué après le code. Conserver `Sample()`, les calculs de `Channel.Step()`, `VolumeMix.DspOut`, les écritures RAM et la livraison PCM existants :

~~~csharp
        internal static void StepAll(AicaSoundGenerator owner,
            ref int mixLeft, ref int mixRight)
        {
            ulong active = owner._activeChannels;
            while (active != 0)
            {
                int channel = System.Numerics.BitOperations.TrailingZeroCount(active);
                active &= active - 1;
                owner.Channels[channel].Step(ref mixLeft, ref mixRight);
            }
        }
~~~

Dans `Channel.Step()`, supprimer seulement le garde d'entrée suivant ; conserver tous les calculs et le second `if (Enabled)` après `_stepAeg(this)`, qui traite une désactivation produite pendant ce pas :

~~~csharp
            if (!Enabled)
                return;
~~~

Le seul appel à `Channel.Step()` dans les sources AICA vient de `StepAll()`. La copie du masque ne sélectionne que les voix activées ; un pas ne désactive pas une autre voix. Le garde d'entrée serait donc une deuxième sélection de la même voix. Le `if (Enabled)` après l'enveloppe conserve, lui, un effet fonctionnel et reste nécessaire.

Conserver `Enable()`, `Disable()` et l'affectation de restauration `channel.Enabled = reader.ReadBoolean()` : ils utilisent tous la même propriété, qui maintient le masque. Ne pas ajouter un second parcours des 64 canaux après chaque restauration. Ne pas court-circuiter le setter lorsque la valeur semble inchangée : son opération idempotente conserve également la cohérence du masque lors des réinitialisations.

L'exécution d'un pas de canal peut désactiver ce canal ; elle ne déclenche pas l'activation d'un autre canal dans ce parcours. La copie locale du masque conserve donc l'ordre et les contributions de l'ancien `foreach`. La sortie pour un masque nul est immédiate ; le coût devient proportionnel aux canaux actifs. Ce remplacement est commun à l'interpréteur et au dynarec et n'ajoute aucun thread.

### Comparaison du travail : rendu différé retiré

La lecture de `Aica.Sound.Generator.Mixer.cs` montre un seul appel à `Channel.StepAll()` par `Sample()` et un seul `Step()` par canal activé. `ReadCommonReg()` lit les valeurs du canal ; il ne refait pas sa synthèse. Le tampon stéréo existe déjà dans `Dreamcast.Audio.Output.cs` : 512 trames sont conservées avant soumission.

Pour un intervalle sans changement des canaux, avec N échantillons et K canaux actifs :

| Travail | Chemin actuel | Masque actif retenu | Proposition différée retirée |
| --- | --- | --- | --- |
| Pas de synthèse | N × K | N × K | N × K |
| Vérifications des 64 canaux dans `StepAll` | 64 × N | Aucune lecture des canaux inactifs ; parcours de K bits | Parcours actif et gestion des curseurs |
| Contributions par échantillon dans des tableaux supplémentaires | Aucune | Aucune | Écritures puis relectures L/R et DSP, effacement des segments |
| Contrôle des sources avant écriture RAM | Aucun pour la synthèse | Aucun | Masques par page et synchronisation des contributions |
| Copie supplémentaire des 16 entrées DSP vers MIXS | Aucune | Aucune | Une par échantillon publié |

Le rendu différé ne démontre ici aucune synthèse supprimée. Les lectures de monitor n'en effectuaient pas une seconde. Son code, ses masques de sources, ses services ARM supplémentaires, ses hooks RAM/DMA et ses changements de sauvegarde sont donc retirés de ce remplacement. Aucun champ `PendingAudioChannelsWord` n'est ajouté au contexte ARM. Le masque actif ne justifie pas un chiffre FPS sans mesure ; le travail supprimé est précisément le parcours des canaux inactifs, particulièrement les 64 vérifications par échantillon lorsque le masque est nul. Pour 64 canaux actifs, le parcours de bits n'est pas présenté comme nécessairement plus rapide.

L'ancien `foreach` évite déjà les calculs des canaux désactivés : le masque n'économise pas 64 synthèses. Il économise leur sélection lorsque peu de canaux jouent, au prix d'un parcours de bits et de la maintenance lors des transitions `Enabled`. Les 64 canaux arrêtés observés dans la sauvegarde caractérisent cet instant seulement ; aucune fréquence d'utilisation des différents nombres de canaux n'est déduite de ce seul état. Le gain de travail de sélection est établi pour un masque nul, son poids dans les performances globales ne l'est pas.

Il s'agit des 64 voix de synthèse AICA, mélangées vers la sortie stéréo, et non de 64 sorties audio ni du DSP seul : [documentation Sega, §4.4](https://segaretro.org/images/8/8b/Dreamcast_Hardware_Specification_Outline.pdf#page=32). Les voix démarrent et s'arrêtent indépendamment ; une voix peut aussi boucler longtemps. Le masque est modifié dans la propriété `Enabled`, sans allocation, recherche de page, callback ni reconstruction de liste. Le parcours ajoute un comptage de bits de fin et un effacement de bit par voix active ; ces opérations doivent être comptées face aux lectures et tests supprimés, y compris le garde redondant de `Step()`. Il n'est pas présenté comme un gain universel indépendant du nombre de voix actives.

### Rangement du pilotage dans `Scheduling`

Cette réorganisation est demandée pour la lisibilité et reste distincte des corrections de coût. Déplacer les fichiers de pilotage suivants, sans changer leurs types ni leurs namespaces :

| Source dans `Machines/Dreamcast/` | Destination dans `Machines/Dreamcast/` |
| --- | --- |
| `Dreamcast.Audio.Clock.cs` | `Scheduling/Dreamcast.Audio.Clock.cs` |
| `Dreamcast.Video.Scheduling.cs` | `Scheduling/Dreamcast.Video.Scheduling.cs` |

Les constantes restent dans `Constants/`. Les sorties audio et vidéo restent dans leurs fichiers de sortie : elles ne deviennent pas des schedulers par ce déplacement. Le déplacement ne change ni les appels ni les fréquences.

Les deux déplacements sont effectués dans les sources. Les remplacements FSCA, blocs et effets ARM7, rétention Common/DSP, accès DSP à indices constants, réutilisation du calcul scheduler et parcours des voix actives sont appliqués. La suppression de l'ancien service FSCA comprend sa définition, ses méthodes et le corps de son ancien cas de continuation ; les autres continuations sont conservées. Le rendu différé, les masques de sources RAM et les helpers de timers retirés du lot ne sont pas introduits.

## Optimisation 2 — adresses mémoire constantes dans Common x64




Statut : remplacement appliqué ; build Chips DebugOptimized réussi avec zéro erreur et zéro avertissement (18,94 s). Vingt cas mémoire passent sur la DLL précédente puis sur la DLL modifiée : adresses constantes/variables, espaces 16/32/64 bits, pages 4 Kio et 16 Mio, lecture, écriture, ROM, absence de mapping, alignement, fin de page, backing court et remapping. Les résultats et nombres de callbacks sont identiques. Les images des cas à adresse variable ont une taille inchangée. Lecture constante sur espace 32 bits : 444 → 328 octets ; espace 64 bits : 552 → 356 ; écriture constante 32 bits : 464 → 344. Ce sont des tailles d'image native, pas des durées ni un gain FPS annoncé. Résultats autonomes : `artifacts/Tests_Chips/Common/Dynarec/Results/ConstantAddress.{Before,After}.json`.

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/X64/Services/Compilation/Dynarec.X64.cs`, méthode `X64MemoryEmitter.ResolveAddress`.

Le backend émettait le recalcul des indices de chaque niveau de table même lorsque l’adresse IR est constante. Les contrôles de code SH-4 utilisent ces lectures. La réduction est générique : calculer les indices et les bornes fixes à la compilation, tout en relisant les pointeurs de tables, permissions, longueur et drapeau de code observé à chaque accès. Aucun pointeur de RAM n’est figé ; remapping, mémoire périphérique et services de repli restent applicables. Le chemin des adresses variables conserve ses contrôles. Le bénéfice global reste à mesurer avant toute conclusion.

Remplacement complet :

```csharp
        private void ResolveAddress(Value guest, MemoryAccess access, int spaceIndex,
            MemorySpaceSpec space, bool write, int slow)
        {
            bool constant = _values.IsConstant(guest, out ulong address, out _);
            if (constant)
            {
                if (guest.Type != DataType.I64) address = (uint)address;
                if ((space.AddressBits < Limits.AddressBits && (address >> space.AddressBits) != 0) ||
                    (address & (ulong)(access.Alignment - 1)) != 0)
                {
                    _assembler.Jump(slow);
                    return;
                }
            }
            else
            {
                Address(guest);
                if (space.AddressBits < Limits.AddressBits)
                {
                    _assembler.Move(IntelRegisters.Count, IntelRegisters.Accumulator, true);
                    _assembler.ShiftImmediate(IrOp.ShiftRight, IntelRegisters.Count, (byte)space.AddressBits, true);
                    _assembler.Test(IntelRegisters.Count, IntelRegisters.Count, true);
                    _assembler.JumpCondition(IntelEncoding.NotEqualCondition, slow);
                }
                if (access.Alignment != 1)
                {
                    _assembler.Move(IntelRegisters.Count, IntelRegisters.Accumulator, true);
                    _assembler.ArithmeticImmediate(IrOp.And, IntelRegisters.Count, access.Alignment - 1, true);
                    _assembler.Test(IntelRegisters.Count, IntelRegisters.Count, true);
                    _assembler.JumpCondition(IntelEncoding.NotEqualCondition, slow);
                }
            }
            _assembler.Load(IntelRegisters.Count, _layout.Memory,
                checked(spaceIndex * MemoryOffsets.SpaceBytes + MemoryOffsets.Root),
                sizeof(ulong), false, true);
            int levels = new DispatchGeometry(space.AddressBits, space.PageShift).Levels;
            for (int level = levels - 1; level >= 0; level--)
            {
                int shift = checked(space.PageShift + level * Limits.DispatchIndexBits);
                if (constant)
                {
                    int offset = checked((int)((address >> shift) & Limits.DispatchMask) * sizeof(ulong));
                    _assembler.Load(IntelRegisters.Count, IntelRegisters.Count, offset, sizeof(ulong), false, true);
                }
                else
                {
                    Address(guest);
                    if (shift != 0)
                        _assembler.ShiftImmediate(IrOp.ShiftRight, IntelRegisters.Accumulator, checked((byte)shift), true);
                    _assembler.ArithmeticImmediate(IrOp.And, IntelRegisters.Accumulator, (int)Limits.DispatchMask, true);
                    _assembler.ShiftImmediate(IrOp.ShiftLeft, IntelRegisters.Accumulator, Limits.Pointer64Shift, true);
                    _assembler.Arithmetic(IrOp.Add, IntelRegisters.Count, IntelRegisters.Accumulator, true);
                    _assembler.Load(IntelRegisters.Count, IntelRegisters.Count, 0, sizeof(ulong), false, true);
                }
            }
            PageAccess required = write ? PageAccess.Write : PageAccess.Read;
            _assembler.Load(IntelRegisters.Accumulator, IntelRegisters.Count,
                MemoryOffsets.Permissions, sizeof(uint), false, false);
            _assembler.ArithmeticImmediate(IrOp.And, IntelRegisters.Accumulator,
                (int)(required | PageAccess.Device), false);
            _assembler.CompareImmediate(IntelRegisters.Accumulator, (int)required, false);
            _assembler.JumpCondition(IntelEncoding.NotEqualCondition, slow);
            _assembler.Load(IntelRegisters.Count, IntelRegisters.Count,
                MemoryOffsets.Backing, sizeof(ulong), false, true);
            if (constant)
                _assembler.MoveImmediate(IntelRegisters.Accumulator,
                    checked((address & space.PageMask) + (ulong)access.Bytes), false);
            else
            {
                Address(guest);
                if (space.PageMask == 0) _assembler.MoveImmediate(IntelRegisters.Accumulator, 0, false);
                else _assembler.ArithmeticImmediate(IrOp.And, IntelRegisters.Accumulator, (int)space.PageMask, false);
                _assembler.ArithmeticImmediate(IrOp.Add, IntelRegisters.Accumulator, access.Bytes, false);
            }
            _assembler.CompareMemory(IntelRegisters.Accumulator, IntelRegisters.Count, MemoryOffsets.Length, false);
            _assembler.JumpCondition(IntelEncoding.AboveCondition, slow);
            if (write)
            {
                _assembler.TestMemory(IntelRegisters.Count, MemoryOffsets.Flags, (uint)BackingFlags.ObservedCode);
                _assembler.JumpCondition(IntelEncoding.NotEqualCondition, slow);
            }
            if (constant)
            {
                _assembler.Load(IntelRegisters.Accumulator, IntelRegisters.Count,
                    MemoryOffsets.Host, sizeof(ulong), false, true);
                int offset = checked((int)(address & space.PageMask));
                if (offset != 0)
                    _assembler.ArithmeticImmediate(IrOp.Add, IntelRegisters.Accumulator, offset, true);
            }
            else
            {
                _assembler.ArithmeticImmediate(IrOp.Subtract, IntelRegisters.Accumulator, access.Bytes, false);
                _assembler.Load(IntelRegisters.Count, IntelRegisters.Count, MemoryOffsets.Host, sizeof(ulong), false, true);
                _assembler.Arithmetic(IrOp.Add, IntelRegisters.Accumulator, IntelRegisters.Count, true);
            }
        }
```

## Optimisation 3 — revalidation différée après repli flottant SH-4

Fichiers : `Sh4.Compilation.Builder.cs` et `Constants/Sh4.Compilation.Constants.cs`.

`FloatProtected` n’exécute ici que les opérations flottantes marquées par le décodeur : leur succès ne change pas les bits de contrôle de traduction. La branche d’exception quitte déjà le bloc. Retirer ce service de la liste de revalidation différée évite de faire hériter le chemin natif normal d’une garde créée pour un repli non exécuté. Les effets écrits du service restent complets, y compris les exceptions ; les vraies modifications SR/FPSCR de contrôle gardent leur revalidation. Révision frontend : 9 → 10 ; formats d’état et de services inchangés.

Méthode remplacée entièrement :

```csharp
    private Dynarec.Value CallService(Sh4CompilationConstants.Helper helper,
        Dynarec.DataType? type, ReadOnlySpan<Dynarec.Value> arguments)
    {
        if (helper is Sh4CompilationConstants.Helper.SyncSr or Sh4CompilationConstants.Helper.SyncFpscr or
            Sh4CompilationConstants.Helper.Prefetch or Sh4CompilationConstants.Helper.Illegal or
            Sh4CompilationConstants.Helper.RaiseException or Sh4CompilationConstants.Helper.Fallback or
            Sh4CompilationConstants.Helper.UpdateInterrupts or
            Sh4CompilationConstants.Helper.SynchronizeTime or
            Sh4CompilationConstants.Helper.FloatCommit32 or Sh4CompilationConstants.Helper.FloatCommit64)
            _controlCheckRequired = true;
        int before = _b.AddExit(_key, [], false);
        Dynarec.Value result = _b.Call((int)helper, arguments, type, before, out int site);
        int after = helper is Sh4CompilationConstants.Helper.UpdateInterrupts or Sh4CompilationConstants.Helper.SynchronizeTime
            ? _b.AddExit(new Dynarec.TranslationLocation(_root.Pc, _key.Mode, _key.Variant, 0), [], true,
                [new(Dynarec.LocationField.Pc, result)])
            : ResumeExit((int)helper, result);
        _b.SetCallSuccessExit(site, after);
        return result;
    }
```

Dans les constantes :

```csharp
    internal const ulong FrontendRevision = 10, StateRevision = 3, HelperRevision = 7;
```

Validation prévue : passage fonctionnel de 400 images depuis le même état, sans chauffe variable, comparaison de l’état invité et de l’image finaux ; puis FPS avec le protocole habituel de 10 s + 30 s. La cadence du passage fonctionnel n’est pas une référence FPS.

## Optimisation 4 — effacement du statut Intel sans sauvegarde redondante

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Compilation/Dynarec.Intel.cs`.

Les appelants x64 et x86 refusent déjà `ClearFloatingStatus` lorsque `GuestFloatingEnvironment` est faux (`ErrorCode.Layout`). Il n’est donc pas nécessaire d’ajouter un paramètre ni une autre API. Le mot `GuestMxcsr` conserve les contrôles chargés à l’entrée et ceux publiés par les services ; l’arithmétique ne change que les drapeaux. Le `stmxcsr` préalable peut être supprimé pendant l’effacement. Le masquage des six drapeaux et le rechargement du MXCSR sont conservés.

Remplacement complet :

```csharp
        internal void ClearFloatingStatus(int context)
        {
            // Callers require GuestFloatingEnvironment; its saved controls remain authoritative.
            Load(IntelRegisters.Accumulator, context, ContextOffsets.GuestMxcsr, sizeof(uint), false, false);
            ArithmeticImmediate(IrOp.And, IntelRegisters.Accumulator, unchecked((int)~FloatingEncoding.MxcsrStatusMask), false);
            Store(IntelRegisters.Accumulator, context, ContextOffsets.GuestMxcsr, sizeof(uint));
            FloatingControl(true, context, ContextOffsets.GuestMxcsr);
        }
```

Avant modification : vingt cas mémoire et dix cas de contrat flottant passent, dont les quatre arrondis avec/sans FTZ, le changement de contrôle par service et le rejet sans environnement flottant invité. L’essai initial du banc supposait à tort que le mode sans environnement pouvait accepter ces opérations ; le banc vérifie désormais le rejet imposé par les deux backends, sans changement de production sur ce contrat. Les résultats avant/après resteront dans `artifacts/Tests_Chips/Common/Dynarec/Results/FloatingStatus.*.Floating.json`.

## Optimisation 5 — publication du statut flottant normal

Fichiers : `Sh4.Compilation.Floating.Status.cs` et `Constants/Sh4.Compilation.Constants.cs`.

La branche native autorise seulement le statut 0/Inexact avant cet appel ; tous les autres bits déclenchent déjà le traitement protégé. L’autre appel fournit zéro. La conversion générale de cinq causes est donc remplacée par les deux positions du bit Inexact : bit 4 du statut commun vers cause FPSCR bit 12 (décalage gauche 8), et drapeau collant bit 2 (droite 2). Les anciennes causes sont effacées et les anciens drapeaux conservés comme auparavant. Les services protégés et leurs publications générales restent inchangés.

Remplacer `PublishFloatingStatus` par :

```csharp
    // Called only for status 0/Inexact; all other causes take the protected path.
    private void PublishOrdinaryFloatingStatus(Dynarec.Value status)
    {
        Dynarec.Value inexact = And(status, (uint)Dynarec.FloatingStatus.Inexact);
        Dynarec.Value previous = ContextWord(Sh4ContextLayout.Fpscr);
        ContextWord(Sh4ContextLayout.Fpscr,
            Or(And(previous, ~(0x3Fu << 12)), Or(
                Binary(Dynarec.IrOp.ShiftLeft, inexact, U(8)),
                Binary(Dynarec.IrOp.ShiftRight, inexact, U(2)))));
    }
```

Renommer les deux appels en `PublishOrdinaryFloatingStatus(status)` et `PublishOrdinaryFloatingStatus(U(0))`. Révision frontend : 10 → 11 ; formats d’état et de services inchangés.

Avant remplacement, le banc compile et exécute la méthode privée réellement utilisée par le frontend pour 4 096 combinaisons (deux statuts autorisés × 64 causes antérieures × 32 drapeaux antérieurs), en vérifiant aussi les autres bits conservés. Toutes passent ; image native du contrôle : 180 octets. La comparaison après portera sur les mêmes résultats, puis sur l’état et l’image machine après 400 images.


