# Z80 - execution par blocs d instructions

## Portee

Lot commence apres le commit 86f629501d. Seul le frontend Z80 Instruction utilise par la Master System est concerne. Common/Dynarec et les boards ne changent pas. Les corrections precedentes sont conservees dans ce commit Git.

Le modele de reference est Z80X64Block.Compile au commit ae54dc7f9c : jusqu a 16 instructions, verification du PC, des opcodes, des interruptions et de la cible de cycles entre les instructions, puis chainage natif.

## Plan

- [x] Configurer les blocs du Z80.
  - [x] Modifier Constants/Z80.Compilation.Constants.cs, Services/Execution/Dynarec/Z80.Dynarec.Control.cs et Z80.Dynarec.State.cs : plafond initial 16, reglage public du plafond, cible native et ratio inclus dans la cle.
- [x] Compiler et executer plusieurs instructions dans une region.
  - [x] Modifier Z80.Compilation.Builder.cs, Compiler.cs, Base.cs, Indexed.cs et Z80.Dynarec.Frontend.cs ; creer Z80.Compilation.Instructions.cs : acquisition et corps regroupes, cycles natifs, conditions dans la region, verifications des opcodes et frontieres.
- [x] Completer le bilan.
  - [x] Ecrire ici les modifications effectives, les limites et les validations restantes.

Les anciens et nouveaux codes sont ajoutes avant chaque modification des sources. Les mesures de taille de bloc et les tests seront lances sur instruction de l utilisateur.

## Cible de cycles accessible au code natif

Fichier : src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Constants/Z80.Compilation.Constants.cs

### Code remplace
~~~csharp
WindowReady, MemoryValue, Count
~~~

### Nouveau code
~~~csharp
WindowReady, MemoryValue, Target, Count
~~~

## Plafond initial et identite du ratio

Fichier : src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Constants/Z80.Compilation.Constants.cs

### Code remplace
~~~csharp
    internal const int MaximumBindings = 16384;
~~~

### Nouveau code
~~~csharp
    internal const int MaximumBindings = 16384;
    internal const int DefaultBlockInstructions = 16;
    internal const int CycleRatioShift = 5;
    internal const int CycleShiftMask = 31;
~~~

## Revision du compilateur par blocs

Fichier : src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Constants/Z80.Compilation.Constants.cs

### Code remplace
~~~csharp
FrontendRevision = 3;
~~~

### Nouveau code
~~~csharp
FrontendRevision = 4;
~~~

## Revision de l etat natif

Fichier : src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Constants/Z80.Compilation.Constants.cs

### Code remplace
~~~csharp
StateRevision = 2;
~~~

### Nouveau code
~~~csharp
StateRevision = 3;
~~~

## Reglage du plafond par l API du Z80

Fichier : src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.Dynarec.Control.cs

### Code remplace
~~~csharp
    private bool _portableDisposePending;
~~~

### Nouveau code
~~~csharp
    private bool _portableDisposePending;
    private int _nativeBlockInstructionLimit = Z80InstructionCompilationConstants.DefaultBlockInstructions;

    /// <summary>Maximum guest instructions compiled into one native region.</summary>
    public int NativeBlockInstructionLimit
    {
        get => _nativeBlockInstructionLimit;
        set
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(value, 1);
            ObjectDisposedException.ThrowIf(_portableDisposed || _portableDisposePending, this);
            if (value == _nativeBlockInstructionLimit) return;
            ReleaseExecutionResources();
            _nativeBlockInstructionLimit = value;
        }
    }
~~~

## Identite des couts compiles

Fichier : src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.Dynarec.State.cs

### Code remplace
~~~csharp
    private ulong PortableMode
~~~

### Nouveau code
~~~csharp
    private ulong PortableVariant => (_cycleRatio << Z80InstructionCompilationConstants.CycleRatioShift)
        | checked((uint)_cycleShift);

    private ulong PortableMode
~~~

## Publication de la cible et de la configuration

Fichier : src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.Dynarec.State.cs

### Code remplace
~~~csharp
        words[offset] = words[offset + 1] = 0;
        return new(unchecked((uint)PCD), mode, 0, 0);
~~~

### Nouveau code
~~~csharp
        ulong variant = PortableVariant;
        words[offset] = (uint)variant;
        words[offset + 1] = (uint)(variant >> Z80InstructionCompilationConstants.StateBits);
        words[(int)Z80InstructionCompilationConstants.Word.Target] = _portableTarget;
        return new(unchecked((uint)PCD), mode, variant, 0);
~~~

## Selection des opcodes captures

Fichier : src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.Compilation.Builder.cs

### Code remplace
~~~csharp
            private byte Opcode => (byte)(_key.Mode >> Z80InstructionCompilationConstants.OpcodeKeyShift);
            private Z80InstructionCompilationConstants.Page Page => (Z80InstructionCompilationConstants.Page)(byte)(_key.Mode >> Z80InstructionCompilationConstants.PageKeyShift);

            internal InstructionEmitter(Dynarec.TranslationLocation key)
~~~

### Nouveau code
~~~csharp
            private byte Opcode => _instructionBlock ? _capturedOpcode
                : (byte)(_key.Mode >> Z80InstructionCompilationConstants.OpcodeKeyShift);
            private Z80InstructionCompilationConstants.Page Page => _instructionBlock ? _capturedPage
                : (Z80InstructionCompilationConstants.Page)(byte)(_key.Mode >> Z80InstructionCompilationConstants.PageKeyShift);

            internal InstructionEmitter(Dynarec.TranslationLocation key, CpuZ80<TBus> cpu)
~~~

## Contexte utilise uniquement pendant la traduction

Fichier : src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.Compilation.Builder.cs

### Code remplace
~~~csharp
                _key = key;
~~~

### Nouveau code
~~~csharp
                _key = key;
                _translationCpu = cpu;
~~~

## Progression de la capture pour les arguments

Fichier : src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.Compilation.Builder.cs

### Code remplace
~~~csharp
                Dynarec.Value address = Load(Z80InstructionCompilationConstants.Word.Pc);
~~~

### Nouveau code
~~~csharp
                if (_instructionBlock) _captureAddress = (_captureAddress + 1) & Z80InstructionCompilationConstants.WordMask;
                Dynarec.Value address = Load(Z80InstructionCompilationConstants.Word.Pc);
~~~

## Progression de deux octets pour les arguments mots

Fichier : src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.Compilation.Builder.cs

### Code remplace
~~~csharp
                PairWord(Z80InstructionCompilationConstants.Word.Pc, Add(PairWord(Z80InstructionCompilationConstants.Word.Pc), Const(sizeof(ushort))));
~~~

### Nouveau code
~~~csharp
                if (_instructionBlock) _captureAddress = (_captureAddress + sizeof(ushort)) & Z80InstructionCompilationConstants.WordMask;
                PairWord(Z80InstructionCompilationConstants.Word.Pc, Add(PairWord(Z80InstructionCompilationConstants.Word.Pc), Const(sizeof(ushort))));
~~~

## Cycles connus a la compilation sans callback Charge

Fichier : src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.Compilation.Builder.cs

### Code remplace
~~~csharp
            private void Charge(int table, int opcode, Dynarec.Value? enabled = null)
                => Call(Z80InstructionCompilationConstants.ChargeHelper, [Const(checked((uint)table)), Const(checked((uint)opcode)), enabled ?? Const(1)]);
~~~

### Nouveau code
~~~csharp
            private void Charge(int table, int opcode, Dynarec.Value? enabled = null)
            {
                int[] clocks = table switch
                {
                    0 => _translationCpu.cc_op,
                    1 => _translationCpu.cc_cb,
                    2 => _translationCpu.cc_ed,
                    3 => _translationCpu.cc_xy,
                    4 => _translationCpu.cc_xycb,
                    Z80InstructionCompilationConstants.ExtraTable => _translationCpu.cc_ex,
                    _ => throw new InvalidOperationException(Z80InstructionCompilationConstants.StateError)
                };
                ulong ratio = _key.Variant >> Z80InstructionCompilationConstants.CycleRatioShift;
                int shift = (int)(_key.Variant & Z80InstructionCompilationConstants.CycleShiftMask);
                uint cost = unchecked((uint)((uint)clocks[opcode] * ratio >> shift));
                if (cost == 0) return;
                Dynarec.Value increment = enabled is { } condition
                    ? Choose(NonZero(condition), Const(cost), Const(0)) : Const(cost);
                Store(Z80InstructionCompilationConstants.Word.Cycles,
                    Add(Load(Z80InstructionCompilationConstants.Word.Cycles), increment));
            }
~~~

## Lecture de l opcode de reference sans effet de bus

Fichier : src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.Compilation.Builder.cs

### Code remplace
~~~csharp
                if (refresh) Refresh();
                Dynarec.Value opcode = opcodeFetch ? FetchOpcode() : Argument();
~~~

### Nouveau code
~~~csharp
                byte expected = 0;
                bool captured = _instructionBlock && TryCaptureOpcode(out expected);
                if (refresh) Refresh();
                Dynarec.Value opcode = opcodeFetch ? FetchOpcode() : Argument();
~~~

## Verification des opcodes et reprise de l opcode reel

Fichier : src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.Compilation.Builder.cs

### Code remplace
~~~csharp
                Store(Z80InstructionCompilationConstants.Word.Continuation, Const((uint)Z80InstructionCompilationConstants.Stage.Execute));
            }
            private int Destination()
~~~

### Nouveau code
~~~csharp
                Store(Z80InstructionCompilationConstants.Word.Continuation, Const((uint)Z80InstructionCompilationConstants.Stage.Execute));
                if (_instructionBlock)
                {
                    _capturedOpcode = expected;
                    _capturedPage = page;
                    _captureAvailable = captured;
                    _captureIndexedBits = false;
                    if (captured)
                        Guard(NotBool(Equal(opcode, Const(expected))), Destination(), Dynarec.ExitReason.None);
                }
            }
            private int Destination(bool committed = true)
~~~

## Domaine de destination avec configuration des cycles

Fichier : src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.Compilation.Builder.cs

### Code remplace
~~~csharp
return _b.AddExit(new(0, 0, 0, 0), [], true,
~~~

### Nouveau code
~~~csharp
return _b.AddExit(new(0, 0, _key.Variant, 0), [], committed,
~~~

## Configuration effective dans les sorties

Fichier : src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.Compilation.Builder.cs

### Code remplace
~~~csharp
                    new(Dynarec.LocationField.Mode, Unary(Dynarec.IrOp.ZeroExtend, mode, Dynarec.DataType.I64))
~~~

### Nouveau code
~~~csharp
                    new(Dynarec.LocationField.Mode, Unary(Dynarec.IrOp.ZeroExtend, mode, Dynarec.DataType.I64)),
                    new(Dynarec.LocationField.Variant,
                        _b.Emit(Dynarec.IrOp.LoadState, Dynarec.DataType.I64,
                            auxiliary: Field(Z80InstructionCompilationConstants.VariantOffset)))
~~~

## Snapshots avant effet au point courant

Fichier : src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.Compilation.Builder.cs

### Code remplace
~~~csharp
_b.AddExit(_key, [], false)
~~~

### Nouveau code
~~~csharp
Destination(false)
~~~

## Snapshots apres effet au point courant

Fichier : src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.Compilation.Builder.cs

### Code remplace
~~~csharp
_b.AddExit(_key, [], true)
~~~

### Nouveau code
~~~csharp
Destination()
~~~

## Appels et retours conditionnels traites dans le bloc

Fichier : src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.Compilation.Builder.cs

### Code remplace
~~~csharp
            private void Taken(Dynarec.Value condition)
            {
~~~

### Nouveau code
~~~csharp
            private void Taken(Dynarec.Value condition)
            {
                if (_instructionBlock)
                {
                    BeginIf(condition);
                    EmitConditionalTaken();
                    EndIf();
                    return;
                }
~~~

## Traduction avec les tables de la bonne instance Z80

Fichier : src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.Compilation.Compiler.cs

### Code remplace
~~~csharp
        private static Dynarec.IrRegion CompileContinuation(Dynarec.TranslationLocation key) => new InstructionEmitter(key).Compile();
~~~

### Nouveau code
~~~csharp
        private Dynarec.IrRegion CompileContinuation(Dynarec.TranslationLocation key) => new InstructionEmitter(key, _cpu).Compile();
~~~

## Resultat de la traduction d une page

Fichier : src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.Compilation.Compiler.cs

### Code remplace
~~~csharp
            private void EmitPage()
~~~

### Nouveau code
~~~csharp
            private bool EmitPage()
~~~

## Indiquer la fin d une instruction

Fichier : src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.Compilation.Compiler.cs

### Code remplace
~~~csharp
                if (complete) Finish();
~~~

### Nouveau code
~~~csharp
                if (complete) Finish();
                return complete;
~~~

## Choix du bloc pour les entrees de debut d instruction

Fichier : src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.Compilation.Compiler.cs

### Code remplace
~~~csharp
            internal Dynarec.IrRegion Compile()
            {
~~~

### Nouveau code
~~~csharp
            internal Dynarec.IrRegion Compile()
            {
                if ((Z80InstructionCompilationConstants.Stage)(byte)_key.Mode ==
                    Z80InstructionCompilationConstants.Stage.Boundary)
                {
                    _captureAddress = (uint)_key.Pc;
                    if (TryCaptureOpcode(out _)) return CompileInstructionBlock();
                }
~~~

## Cle courante du frontend

Fichier : src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.Dynarec.Frontend.cs

### Code remplace
~~~csharp
=> new(_cpu.PortableWords[(int)Z80InstructionCompilationConstants.Word.Pc], _cpu.PortableMode, 0, 0);
~~~

### Nouveau code
~~~csharp
=> new(_cpu.PortableWords[(int)Z80InstructionCompilationConstants.Word.Pc], _cpu.PortableMode, _cpu.PortableVariant, 0);
~~~

## Arret cooperatif visible a la prochaine frontiere native

Fichier : src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.Dynarec.Frontend.cs

### Code remplace
~~~csharp
            _cpu._portableTarget = _cpu.Cycles;
~~~

### Nouveau code
~~~csharp
            _cpu._portableTarget = _cpu.Cycles;
            _cpu.PortableWords[(int)Z80InstructionCompilationConstants.Word.Target] = _cpu._portableTarget;
~~~

## Branchements relatifs conditionnels dans la region

Fichier : src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.Compilation.Base.cs

### Code remplace
~~~csharp
            private void ConditionalRelative(Dynarec.Value condition)
            {
                Taken(condition);
~~~

### Nouveau code
~~~csharp
            private void ConditionalRelative(Dynarec.Value condition)
            {
                if (_instructionBlock)
                {
                    Dynarec.Value displacement = SignedByte(Argument());
                    BeginIf(condition);
                    PairWord(Z80InstructionCompilationConstants.Word.Pc,
                        Add(PairWord(Z80InstructionCompilationConstants.Word.Pc), displacement));
                    PairWord(Z80InstructionCompilationConstants.Word.Wz,
                        PairWord(Z80InstructionCompilationConstants.Word.Pc));
                    Extra(Opcode);
                    EndIf();
                    return;
                }
                Taken(condition);
~~~

## Continuation des instructions DD CB et FD CB dans le bloc

Fichier : src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.Compilation.Indexed.cs

### Code remplace
~~~csharp
                        Store(Z80InstructionCompilationConstants.Word.Continuation, Const((uint)Z80InstructionCompilationConstants.Stage.IndexedBits));
~~~

### Nouveau code
~~~csharp
                        Store(Z80InstructionCompilationConstants.Word.Continuation, Const((uint)Z80InstructionCompilationConstants.Stage.IndexedBits));
                        if (_instructionBlock) _captureIndexedBits = true;
~~~

## Capture des arguments mots - progression totale de deux octets

Fichier : src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.Compilation.Builder.cs

### Code remplace
~~~csharp
            private Dynarec.Value ArgumentWord()
            {
                if (_instructionBlock) _captureAddress = (_captureAddress + 1) & Z80InstructionCompilationConstants.WordMask;
~~~

### Nouveau code
~~~csharp
            private Dynarec.Value ArgumentWord()
            {
~~~

## Compilation multi-instructions - nouveau fichier

Fichier : src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.Compilation.Instructions.cs

~~~csharp
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Z80InstructionCompilationConstants = RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction.Z80InstructionCompilationConstants;

namespace RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction;

public sealed partial class CpuZ80<TBus> where TBus : class, ICpuZ80Bus
{
    private sealed unsafe partial class PortableFrontend
    {
        private sealed partial class InstructionEmitter
        {
            private readonly CpuZ80<TBus> _translationCpu;
            private bool _instructionBlock, _captureAvailable, _captureIndexedBits;
            private uint _captureAddress;
            private byte _capturedOpcode;
            private Z80InstructionCompilationConstants.Page _capturedPage;

            private bool TryCaptureOpcode(out byte opcode)
            {
                int page = (int)(_captureAddress >> Z80InstructionCompilationConstants.WindowPageShift);
                int offset = (int)(_captureAddress & (Z80InstructionCompilationConstants.WindowPageBytes - 1));
                if ((uint)page < (uint)_translationCpu._readMap.Length)
                {
                    ReadOnlySpan<byte> view = _translationCpu._readMap[page].Span;
                    if ((uint)offset < (uint)view.Length)
                    {
                        opcode = view[offset];
                        return true;
                    }
                }
                opcode = 0;
                return false;
            }

            private void InstructionBoundary(uint address)
            {
                Guard(NotBool(Bin(Dynarec.IrOp.LessUnsigned,
                        Load(Z80InstructionCompilationConstants.Word.Cycles),
                        Load(Z80InstructionCompilationConstants.Word.Target))),
                    Destination(), Dynarec.ExitReason.Stop);

                Dynarec.Value interrupt = Bin(Dynarec.IrOp.And,
                    NonZero(Load(Z80InstructionCompilationConstants.Word.IrqState)),
                    Bin(Dynarec.IrOp.And,
                        NonZero(Load(Z80InstructionCompilationConstants.Word.Iff1)),
                        NotBool(NonZero(Load(Z80InstructionCompilationConstants.Word.AfterEi)))));
                BeginIf(interrupt);
                Dynarec.Value status = CallValue(Z80InstructionCompilationConstants.BeforeHelper, []);
                Guard(Equal(status, Const(Z80InstructionCompilationConstants.BoundaryConsumed)),
                    Destination(), Dynarec.ExitReason.Stop);
                EndIf();

                Guard(NotBool(Equal(PairWord(Z80InstructionCompilationConstants.Word.Pc), Const(address))),
                    Destination(), Dynarec.ExitReason.None);
                Dynarec.Value variant = _b.Emit(Dynarec.IrOp.LoadState, Dynarec.DataType.I64,
                    auxiliary: Field(Z80InstructionCompilationConstants.VariantOffset));
                Guard(NotBool(_b.Emit(Dynarec.IrOp.Equal, Dynarec.DataType.I32,
                        variant, _b.Constant(Dynarec.DataType.I64, _key.Variant))),
                    Destination(), Dynarec.ExitReason.None);
                Store(Z80InstructionCompilationConstants.Word.AfterEi, Const(0));
            }

            private Dynarec.IrRegion CompileInstructionBlock()
            {
                _instructionBlock = true;
                int limit = _translationCpu._nativeBlockInstructionLimit;
                for (int instruction = 0; instruction < limit; instruction++)
                {
                    uint address = _captureAddress;
                    InstructionBoundary(address);
                    Acquire(Z80InstructionCompilationConstants.Page.Base, true);

                    bool complete = false;
                    // Bound long prefix streams without discarding the acquired continuation.
                    for (int part = 0; _captureAvailable && part < limit; part++)
                    {
                        complete = EmitPage();
                        if (complete) break;
                        if (_captureIndexedBits)
                            Acquire(Z80InstructionCompilationConstants.Page.IndexedCb, false, opcodeFetch: false);
                    }
                    if (!complete || !TryCaptureOpcode(out _)) break;
                }

                ChargeContinuation();
                _b.Exit(Dynarec.ExitReason.None, Destination());
                // Captured opcodes are checked at each actual fetch. Operands remain live reads.
                _b.AddDependency(new(Z80InstructionCompilationConstants.CodeSpace, _key.Pc, 1, _key.Mode));
                return _b.Finish(_entry);
            }
        }
    }
}
~~~

## Snapshots des helpers sans valeurs calculees apres l appel

Fichier : src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.Compilation.Builder.cs

### Code remplace
~~~csharp
                Dynarec.Value result = _b.Call(helper, arguments, type, Destination(false), out int site);
                _b.SetCallSuccessExit(site, Destination());
~~~

### Nouveau code
~~~csharp
                Dynarec.Value result = _b.Call(helper, arguments, type, EffectExit(false), out int site);
                _b.SetCallSuccessExit(site, EffectExit(true));
~~~

## Snapshot des lectures et ecritures sans calcul intermediaire

Fichier : src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.Compilation.Builder.cs

### Code remplace
~~~csharp
(ulong)Destination(false)
~~~

### Nouveau code
~~~csharp
(ulong)EffectExit(false)
~~~

## Snapshot apres acces memoire sans calcul intermediaire

Fichier : src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.Compilation.Builder.cs

### Code remplace
~~~csharp
(ulong)Destination()
~~~

### Nouveau code
~~~csharp
(ulong)EffectExit(true)
~~~

## Initialisation du point des helpers

Fichier : src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.Compilation.Builder.cs

### Code remplace
~~~csharp
                _translationCpu = cpu;
~~~

### Nouveau code
~~~csharp
                _translationCpu = cpu;
                _effectLocation = key;
~~~

## Point statique de la recette courante

Fichier : src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.Compilation.Builder.cs

### Code remplace
~~~csharp
                    _captureIndexedBits = false;
                    if (captured)
~~~

### Nouveau code
~~~csharp
                    _captureIndexedBits = false;
                    if (captured)
                        _effectLocation = new(_captureAddress,
                            (uint)Z80InstructionCompilationConstants.Stage.Execute |
                            ((ulong)page << Z80InstructionCompilationConstants.PageKeyShift) |
                            ((ulong)expected << Z80InstructionCompilationConstants.OpcodeKeyShift),
                            _key.Variant, 0);
                    if (captured)
~~~

## Snapshots statiques sans recopie de registres

Fichier : src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.Compilation.Instructions.cs

### Code remplace
~~~csharp
            private uint _captureAddress;
~~~

### Nouveau code
~~~csharp
            private uint _captureAddress;
            private Dynarec.TranslationLocation _effectLocation;

            private int EffectExit(bool committed)
                => _b.AddExit(_effectLocation, [], committed);
~~~

## Frontiere propre a chaque instruction

Fichier : src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.Compilation.Instructions.cs

### Code remplace
~~~csharp
            private void InstructionBoundary(uint address)
            {
~~~

### Nouveau code
~~~csharp
            private void InstructionBoundary(uint address)
            {
                _effectLocation = new(address,
                    (ulong)Z80InstructionCompilationConstants.Stage.Boundary, _key.Variant, 0);
~~~

## Bilan du code applique

- Le frontend Z80 Instruction compile une region contenant jusqu a NativeBlockInstructionLimit instructions completes ; valeur initiale 16 comme dans Z80X64Block historique. Le setter public change le plafond et libere les anciens blocs sur leur proprietaire. Les valeurs 8/16/32/64/128 pourront etre comparees ulterieurement.
- Les acquisitions et corps des instructions des pages Base, CB, ED, IX, IY et IndexedCB sont regroupes. Une chaine de prefixes tres longue conserve une continuation valide au lieu de generer une region sans borne.
- Les appels conditionnels, retours conditionnels et branchements relatifs conditionnels sont emis dans la region. Une modification effective du PC termine le parcours sequentiel au prochain controle ; la sortie utilise le dispatch natif existant.
- Le helper Charge ne figure plus dans le code emis : les couts viennent des tables de la bonne instance et sont connus a la traduction, avec le meme calcul ratio/decalage. Le ratio fait partie de la cle pour ne pas reutiliser un bloc compile avec d autres couts.
- Les frontieres verifient en natif la cible de cycles, le PC et les conditions IRQ/IFF1/AfterEi. Before n est appele que lorsqu une interruption peut effectivement etre acceptee. Les services de bus et d E/S existants restent utilises lorsque necessaires.
- Chaque opcode acquis est compare a sa valeur capturee avant d executer sa traduction. Un opcode different reprend sa recette reelle avec le PC et les champs deja acquis. Les arguments sont lus pendant l execution ; ils ne sont pas figes a la compilation.
- Les changements de banque gardent le controle WindowReady et les routes de lecture existantes. Les snapshots des acces memoire restent statiques pour ne pas ajouter de calculs de destination au chemin normal.
- Le bloc garde des sorties verifiees aux frontieres. La demande de fermeture met egalement a jour la cible native.
- Toutes les modifications de production de ce lot sont dans CPU/Zilog/Z80/Instruction. Aucune modification du moteur Common ni des machines.
- Validation FPS Master System Blocs 16 autorisee : build Debug reussi, 0 erreur ; avertissement NU1900 concernant l acces au service de vulnerabilites NuGet. Les resultats sont inscrits ci-dessous au fur et a mesure.

## Validation FPS Master System - Blocs 16

Meme scene Space Harrier et etat de reference ; chauffe 10 s, mesure 30 s. Binaires reconstruits dans Current, code Z80 du worktree au-dessus de 86f629501d. Chaque passage renseigne aussi la ligne Blocs 16 du tableau general.

| Configuration | Interpreteur FPS | Dynarec FPS |
|---|---:|---:|
| Debug | 435.714 | 0.381 |
| DebugOptimized | — | — |
| Release | — | — |

## Diagnostic de la cle rejetee pendant la chauffe

Fichier : src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.Dynarec.Frontend.cs

### Code remplace
~~~csharp
            if (location != StateLocation()) throw new InvalidOperationException(Z80InstructionCompilationConstants.StateError);
~~~

### Nouveau code
~~~csharp
            if (location != StateLocation())
                throw new InvalidOperationException(
                    $"{Z80InstructionCompilationConstants.StateError} Requested={location}; State={StateLocation()}");
~~~

## Detail des champs internes de la cle rejetee

Fichier : src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.Dynarec.Frontend.cs

### Code remplace
~~~csharp
            if (location != StateLocation())
                throw new InvalidOperationException(
                    $"{Z80InstructionCompilationConstants.StateError} Requested={location}; State={StateLocation()}");
~~~

### Nouveau code
~~~csharp
            Dynarec.TranslationLocation actual = StateLocation();
            if (location != actual)
                throw new InvalidOperationException(
                    $"{Z80InstructionCompilationConstants.StateError} Requested={location.Pc:X}/{location.Mode:X}/{location.Variant:X}/{location.MemoryView:X}/{location.Continuation:X}; State={actual.Pc:X}/{actual.Mode:X}/{actual.Variant:X}/{actual.MemoryView:X}/{actual.Continuation:X}");
~~~

## Domaine de dispatch stable entre les helpers d un bloc

Fichier : src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.Dynarec.Services.cs

### Code remplace
~~~csharp
            try { context->Location = _cpu.ExportPortable(); }
            finally { if (refresh) RefreshWindows(); }
~~~

### Nouveau code
~~~csharp
            try
            {
                Dynarec.TranslationLocation entry = context->Location;
                Dynarec.TranslationLocation current = _cpu.ExportPortable();
                // A helper inside a region must not replace its dispatch domain
                // with the instruction's temporary acquisition/execution phase.
                context->Location = new(current.Pc, entry.Mode, entry.Variant,
                    entry.MemoryView, entry.Continuation);
            }
            finally { if (refresh) RefreshWindows(); }
~~~

Defaut observe pendant la chauffe : sortie demandee 17B/DB0001 alors que l etat etait deja 17B/0. AfterService publiait la phase temporaire Execute dans le contexte de dispatch d une region Boundary. La correction conserve le domaine de la region pendant les helpers ; les sorties de la region publient la destination effective. Common reste inchange.

Debug dynarec : 12 images en 31,511 s, soit 0,381 FPS. Regression constatee ; cette implementation par blocs ne constitue pas une optimisation validee. Le scenario initial et les empreintes video/CPU correspondent au passage interpreteur. La cause du temps perdu n est pas etablie par ce relevé FPS.

## Selection explicite du mode sans regroupement

Fichier : src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.Dynarec.Control.cs

### Code remplace
~~~csharp
    /// <summary>Maximum guest instructions compiled into one native region.</summary>
~~~

### Nouveau code
~~~csharp
    /// <summary>Maximum guest instructions per native region; zero retains instruction continuations.</summary>
~~~

## Plafond zero pour le test sans regroupement

Fichier : src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.Dynarec.Control.cs

### Code remplace
~~~csharp
            ArgumentOutOfRangeException.ThrowIfLessThan(value, 1);
~~~

### Nouveau code
~~~csharp
            ArgumentOutOfRangeException.ThrowIfNegative(value);
~~~

## Selection des continuations existantes lorsque le plafond est zero

Fichier : src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.Compilation.Compiler.cs

### Code remplace
~~~csharp
                if ((Z80InstructionCompilationConstants.Stage)(byte)_key.Mode ==
                    Z80InstructionCompilationConstants.Stage.Boundary)
~~~

### Nouveau code
~~~csharp
                if (_translationCpu._nativeBlockInstructionLimit != 0 &&
                    (Z80InstructionCompilationConstants.Stage)(byte)_key.Mode ==
                    Z80InstructionCompilationConstants.Stage.Boundary)
~~~

## Diagnostic de la regression puis comparaison demandee

Huit trames sur l etat Space Harrier : 221578196 ticks dans le Z80, dont 203758381 ticks de traduction/compilation/publication, soit 91,96 %. Les publications passent de 74 a la premiere trame a 749 a la huitieme, pour 411 adresses distinctes et 411 cles suivies cote frontend. Aucune invalidation demandee par le frontend. Ces compteurs montrent une forte recompilation : la baisse ne peut pas etre presentee comme le simple cout d execution de 16 instructions natives.

Le code de capture ajoute par ce lot continue aussi apres les sauts et retours, puis coupe le chemin execute par verification du PC. Il compile ainsi des queues qui ne seront pas parcourues apres un saut inconditionnel ; cela augmente inutilement la taille des regions. Cette cause visible dans le code doit etre corrigee apres la comparaison demandee sans regroupement / blocs de 1.

L instrumentation provisoire de huit trames a ete retiree du banc apres collecte. La comparaison suivante garde le dynarec actif dans les deux cas : plafond zero = continuations existantes sans regroupement ; plafond un = acquisition et execution regroupees pour une instruction. Les cycles natifs et les corrections de domaine sont identiques dans les deux cas.

| Debug dynarec | FPS |
|---|---:|
| Sans regroupement | 64.380 |
| Blocs de 1 | 304.294 |

Comparaison demandee terminee sur le meme build : 64,380 FPS sans regroupement ; 304,294 FPS avec un plafond de 1, soit x4,73. Les empreintes de l etat, de la scene initiale, du CPU et de la DLL Chips sont identiques entre ces deux passages. Cette comparaison montre que le regroupement acquisition/execution seul ne reproduit pas l effondrement observe avec 16 ; elle ne mesure pas encore le correctif des fins de bloc qui suit.

## Fin des captures aux frontieres de controle du Z80 historique

Fichier : src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.Compilation.Instructions.cs

### Code remplace
~~~csharp
            private Z80InstructionCompilationConstants.Page _capturedPage;
~~~

### Nouveau code
~~~csharp
            private Z80InstructionCompilationConstants.Page _capturedPage;
            private static readonly bool[] BlockEndOpcodes = CreateBlockEndOpcodes();

            private static bool[] CreateBlockEndOpcodes()
            {
                var table = new bool[byte.MaxValue + 1];
                for (int opcode = 0; opcode < table.Length; opcode++)
                {
                    // Same control-flow boundaries as the original Z80NativeInstruction.EndsBlock.
                    table[opcode] = opcode == 0x76 || (opcode & 0xE7) == 0x20 ||
                        opcode is 0x10 or 0x18 ||
                        opcode >= 0xC0 && ((opcode & 7) is 0 or 2 or 4 or 7 ||
                            opcode is 0xC3 or 0xC9 or 0xCD or 0xE9);
                }
                return table;
            }

            private bool EndsInstructionBlock
                => _capturedPage == Z80InstructionCompilationConstants.Page.Ed ||
                    _capturedPage is not (Z80InstructionCompilationConstants.Page.Cb or
                        Z80InstructionCompilationConstants.Page.IndexedCb) &&
                    BlockEndOpcodes[_capturedOpcode];
~~~

## Ne pas traduire les queues apres saut retour ou HALT

Fichier : src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.Compilation.Instructions.cs

### Code remplace
~~~csharp
                    if (!complete || !TryCaptureOpcode(out _)) break;
~~~

### Nouveau code
~~~csharp
                    if (!complete || EndsInstructionBlock || !TryCaptureOpcode(out _)) break;
~~~

## Correction des fins de bloc appliquee

La capture se termine maintenant aux frontieres de controle du Z80 historique : sauts, appels, retours, HALT et pages ED. La classification est une table de donnees construite une seule fois ; aucun nouveau helper dans le chemin execute. Les branches conditionnelles restent calculees dans la region, puis leur destination est chainee par le moteur existant.

Compilation Chips Debug apres correction : 0 erreur, 0 avertissement, 6,18 s. Cette correction est appliquee et compilee ; son effet avec 16 instructions n a pas encore ete mesure. Les valeurs 0,381 / 64,380 / 304,294 restent celles des codes effectivement testes avant cette correction et ne doivent pas lui etre attribuees.

## Mesures apres correction des fins de bloc

Debug dynarec, meme DLL Chips pour les trois plafonds, meme etat Space Harrier, chauffe 10 s et mesure 30 s. La valeur precedente Blocs 16 de 0,381 FPS correspond au code avant cette correction ; le tableau general recevra la nouvelle mesure.

| Plafond | FPS apres correction |
|---|---:|
| 4 | 50.764 |
| 8 | 16.777 |
| 16 | 8.964 |

Les trois passages apres correction sont termines : 4 = 50,764 FPS ; 8 = 16,777 FPS ; 16 = 8,964 FPS. Les trois resultats enregistrent la meme empreinte Chips CBB6A899D59B1A969CD27F8C6661A694C014F426E99041968065B74DC1E002C9 ainsi que les memes empreintes initiales CPU/video, media, firmware et etat.

La correction des fins de bloc ne suffit pas : la regression augmente avec le plafond. La valeur de 8,964 remplace 0,381 dans la ligne Blocs 16 du tableau general ; la valeur anterieure reste conservee ici. Aucun autre changement de production pendant ces trois mesures.

## Sans regroupement et bloc de 1 - meme chemin de compilation

Fichier : src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.Compilation.Compiler.cs

### Code remplace
~~~csharp
                if (_translationCpu._nativeBlockInstructionLimit != 0 &&
                    (Z80InstructionCompilationConstants.Stage)(byte)_key.Mode ==
                    Z80InstructionCompilationConstants.Stage.Boundary)
~~~

### Nouveau code
~~~csharp
                if ((Z80InstructionCompilationConstants.Stage)(byte)_key.Mode ==
                    Z80InstructionCompilationConstants.Stage.Boundary)
~~~

## Zero signifie une instruction sans regroupement

Fichier : src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.Compilation.Instructions.cs

### Code remplace
~~~csharp
                int limit = _translationCpu._nativeBlockInstructionLimit;
~~~

### Nouveau code
~~~csharp
                int limit = Math.Max(1, _translationCpu._nativeBlockInstructionLimit);
~~~

## Contrat public du mode sans regroupement

Fichier : src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.Dynarec.Control.cs

### Code remplace
~~~csharp
    /// <summary>Maximum guest instructions per native region; zero retains instruction continuations.</summary>
~~~

### Nouveau code
~~~csharp
    /// <summary>Maximum guest instructions per native region; zero uses the same single-instruction path as one.</summary>
~~~

## Bilan - chemin unique sans regroupement et plafond 1

La valeur zero ne selectionne plus le chemin par phases. Zero et un passent tous deux par CompileInstructionBlock avec la meme limite effective de 1 : memes controles, memes acquisitions, memes calculs natifs, memes helpers et memes sorties. La normalisation intervient pendant la compilation, sans branche supplementaire dans le code natif execute.

La mesure historique Sans blocs = 64,380 FPS concernait l ancien chemin separe Boundary/Execute ; elle ne mesure pas ce chemin unifie. Les valeurs 0 et 1 doivent maintenant produire le meme code de region a contexte identique. Leur egalite de debit reste a mesurer si demande ; aucun nouveau build ou test lance pour cette modification. Le chemin mesure a 304,294 FPS reste la base utilisee.

## Pourquoi le cout augmente-t-il avec plusieurs instructions ?

### Ou le moteur commun ajoute-t-il du travail qui grossit avec la region ?

Le chemin x64 est : NativeRuntime.Install -> RegionOptimizer.Optimize -> ControlFlow et verification des valeurs -> RegisterAllocation -> emission x64 -> PublishWithCapacityRecovery. Une reutilisation de binding ne repasse pas par ce chemin. Son cout devient repetitif lorsqu un binding doit etre reconstruit.

Constats statiques dans Common :
1. RegionOptimizer.Optimize construit ControlFlow avant ses transformations puis le reconstruit a la fin ; X64Backend.Compile le reconstruit et reverifie encore immediatement apres. Les transformations actuelles gardent les memes terminaux et les memes aretes. Le calcul du meme graphe est donc repete trois fois.
2. ControlFlow alloue une matrice bool[B][B] pour B blocs IR et parcourt les couples bloc/candidat jusqu a stabilisation. Quand B augmente, ce travail n est pas simplement proportionnel au nombre d instructions invitees.
3. RegisterAllocation exclut explicitement IrOp.Constant de candidates, mais Clique et Conflict construisent quand meme des conflits impliquant ces constantes. Ces aretes ne peuvent pas servir a attribuer un registre : les constantes ne sont jamais candidates. C est du travail et du stockage inutiles dans le compilateur.
4. Clique parcourt toutes les paires ordonnees de valeurs vivantes apres chaque instruction IR, puis ignore la moitie via a < b. Les ensembles de conflits recoivent les memes aretes repetitivement.
5. Le pliage de constantes conserve block.Terminal sans enlever une branche devenue constante. RemoveDeadValues retire des valeurs mais garde tous les blocs. Les branches inutiles continuent donc a etre analysees et emises.
6. La recuperation de capacite retire un binding lorsque la publication echoue avec Capacity. Le SharedCodeCache libere son image lorsque sa derniere reference disparait ; son prochain besoin peut relancer toute la compilation. L occupation du cache peut ainsi amplifier les couts precedents. La part exacte de chaque mecanisme n est pas fournie par les FPS.

### Qu est-ce qui amplifie ces couts dans le frontend ?

InstructionBoundary est emis a chaque instruction invitee. Guard cree deux blocs IR ; BeginIf en cree deux autres. Une seule lecture ReadSpace ajoute deux branches WindowReady. Regrouper davantage d instructions fait donc grossir un graphe fragmente, et pas seulement une suite compacte de calculs natifs.

Le chemin 0/1 est conserve. L objectif de la correction est de reduire le travail du compilateur et la representation des controles, sans supprimer les controles materiels necessaires ni ajouter une politique Z80 dans Common.

### Que prouvent les resultats disponibles ?

Les FPS apres correction des fins de bloc sont 50,764 / 16,777 / 8,964 pour les plafonds 4/8/16. Le relevé de 91,96 % en compilation et 749 publications pour 411 adresses a ete fait avant la correction des fins de bloc : il ne constitue pas un nouveau profil du code qui produit 8,964 FPS. Il indique le chemin a examiner, mais ne permet pas de repartir les pourcentages entre les defauts statiques ci-dessus.

Les propositions suivantes restent dans le document : aucun fichier Common n est modifie par cette analyse.

### Reperer les constantes une seule fois pendant l allocation

Fichier : src/RetroMediaLab.Chips/Common/Dynarec/Compilation/Dynarec.Registers.cs

Code actuel :
~~~csharp
            var interference = Sets(values);
~~~

Remplacement propose, non applique :
~~~csharp
            var interference = Sets(values);
            var constants = new bool[values];
            foreach (IrBlock block in region.Blocks)
                foreach (IrInstruction instruction in block.Instructions)
                    if (instruction.Op == IrOp.Constant)
                        constants[instruction.Result.Id] = true;
            var cliqueValues = new int[values];
~~~

### Construire chaque paire de candidats sans inclure les constantes

Fichier : src/RetroMediaLab.Chips/Common/Dynarec/Compilation/Dynarec.Registers.cs

Code actuel :
~~~csharp
            void Clique(HashSet<int> live)
            {
                foreach (int a in live)
                    foreach (int b in live)
                        if (a < b) Conflict(a, b);
            }
~~~

Remplacement propose, non applique :
~~~csharp
            void Clique(HashSet<int> live)
            {
                int liveCount = 0;
                foreach (int value in live)
                    if (!constants[value]) cliqueValues[liveCount++] = value;
                for (int first = 0; first < liveCount; first++)
                    for (int second = first + 1; second < liveCount; second++)
                        Conflict(cliqueValues[first], cliqueValues[second]);
            }
~~~

### Exclure les constantes de tous les ajouts de conflit

Fichier : src/RetroMediaLab.Chips/Common/Dynarec/Compilation/Dynarec.Registers.cs

Code actuel :
~~~csharp
                if (a == b || IsVector(region.Types[a]) != IsVector(region.Types[b])) return;
~~~

Remplacement propose, non applique :
~~~csharp
                if (a == b || constants[a] || constants[b] ||
                    IsVector(region.Types[a]) != IsVector(region.Types[b])) return;
~~~

## Allocation - reperage des constantes rematerialisables

Fichier : src/RetroMediaLab.Chips/Common/Dynarec/Compilation/Dynarec.Registers.cs

### Code remplace
~~~csharp
            var interference = Sets(values);
~~~

### Nouveau code
~~~csharp
            var interference = Sets(values);
            var constants = new bool[values];
            foreach (IrBlock block in region.Blocks)
                foreach (IrInstruction instruction in block.Instructions)
                    if (instruction.Op == IrOp.Constant)
                        constants[instruction.Result.Id] = true;
            var cliqueValues = new int[values];
~~~

## Allocation - ne pas sauvegarder les constantes autour des helpers

Fichier : src/RetroMediaLab.Chips/Common/Dynarec/Compilation/Dynarec.Registers.cs

### Code remplace
~~~csharp
                        foreach (int value in live)
                            if (instruction.Result.IsNone || value != instruction.Result.Id)
                                preserved.Add(new(value, region.Types[value]));
~~~

### Nouveau code
~~~csharp
                        foreach (int value in live)
                            if (!constants[value] &&
                                (instruction.Result.IsNone || value != instruction.Result.Id))
                                preserved.Add(new(value, region.Types[value]));
~~~

## Allocation - paires utiles sans enumeration double

Fichier : src/RetroMediaLab.Chips/Common/Dynarec/Compilation/Dynarec.Registers.cs

### Code remplace
~~~csharp
            void Clique(HashSet<int> live)
            {
                foreach (int a in live)
                    foreach (int b in live)
                        if (a < b) Conflict(a, b);
            }
~~~

### Nouveau code
~~~csharp
            void Clique(HashSet<int> live)
            {
                int liveCount = 0;
                foreach (int value in live)
                    if (!constants[value]) cliqueValues[liveCount++] = value;
                for (int first = 0; first < liveCount; first++)
                    for (int second = first + 1; second < liveCount; second++)
                        Conflict(cliqueValues[first], cliqueValues[second]);
            }
~~~

## Allocation - exclusion des constantes de tous les conflits

Fichier : src/RetroMediaLab.Chips/Common/Dynarec/Compilation/Dynarec.Registers.cs

### Code remplace
~~~csharp
                if (a == b || IsVector(region.Types[a]) != IsVector(region.Types[b])) return;
~~~

### Nouveau code
~~~csharp
                if (a == b || constants[a] || constants[b] ||
                    IsVector(region.Types[a]) != IsVector(region.Types[b])) return;
~~~

## Optimiseur - fournir le graphe analyse aux backends

Fichier : src/RetroMediaLab.Chips/Common/Dynarec/Compilation/Dynarec.Optimizations.cs

### Code remplace
~~~csharp
        internal static IrRegion Optimize(IrRegion source, ServiceSet? services = null)
        {
            var flow = new ControlFlow(source);
~~~

### Nouveau code
~~~csharp
        internal static IrRegion Optimize(IrRegion source, ServiceSet? services, out ControlFlow flow)
        {
            flow = new ControlFlow(source);
~~~

## Optimiseur - distinguer changement des valeurs et changement des aretes

Fichier : src/RetroMediaLab.Chips/Common/Dynarec/Compilation/Dynarec.Optimizations.cs

### Code remplace
~~~csharp
            } while (changed);

            var blocks = new IrBlock[source.Blocks.Length];
~~~

### Nouveau code
~~~csharp
            } while (changed);

            bool controlChanged = false;
            var blocks = new IrBlock[source.Blocks.Length];
~~~

## Optimiseur - branches constantes et reutilisation de la dominance

Fichier : src/RetroMediaLab.Chips/Common/Dynarec/Compilation/Dynarec.Optimizations.cs

### Code remplace
~~~csharp
                blocks[b] = new(block.Id, phis.ToArray(), instructions.ToArray(), block.Terminal);
            }
            var folded = Rebuild(source, blocks);
            IrRegion resultRegion = RemoveDeadValues(folded);
            new ControlFlow(resultRegion).VerifyValues(resultRegion);
            return resultRegion;
~~~

### Nouveau code
~~~csharp
                Terminal terminal = block.Terminal;
                if (terminal.Kind == TerminalKind.Branch && facts[terminal.Condition.Id].Known)
                {
                    int target = facts[terminal.Condition.Id].Low != 0 ? terminal.Taken : terminal.NotTaken;
                    terminal = new(TerminalKind.Jump, target, Limits.NoIndex, Value.None,
                        ExitReason.None, Limits.NoIndex);
                    controlChanged = true;
                }
                blocks[b] = new(block.Id, phis.ToArray(), instructions.ToArray(), terminal);
            }
            IrRegion folded = Rebuild(source, blocks);
            if (controlChanged) folded = RemoveUnreachableBlocks(folded);
            IrRegion resultRegion = RemoveDeadValues(folded);
            if (controlChanged) flow = new ControlFlow(resultRegion);
            flow.VerifyValues(resultRegion);
            return resultRegion;
~~~

## Optimiseur - retirer les blocs morts et adapter les phi

Fichier : src/RetroMediaLab.Chips/Common/Dynarec/Compilation/Dynarec.Optimizations.cs

### Code remplace
~~~csharp
        private static IrInstruction Constant(Value result, Fact fact)
~~~

### Nouveau code
~~~csharp
        private static IrRegion RemoveUnreachableBlocks(IrRegion region)
        {
            int count = region.Blocks.Length;
            var reachable = new bool[count];
            var pending = new Stack<int>();
            pending.Push(region.Entry);
            while (pending.TryPop(out int id))
            {
                if (reachable[id]) continue;
                reachable[id] = true;
                Terminal end = region.Blocks[id].Terminal;
                if (end.Kind != TerminalKind.Exit) pending.Push(end.Taken);
                if (end.Kind == TerminalKind.Branch) pending.Push(end.NotTaken);
            }

            var ids = new int[count];
            Array.Fill(ids, Limits.NoIndex);
            int remaining = 0;
            for (int id = 0; id < count; id++)
                if (reachable[id]) ids[id] = remaining++;

            var blocks = new IrBlock[remaining];
            for (int id = 0; id < count; id++)
            {
                if (!reachable[id]) continue;
                IrBlock source = region.Blocks[id];
                var phis = new List<Phi>();
                foreach (Phi phi in source.Phis)
                {
                    var inputs = new List<PhiInput>();
                    foreach (PhiInput input in phi.Inputs)
                    {
                        if (!reachable[input.Predecessor]) continue;
                        Terminal predecessor = region.Blocks[input.Predecessor].Terminal;
                        bool connects = predecessor.Kind != TerminalKind.Exit &&
                            predecessor.Taken == id ||
                            predecessor.Kind == TerminalKind.Branch && predecessor.NotTaken == id;
                        if (connects) inputs.Add(new(ids[input.Predecessor], input.Value));
                    }
                    if (inputs.Count == 0) throw Errors.Create(ErrorCode.Graph);
                    phis.Add(new(phi.Result, inputs.ToArray()));
                }
                Terminal end = source.Terminal;
                if (end.Kind == TerminalKind.Jump)
                    end = end with { Taken = ids[end.Taken] };
                else if (end.Kind == TerminalKind.Branch)
                    end = end with { Taken = ids[end.Taken], NotTaken = ids[end.NotTaken] };
                int destination = ids[id];
                blocks[destination] = new(destination, phis.ToArray(), source.Instructions, end);
            }
            return new(region.Identity, region.Location, region.StateBytes, ids[region.Entry],
                blocks, region.Types, region.Fields, region.Accesses, region.Exits,
                region.Dependencies, region.Calls);
        }

        private static IrInstruction Constant(Value result, Fact fact)
~~~

## Backend X64 - reutiliser l analyse validee

Fichier : src/RetroMediaLab.Chips/Common/Dynarec/X64/Services/Compilation/Dynarec.X64.cs

### Code remplace
~~~csharp
        IrRegion region = RegionOptimizer.Optimize(source, services);
        services.Verify(region, layout.Abi);
        var flow = new ControlFlow(region);
        flow.VerifyValues(region);
~~~

### Nouveau code
~~~csharp
        IrRegion region = RegionOptimizer.Optimize(source, services, out ControlFlow flow);
        services.Verify(region, layout.Abi);
~~~

## Backend X86 - reutiliser l analyse validee

Fichier : src/RetroMediaLab.Chips/Common/Dynarec/X86/Services/Compilation/Dynarec.X86.cs

### Code remplace
~~~csharp
        IrRegion region = RegionOptimizer.Optimize(source, services);
        services.Verify(region, layout.Abi);
        var flow = new ControlFlow(region);
        flow.VerifyValues(region);
~~~

### Nouveau code
~~~csharp
        IrRegion region = RegionOptimizer.Optimize(source, services, out ControlFlow flow);
        services.Verify(region, layout.Abi);
~~~

## Backend Arm64 - reutiliser l analyse validee

Fichier : src/RetroMediaLab.Chips/Common/Dynarec/Arm64/Services/Compilation/Dynarec.Arm64.cs

### Code remplace
~~~csharp
        IrRegion region = RegionOptimizer.Optimize(source, services);
        services.Verify(region, layout.Abi);
        var flow = new ControlFlow(region);
        flow.VerifyValues(region);
~~~

### Nouveau code
~~~csharp
        IrRegion region = RegionOptimizer.Optimize(source, services, out ControlFlow flow);
        services.Verify(region, layout.Abi);
~~~

## Bilan - corrections Common appliquees

- Allocation : les constantes rematerialisees ne participent plus aux conflits et ne sont plus inscrites dans les valeurs a preserver autour des helpers. Les paires de valeurs vivantes utiles sont enumerees une seule fois.
- Graphe : l analyse produite dans Optimize est reutilisee dans les backends x86, x64 et ARM64. Les validations des valeurs avant et apres optimisation restent presentes. Sans changement des aretes, une seule analyse de controle est construite dans ce parcours ; avec changement des aretes, elle est reconstruite pour le resultat.
- Branches constantes : elles deviennent des sauts directs ; les blocs inatteignables sont retires et renumerotes. Chaque phi ne conserve que les predecesseurs encore relies au bloc, avec leurs nouveaux identifiants.
- Le comportement des instructions Z80 et leur chemin commun 0/1 ne sont pas modifies par ce lot Common. Les derniers resultats FPS restent ceux des DLL anterieures ; ils ne mesurent pas ces corrections.
- Compilation ciblee : dotnet build src/RetroMediaLab.Chips/RetroMediaLab.Chips.csproj --configuration Debug --no-restore --nologo -v:minimal ; 0 erreur, 0 avertissement, 19,22 s. DLL : src/RetroMediaLab.Chips/bin/Debug/net10.0/retromedialab.chips.dll.
- Aucun test fonctionnel ni passage FPS lance pour ce lot. Le gain et la preservation fonctionnelle restent a verifier lors des essais demandes par l utilisateur. Les remplacements et propositions anterieurs restent conserves dans ce document jusqu au commit.

## Conflits SSA - supprimer le tampon des cliques

Fichier : src/RetroMediaLab.Chips/Common/Dynarec/Compilation/Dynarec.Registers.cs

### Code remplace
~~~csharp
            var cliqueValues = new int[values];
~~~

### Nouveau code
~~~csharp
            // SSA conflicts are added at instruction and phi definitions below.
~~~

## Conflits SSA - ne plus reconstruire de clique

Fichier : src/RetroMediaLab.Chips/Common/Dynarec/Compilation/Dynarec.Registers.cs

### Code remplace
~~~csharp
                Clique(live);
~~~

### Nouveau code
~~~csharp
                // Each definition conflicts with the values live after it.
~~~

## Conflits SSA - supprimer la construction repetee de paires

Fichier : src/RetroMediaLab.Chips/Common/Dynarec/Compilation/Dynarec.Registers.cs

### Code remplace
~~~csharp
            void Clique(HashSet<int> live)
            {
                int liveCount = 0;
                foreach (int value in live)
                    if (!constants[value]) cliqueValues[liveCount++] = value;
                for (int first = 0; first < liveCount; first++)
                    for (int second = first + 1; second < liveCount; second++)
                        Conflict(cliqueValues[first], cliqueValues[second]);
            }
~~~

### Nouveau code
~~~csharp
            // Liveness includes all exit-map uses; phi results are defined together at block entry.
~~~

## Dominance - remplacer la matrice par les intervalles de l arbre

Fichier : src/RetroMediaLab.Chips/Common/Dynarec/Compilation/Dynarec.Compiler.cs

### Code remplace
~~~csharp
        private readonly bool[][] _dominators;
~~~

### Nouveau code
~~~csharp
        private readonly int[] _dominatorStart;
        private readonly int[] _dominatorEnd;
~~~

## Dominance - calcul des dominateurs immediats et intervalles

Fichier : src/RetroMediaLab.Chips/Common/Dynarec/Compilation/Dynarec.Compiler.cs

### Code remplace
~~~csharp
            // A region contains only blocks reachable from its entry.
            var reachable = new bool[count];
            var work = new Stack<int>();
            work.Push(region.Entry);
            while (work.TryPop(out int current))
            {
                if (reachable[current]) continue;
                reachable[current] = true;
                Terminal end = region.Blocks[current].Terminal;
                if (end.Kind != TerminalKind.Exit) work.Push(end.Taken);
                if (end.Kind == TerminalKind.Branch) work.Push(end.NotTaken);
            }
            foreach (bool live in reachable)
                if (!live) throw Errors.Create(ErrorCode.Graph);

            Predecessors = new int[count][];
            _dominators = new bool[count][];
            for (int i = 0; i < count; i++)
            {
                Predecessors[i] = incoming[i].ToArray();
                _dominators[i] = new bool[count];
                if (i == region.Entry) _dominators[i][i] = true;
                else Array.Fill(_dominators[i], true);
            }

            bool changed;
            do
            {
                changed = false;
                for (int block = 0; block < count; block++)
                {
                    if (block == region.Entry) continue;
                    for (int candidate = 0; candidate < count; candidate++)
                    {
                        bool dominates = candidate == block;
                        if (!dominates)
                        {
                            dominates = true;
                            foreach (int predecessor in Predecessors[block])
                                dominates &= _dominators[predecessor][candidate];
                        }
                        if (_dominators[block][candidate] == dominates) continue;
                        _dominators[block][candidate] = dominates;
                        changed = true;
                    }
                }
            } while (changed);
~~~

### Nouveau code
~~~csharp
            // Reverse postorder without recursion; all CFG nodes must be reachable.
            var visited = new bool[count];
            var nextSuccessor = new byte[count];
            var reversePostorder = new int[count];
            var path = new Stack<int>();
            int orderStart = count;
            visited[region.Entry] = true;
            path.Push(region.Entry);
            while (path.Count != 0)
            {
                int block = path.Peek();
                Terminal end = region.Blocks[block].Terminal;
                int edge = nextSuccessor[block]++;
                int successor;
                if (edge == 0 && end.Kind != TerminalKind.Exit) successor = end.Taken;
                else if (edge == 1 && end.Kind == TerminalKind.Branch) successor = end.NotTaken;
                else
                {
                    path.Pop();
                    reversePostorder[--orderStart] = block;
                    continue;
                }
                if (!visited[successor])
                {
                    visited[successor] = true;
                    path.Push(successor);
                }
            }
            if (orderStart != 0) throw Errors.Create(ErrorCode.Graph);

            Predecessors = new int[count][];
            var rank = new int[count];
            var immediate = new int[count];
            Array.Fill(immediate, Limits.NoIndex);
            for (int position = 0; position < count; position++)
            {
                rank[reversePostorder[position]] = position;
                Predecessors[position] = incoming[position].ToArray();
            }
            immediate[region.Entry] = region.Entry;

            // Cooper-Harvey-Kennedy: intersect known immediate-dominator chains.
            bool changed;
            do
            {
                changed = false;
                for (int position = 1; position < count; position++)
                {
                    int block = reversePostorder[position];
                    int candidate = Limits.NoIndex;
                    foreach (int predecessor in Predecessors[block])
                    {
                        if (immediate[predecessor] == Limits.NoIndex) continue;
                        candidate = candidate == Limits.NoIndex
                            ? predecessor : Intersect(candidate, predecessor);
                    }
                    if (candidate == Limits.NoIndex || immediate[block] == candidate) continue;
                    immediate[block] = candidate;
                    changed = true;
                }
            } while (changed);

            // Tree intervals retain constant-time dominance queries with linear storage.
            var firstChild = new int[count];
            var nextSibling = new int[count];
            Array.Fill(firstChild, Limits.NoIndex);
            Array.Fill(nextSibling, Limits.NoIndex);
            for (int block = 0; block < count; block++)
            {
                if (block == region.Entry) continue;
                int parent = immediate[block];
                if (parent == Limits.NoIndex) throw Errors.Create(ErrorCode.Graph);
                nextSibling[block] = firstChild[parent];
                firstChild[parent] = block;
            }
            _dominatorStart = new int[count];
            _dominatorEnd = new int[count];
            int timestamp = 0;
            path.Push(region.Entry);
            while (path.TryPop(out int node))
            {
                if (node < 0)
                {
                    _dominatorEnd[~node] = timestamp;
                    continue;
                }
                _dominatorStart[node] = timestamp++;
                path.Push(~node);
                for (int child = firstChild[node]; child != Limits.NoIndex; child = nextSibling[child])
                    path.Push(child);
            }

            int Intersect(int first, int second)
            {
                while (first != second)
                {
                    while (rank[first] > rank[second]) first = immediate[first];
                    while (rank[second] > rank[first]) second = immediate[second];
                }
                return first;
            }
~~~

## Dominance - requete par inclusion des intervalles

Fichier : src/RetroMediaLab.Chips/Common/Dynarec/Compilation/Dynarec.Compiler.cs

### Code remplace
~~~csharp
        internal bool Dominates(int definition, int use)
            => _dominators[use][definition];
~~~

### Nouveau code
~~~csharp
        internal bool Dominates(int definition, int use)
            => _dominatorStart[definition] <= _dominatorStart[use] &&
                _dominatorEnd[use] <= _dominatorEnd[definition];
~~~

Reference de l algorithme des dominateurs immediats : [Cooper, Harvey et Kennedy, A Simple, Fast Dominance Algorithm, figure 3](https://www.doc.ic.ac.uk/~livshits/classes/CO444H/reading/dom14.pdf). Les rangs du code sont en ordre inverse de post-parcours croissant ; Intersect remonte donc le rang le plus grand. Le parcours de l arbre ajoute les intervalles utilises par Dominates.

## Bilan - suppression des cliques repetitives et de la matrice des dominateurs

La correction precedente des constantes reduisait le cout de Clique mais laissait ses appels apres chaque instruction IR. Ces appels, la fonction et son tampon sont maintenant supprimes. Le graphe d interference est construit aux definitions SSA : resultat d instruction contre valeurs vivantes, puis definitions phi contre valeurs vivantes a l entree du bloc. Les utilisations des sorties et des helpers restent prises en compte par l analyse de vivacite existante ; les constantes restent exclues.

ControlFlow ne contient plus de matrice bool[B][B]. Les dominateurs immediats sont obtenus par intersections de chaines en ordre inverse de post-parcours. Un parcours iteratif de l arbre construit les intervalles : Dominates devient une comparaison de bornes, et le stockage de dominance est lineaire dans le nombre de blocs. Les graphes inatteignables, les aretes invalides et les verifications des valeurs restent controles.

Compilation ciblee Chips Debug : 0 erreur, 0 avertissement, 8,70 s. DLL : src/RetroMediaLab.Chips/bin/Debug/net10.0/retromedialab.chips.dll. Aucun test fonctionnel ni FPS lance pour ce complement ; aucun gain chiffre attribue a ces modifications. Les mesures precedentes appartiennent aux versions precedentes. Le frontend Z80 et le chemin commun 0/1 ne changent pas dans ce complement.

## Nouvelle mesure Debug dynarec apres corrections Common

Current/Debug reconstruit avec suppression de Clique, dominance sans matrice, simplification des branches constantes et reutilisation de l analyse. Sans blocs et Blocs 1 utilisent desormais le meme chemin a une instruction. Protocole conserve : etat Space Harrier, chauffe 10 s et mesure 30 s. La valeur historique Sans blocs utilisait encore le chemin par phases ; sa difference inclut cette unification.

| Mode | Ancienne mesure FPS | Nouvelle mesure FPS | Ecart |
|---|---:|---:|---:|
| Sans blocs | 64.380 | 310.397 | +382.13 % |
| Blocs 1 | 304.294 | 289.463 | -4.87 % |
| Blocs 4 | 50.764 | 101.698 | +100.33 % |
| Blocs 8 | 16.777 | 21.352 | +27.27 % |
| Blocs 16 | 8.964 | 11.497 | +28.26 % |

Les cinq passages sont termines et leurs empreintes Chips, video/CPU initiaux, etat, media et firmware sont identiques. Valeurs obtenues : sans blocs 310,397 ; 1 = 289,463 ; 4 = 101,698 ; 8 = 21,352 ; 16 = 11,497 FPS.

Les corrections Common ne resolvent pas la regression multi-instructions : 4/8/16 restent nettement sous le chemin a une instruction. Les deux passages 0/1 empruntent le meme chemin mais donnent ici un ecart de 6,74 % ; un passage par cas ne permet pas de confirmer leur equivalence mesuree ni d attribuer cet ecart. Aucun autre changement de production pendant ces cinq passages. Les anciens resultats restent conserves dans les tableaux precedents du present document.

## Recherche des hypotheses de travail repete

Le fonctionnement de la logique Z80 et le debit du chemin a une instruction ne permettent pas de departager le runtime Common et le frontend dynarec Z80. La recherche porte sur leur contrat de compilation, sortie et reprise. Les constats ci-dessous sont statiques ; aucun nouveau test ni modification de production dans cette recherche.

| Hypothese | Constat dans le code | Limite de la conclusion |
|---|---|---|
| Le bloc est execute N fois pour produire N resultats | Les boucles instruction/part de CompileInstructionBlock sont des boucles de traduction. La boucle part se termine des que EmitPage indique une instruction complete. Elles ne constituent pas une boucle native N x N d execution du bloc. | Aucun rejeu systematique N fois identifie dans ce parcours normal. Cela ne valide pas tous les snapshots de services et chemins exceptionnels. |
| Le runtime parcourt toutes les instructions apres chaque instruction executee | NativeRuntime.Run utilise Domain(location), puis TryGet(location.Pc), puis Invoke. Sa boucle reprend sur CodeMissing avec result.Location. Il ne parcourt pas une liste des N instructions du bloc. | Les exits emis par le frontend et leurs snapshots restent a distinguer du fonctionnement propre de cette boucle. |
| Une partie du bloc est preparee mais la reprise compile sa suite de nouveau | InstructionBoundary teste Target avant chaque instruction et peut sortir au PC courant. BindingDomain.Install publie seulement location.Pc. Il ne publie pas les PCs des instructions interieures. NativeRuntime cherchera cette nouvelle adresse au passage suivant ; si elle n a pas de binding, il traduit une nouvelle region. | Le recouvrement des regions est possible et visible dans le contrat. Sa frequence et son cout dans le dernier passage FPS ne sont pas etablis ici. |
| Les regions sont retirees puis reconstruites | PublishWithCapacityRecovery retire le plus ancien binding sur Capacity. Remove libere son CodeLease. SharedCodeCache.Release retire l image lorsque sa derniere reference disparait. Un besoin ulterieur peut relancer traduction et compilation. | La presence de cette voie ne prouve pas sa frequence dans le dernier build mesure. |

### Exemple concret de reprise interieure

Une region commence a A et contient les instructions A, B, C, D. L echeance emulee est atteinte avant C : le frontend sort avec le PC de C. Le prochain appel cherche un binding de C. Si seul A a ete publie, il ne rejoint pas directement le code de C contenu dans cette image ; une nouvelle region C, D, E, F peut etre construite.

Le travail repete serait ici la traduction, l emission et le stockage de C/D dans plusieurs regions, et non une attente obligatoire de chaque instruction ou la reexecution de A/B. Agrandir les regions peut augmenter le recouvrement et l occupation du cache. Il faut conserver cette distinction : ce mecanisme n est pas encore identifie comme cause dominante des FPS.

### Fichiers concernes par le contrat

- Frontend : CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.Compilation.Instructions.cs, CompileInstructionBlock et InstructionBoundary.
- Sorties du frontend : Z80.Compilation.Builder.cs, Guard et Destination, qui utilisent les mots PC/continuation courants.
- Raccordement du frontend : Z80.Dynarec.Frontend.cs, Run et StateLocation.
- Runtime commun : Common/Dynarec/Runtime/Dynarec.Execution.cs, Run, Install et PublishWithCapacityRecovery.
- Publication : Common/Dynarec/Runtime/Dynarec.Bindings.cs, Install, _table.Publish(location.Pc, code.Code.Address), TryRetireForCapacity et Remove.
- Reutilisation des images : Common/Dynarec/Runtime/Dynarec.Cache.cs, SharedCodeCache.Acquire et Release.

Le frontend transmet une IrRegion a une seule entree. Le runtime publie cette entree et reprend la cle retournee. Le point a departager est donc la facon dont le frontend decoupe et reprend sa region, et ce que le contrat generique sait publier/reutiliser. Aucune attribution exclusive a Common ou au frontend n est etablie a ce stade.

## Arrêt Z80 avant la demande du bloc suivant

Fichier : `src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.Compilation.Instructions.cs`. À une frontière complète, lorsque la borne de cycles est atteinte, sortir avec Stop avant le dispatch. Les préfixes incomplets conservent leur continuation.

### Code remplacé
~~~csharp
                ChargeContinuation();
                _b.Exit(Dynarec.ExitReason.None, Destination());
~~~

### Nouveau code
~~~csharp
                Guard(Bin(Dynarec.IrOp.And,
                        Equal(Load(Z80InstructionCompilationConstants.Word.Continuation),
                            Const((uint)Z80InstructionCompilationConstants.Stage.Boundary)),
                        NotBool(Bin(Dynarec.IrOp.LessUnsigned,
                            Load(Z80InstructionCompilationConstants.Word.Cycles),
                            Load(Z80InstructionCompilationConstants.Word.Target)))),
                    Destination(), Dynarec.ExitReason.Stop);
                ChargeContinuation();
                _b.Exit(Dynarec.ExitReason.None, Destination());
~~~

## Diagnostic de capacité des blocs Z80

La comparaison à cache conservé sur 16 instructions ne répète aucune instruction et reste à 2,0–2,1 µs médians. Sur le jeu, le plafond 16 atteint Capacity entre les images 88 et 92, puis recompile 488 clés à l'image 104 et 1823 sur 240 images. Le plafond 1 ne présente ni Capacity ni recompilation sur cette progression. Le diagnostic et les fichiers du chemin complet sont consignés dans MasterSystem.Surcouts.md. Aucun changement de capacité ni de politique d'éviction appliqué.

## Réutilisation des entrées natives — implémentation

Common possède les entrées indexées par contexte complet et PC. Une région peut déclarer des racines IR supplémentaires ; chaque racine recharge son état et possède sa garde de budget. Les backends publient leurs offsets dans une seule image. Un propriétaire unique retient le code et toutes ses entrées ; invalidation ou éviction révoque toutes les adresses de ce propriétaire. Le Z80 déclare uniquement ses frontières complètes et coupe la capture devant une entrée existante. Les contrôles SSA vérifient qu'aucune racine interne ne dépend d'une valeur calculée avant elle.

### Présence réelle par domaine complet

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Runtime/Dynarec.Execution.cs`

Code remplacé :
~~~csharp
        private BindingDomain Domain(TranslationLocation location)
~~~

Nouveau code :
~~~csharp
        internal bool HasEntry(TranslationLocation location)
        {
            EnsureOwner();
            _invalidationInbox.Drain();
            return _domains.TryGetValue(TranslationDomainKey.From(location), out BindingDomain? domain)
                && domain.TryGet(location.Pc, out _);
        }

        private BindingDomain Domain(TranslationLocation location)
~~~

### Contrat des entrées IR secondaires

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Compilation/Dynarec.IR.cs`

Code remplacé :
~~~csharp
    internal sealed class IrRegion
~~~

Nouveau code :
~~~csharp
    internal readonly record struct RegionEntry(TranslationLocation Location, int Block);

    internal sealed class IrRegion
~~~

### Conserver les entrées secondaires

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Compilation/Dynarec.IR.cs`

Code remplacé :
~~~csharp
        private readonly IrBlock[] _blocks;
~~~

Nouveau code :
~~~csharp
        private readonly IrBlock[] _blocks;
        private readonly RegionEntry[] _entries;
        internal ReadOnlySpan<RegionEntry> Entries => _entries;
~~~

### Recevoir les entrées dans la région

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Compilation/Dynarec.IR.cs`

Code remplacé :
~~~csharp
            ReadOnlySpan<CodeDependency> dependencies, ReadOnlySpan<ServiceCallSite> calls)
~~~

Nouveau code :
~~~csharp
            ReadOnlySpan<CodeDependency> dependencies, ReadOnlySpan<ServiceCallSite> calls,
            ReadOnlySpan<RegionEntry> entries = default)
~~~

### Copier les contrats des entrées

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Compilation/Dynarec.IR.cs`

Code remplacé :
~~~csharp
            _calls = calls.ToArray();
~~~

Nouveau code :
~~~csharp
            _calls = calls.ToArray();
            _entries = entries.ToArray();
~~~

### Déclarer une entrée dans le même contexte

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Compilation/Dynarec.IR.cs`

Code remplacé :
~~~csharp
        private readonly List<ServiceCallSite> _calls = [];
~~~

Nouveau code :
~~~csharp
        private readonly List<ServiceCallSite> _calls = [];
        private readonly List<RegionEntry> _entries = [];

        internal void AddEntry(TranslationLocation location, int block)
        {
            EnsureOpen();
            if ((uint)block >= (uint)_blocks.Count ||
                TranslationDomainKey.From(location) != TranslationDomainKey.From(_location) ||
                location.Pc == _location.Pc || _entries.Exists(entry => entry.Location == location))
                throw Errors.Create(ErrorCode.Graph);
            _entries.Add(new(location, block));
        }
~~~

### Transmettre les racines lors de Finish

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Compilation/Dynarec.IR.cs`

Code remplacé :
~~~csharp
                _exits.ToArray(), _dependencies.ToArray(), _calls.ToArray());
~~~

Nouveau code :
~~~csharp
                _exits.ToArray(), _dependencies.ToArray(), _calls.ToArray(), _entries.ToArray());
~~~

### Dominance commune à toutes les entrées externes

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Compilation/Dynarec.Compiler.cs`

Code remplacé :
~~~csharp
        internal ControlFlow(IrRegion region)
        {
            int count = region.Blocks.Length;
            if (count == 0 || (uint)region.Entry >= (uint)count)
                throw Errors.Create(ErrorCode.Graph);
            if (!region.Blocks[region.Entry].Phis.IsEmpty)
                throw Errors.Create(ErrorCode.Graph);

            var incoming = new List<int>[count];
            for (int i = 0; i < count; i++) incoming[i] = [];
            for (int i = 0; i < count; i++)
            {
                IrBlock block = region.Blocks[i];
                if (block.Id != i) throw Errors.Create(ErrorCode.Graph);
                Terminal end = block.Terminal;
                switch (end.Kind)
                {
                    case TerminalKind.Jump:
                        Edge(i, end.Taken);
                        break;
                    case TerminalKind.Branch:
                        Edge(i, end.Taken);
                        Edge(i, end.NotTaken);
                        break;
                    case TerminalKind.Exit:
                        if ((uint)end.ExitMap >= (uint)region.Exits.Length)
                            throw Errors.Create(ErrorCode.Graph);
                        break;
                    default:
                        throw Errors.Create(ErrorCode.Graph);
                }
            }

            // Reverse postorder without recursion; all CFG nodes must be reachable.
            var visited = new bool[count];
            var nextSuccessor = new byte[count];
            var reversePostorder = new int[count];
            var path = new Stack<int>();
            int orderStart = count;
            visited[region.Entry] = true;
            path.Push(region.Entry);
            while (path.Count != 0)
            {
                int block = path.Peek();
                Terminal end = region.Blocks[block].Terminal;
                int edge = nextSuccessor[block]++;
                int successor;
                if (edge == 0 && end.Kind != TerminalKind.Exit) successor = end.Taken;
                else if (edge == 1 && end.Kind == TerminalKind.Branch) successor = end.NotTaken;
                else
                {
                    path.Pop();
                    reversePostorder[--orderStart] = block;
                    continue;
                }
                if (!visited[successor])
                {
                    visited[successor] = true;
                    path.Push(successor);
                }
            }
            if (orderStart != 0) throw Errors.Create(ErrorCode.Graph);

            Predecessors = new int[count][];
            var rank = new int[count];
            var immediate = new int[count];
            Array.Fill(immediate, Limits.NoIndex);
            for (int position = 0; position < count; position++)
            {
                rank[reversePostorder[position]] = position;
                Predecessors[position] = incoming[position].ToArray();
            }
            immediate[region.Entry] = region.Entry;

            // Cooper-Harvey-Kennedy: intersect known immediate-dominator chains.
            bool changed;
            do
            {
                changed = false;
                for (int position = 1; position < count; position++)
                {
                    int block = reversePostorder[position];
                    int candidate = Limits.NoIndex;
                    foreach (int predecessor in Predecessors[block])
                    {
                        if (immediate[predecessor] == Limits.NoIndex) continue;
                        candidate = candidate == Limits.NoIndex
                            ? predecessor : Intersect(candidate, predecessor);
                    }
                    if (candidate == Limits.NoIndex || immediate[block] == candidate) continue;
                    immediate[block] = candidate;
                    changed = true;
                }
            } while (changed);

            // Tree intervals retain constant-time dominance queries with linear storage.
            var firstChild = new int[count];
            var nextSibling = new int[count];
            Array.Fill(firstChild, Limits.NoIndex);
            Array.Fill(nextSibling, Limits.NoIndex);
            for (int block = 0; block < count; block++)
            {
                if (block == region.Entry) continue;
                int parent = immediate[block];
                if (parent == Limits.NoIndex) throw Errors.Create(ErrorCode.Graph);
                nextSibling[block] = firstChild[parent];
                firstChild[parent] = block;
            }
            _dominatorStart = new int[count];
            _dominatorEnd = new int[count];
            int timestamp = 0;
            path.Push(region.Entry);
            while (path.TryPop(out int node))
            {
                if (node < 0)
                {
                    _dominatorEnd[~node] = timestamp;
                    continue;
                }
                _dominatorStart[node] = timestamp++;
                path.Push(~node);
                for (int child = firstChild[node]; child != Limits.NoIndex; child = nextSibling[child])
                    path.Push(child);
            }

            int Intersect(int first, int second)
            {
                while (first != second)
                {
                    while (rank[first] > rank[second]) first = immediate[first];
                    while (rank[second] > rank[first]) second = immediate[second];
                }
                return first;
            }

            void Edge(int source, int destination)
            {
                if ((uint)destination >= (uint)count)
                    throw Errors.Create(ErrorCode.Graph);
                if (!incoming[destination].Contains(source))
                    incoming[destination].Add(source);
            }
        }


~~~

Nouveau code :
~~~csharp
        internal ControlFlow(IrRegion region)
        {
            int count = region.Blocks.Length;
            if (count == 0 || (uint)region.Entry >= (uint)count)
                throw Errors.Create(ErrorCode.Graph);
            int root = count;
            int nodes = count + 1;
            var incoming = new List<int>[nodes];
            for (int i = 0; i < nodes; i++) incoming[i] = [];
            var roots = new HashSet<int>();
            AddRoot(region.Entry);
            var locations = new HashSet<TranslationLocation> { region.Location };
            foreach (RegionEntry entry in region.Entries)
            {
                if (TranslationDomainKey.From(entry.Location) != TranslationDomainKey.From(region.Location) ||
                    !locations.Add(entry.Location))
                    throw Errors.Create(ErrorCode.Graph);
                AddRoot(entry.Block);
            }
            for (int i = 0; i < count; i++)
            {
                IrBlock block = region.Blocks[i];
                if (block.Id != i) throw Errors.Create(ErrorCode.Graph);
                Terminal end = block.Terminal;
                switch (end.Kind)
                {
                    case TerminalKind.Jump: Edge(i, end.Taken); break;
                    case TerminalKind.Branch: Edge(i, end.Taken); Edge(i, end.NotTaken); break;
                    case TerminalKind.Exit:
                        if ((uint)end.ExitMap >= (uint)region.Exits.Length) throw Errors.Create(ErrorCode.Graph);
                        break;
                    default: throw Errors.Create(ErrorCode.Graph);
                }
            }

            // A virtual root reaches all externally callable entries. Values from
            // another entry must not dominate uses reached through an internal entry.
            var visited = new bool[nodes];
            var nextSuccessor = new int[nodes];
            var reversePostorder = new int[nodes];
            var path = new Stack<int>();
            int orderStart = nodes;
            visited[root] = true;
            path.Push(root);
            while (path.Count != 0)
            {
                int block = path.Peek(), edge = nextSuccessor[block]++;
                int successor;
                if (block == root)
                {
                    if (edge == 0) successor = region.Entry;
                    else if (edge <= region.Entries.Length) successor = region.Entries[edge - 1].Block;
                    else { path.Pop(); reversePostorder[--orderStart] = block; continue; }
                }
                else
                {
                    Terminal end = region.Blocks[block].Terminal;
                    if (edge == 0 && end.Kind != TerminalKind.Exit) successor = end.Taken;
                    else if (edge == 1 && end.Kind == TerminalKind.Branch) successor = end.NotTaken;
                    else { path.Pop(); reversePostorder[--orderStart] = block; continue; }
                }
                if (!visited[successor]) { visited[successor] = true; path.Push(successor); }
            }
            if (orderStart != 0) throw Errors.Create(ErrorCode.Graph);

            Predecessors = new int[count][];
            for (int i = 0; i < count; i++)
                Predecessors[i] = incoming[i].FindAll(value => value != root).ToArray();
            var rank = new int[nodes];
            var immediate = new int[nodes];
            Array.Fill(immediate, Limits.NoIndex);
            for (int i = 0; i < nodes; i++) rank[reversePostorder[i]] = i;
            immediate[root] = root;
            bool changed;
            do
            {
                changed = false;
                for (int position = 1; position < nodes; position++)
                {
                    int block = reversePostorder[position], candidate = Limits.NoIndex;
                    foreach (int predecessor in incoming[block])
                    {
                        if (immediate[predecessor] == Limits.NoIndex) continue;
                        candidate = candidate == Limits.NoIndex ? predecessor : Intersect(candidate, predecessor);
                    }
                    if (candidate == Limits.NoIndex || immediate[block] == candidate) continue;
                    immediate[block] = candidate; changed = true;
                }
            } while (changed);

            var firstChild = new int[nodes];
            var nextSibling = new int[nodes];
            Array.Fill(firstChild, Limits.NoIndex);
            Array.Fill(nextSibling, Limits.NoIndex);
            for (int block = 0; block < count; block++)
            {
                int parent = immediate[block];
                if (parent == Limits.NoIndex) throw Errors.Create(ErrorCode.Graph);
                nextSibling[block] = firstChild[parent]; firstChild[parent] = block;
            }
            _dominatorStart = new int[nodes]; _dominatorEnd = new int[nodes];
            int timestamp = 0;
            path.Push(root);
            while (path.TryPop(out int node))
            {
                if (node < 0) { _dominatorEnd[~node] = timestamp; continue; }
                _dominatorStart[node] = timestamp++;
                path.Push(~node);
                for (int child = firstChild[node]; child != Limits.NoIndex; child = nextSibling[child])
                    path.Push(child);
            }

            void AddRoot(int block)
            {
                if ((uint)block >= (uint)count || !region.Blocks[block].Phis.IsEmpty || !roots.Add(block))
                    throw Errors.Create(ErrorCode.Graph);
                incoming[block].Add(root);
            }
            int Intersect(int first, int second)
            {
                while (first != second)
                {
                    while (rank[first] > rank[second]) first = immediate[first];
                    while (rank[second] > rank[first]) second = immediate[second];
                }
                return first;
            }
            void Edge(int source, int destination)
            {
                if ((uint)destination >= (uint)count) throw Errors.Create(ErrorCode.Graph);
                if (!incoming[destination].Contains(source)) incoming[destination].Add(source);
            }
        }


~~~

### Conserver les entrées après propagation locale

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Compilation/Dynarec.Optimizations.cs`

Code remplacé :
~~~csharp
                blocks, source.Types, source.Fields, source.Accesses, exits, source.Dependencies, calls);
~~~

Nouveau code :
~~~csharp
                blocks, source.Types, source.Fields, source.Accesses, exits, source.Dependencies, calls, source.Entries);
~~~

### Conserver tous les chemins appelables

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Compilation/Dynarec.Optimizations.cs`

Code remplacé :
~~~csharp
            pending.Push(region.Entry);
~~~

Nouveau code :
~~~csharp
            pending.Push(region.Entry);
            foreach (RegionEntry entry in region.Entries) pending.Push(entry.Block);
~~~

### Remapper les racines après suppression de blocs

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Compilation/Dynarec.Optimizations.cs`

Code remplacé :
~~~csharp
                region.Dependencies, region.Calls);
~~~

Nouveau code :
~~~csharp
                region.Dependencies, region.Calls,
                region.Entries.ToArray().Select(entry => entry with { Block = ids[entry.Block] }).ToArray());
~~~

### Conserver les entrées après reconstruction IR

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Compilation/Dynarec.Optimizations.cs`

Code remplacé :
~~~csharp
                source.Dependencies, source.Calls);
~~~

Nouveau code :
~~~csharp
                source.Dependencies, source.Calls, source.Entries);
~~~

### Vérifier le budget depuis chaque entrée secondaire

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Compilation/Dynarec.Budget.cs`

Code remplacé :
~~~csharp
            _credits[_offsets[region.Entry]] = 0;
~~~

Nouveau code :
~~~csharp
            _credits[_offsets[region.Entry]] = 0;
            foreach (RegionEntry entry in region.Entries) _credits[_offsets[entry.Block]] = 0;
~~~

### Offsets des entrées dans une image commune

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Compilation/Dynarec.Compiler.cs`

Code remplacé :
~~~csharp
    internal sealed class NativeImage
~~~

Nouveau code :
~~~csharp
    internal readonly record struct NativeEntry(TranslationLocation Location, int Offset);

    internal sealed class NativeImage
~~~

### Conserver les offsets publiables

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Compilation/Dynarec.Compiler.cs`

Code remplacé :
~~~csharp
        private readonly Func<nint, byte[]> _finish;
~~~

Nouveau code :
~~~csharp
        private readonly Func<nint, byte[]> _finish;
        private readonly NativeEntry[] _entries;
        internal ReadOnlySpan<NativeEntry> Entries => _entries;
~~~

### Recevoir les offsets de code secondaires

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Compilation/Dynarec.Compiler.cs`

Code remplacé :
~~~csharp
            ReadOnlySpan<FrameAction> epilogue = default)
~~~

Nouveau code :
~~~csharp
            ReadOnlySpan<FrameAction> epilogue = default,
            ReadOnlySpan<NativeEntry> entries = default)
~~~

### Copier les offsets des entrées

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Compilation/Dynarec.Compiler.cs`

Code remplacé :
~~~csharp
            _epilogue = epilogue.ToArray();
~~~

Nouveau code :
~~~csharp
            _epilogue = epilogue.ToArray();
            _entries = entries.ToArray();
~~~

### Émettre les offsets secondaires X64

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/X64/Services/Compilation/Dynarec.X64.cs`

Code remplacé :
~~~csharp
    internal static CompiledRegionImage CompileX64Region(IrRegion source,
        HostLayout layout, GuestMemoryLayout guestMemory, ServiceSet services,
        DispatchGeometry dispatch, NativeImage entryFrame)
    {
        if (layout.Target.Architecture != HostArchitecture.X64 ||
            HostTarget.Current.Architecture != HostArchitecture.X64 || entryFrame.Layout != layout.Key)
            throw Errors.Create(ErrorCode.Layout);
        IrRegion region = RegionOptimizer.Optimize(source, services, out ControlFlow flow);
        services.Verify(region, layout.Abi);
        var budget = new RegionBudgetPlan(region);
        var allocation = new RegisterAllocation(region, flow,
            AbiRegisters.X64Values, AbiRegisters.X64Vectors,
            layout.ReservedGeneral, layout.ReservedVector);
        if (!layout.UsesVectorRegisters && allocation.UsedVector != 0)
            throw Errors.Create(ErrorCode.Layout);
        var preservation = new CallPreservation(region, allocation, layout.Abi);
        var assembler = new IntelAssembler(true);
        var values = new X64ValueEmitter(region, layout, allocation, assembler);
        var floating = new X64FloatingEmitter(region, layout, values, preservation.CopyScratchOffset);
        var control = new X64ControlEmitter(region, layout, values, dispatch, Materialize, Phi);
        var calls = new X64CallEmitter(region, layout, services, values, floating,
            control, preservation, budget, Materialize);
        var memory = new X64MemoryEmitter(region, layout, values, floating, guestMemory, calls.EmitMemory);
        // Emit the declared entry first without adding a dispatch jump.
        for (int ordinal = 0; ordinal < region.Blocks.Length; ordinal++)
        {
            int id = ordinal == 0 ? region.Entry : ordinal <= region.Entry ? ordinal - 1 : ordinal;
            IrBlock block = region.Blocks[id];
            control.BeginBlock(id);
            for (int i = 0; i < block.Instructions.Length; i++)
            {
                IrInstruction instruction = block.Instructions[i];
                if (values.TryEmit(instruction) || floating.TryEmit(instruction) ||
                    control.TryEmit(instruction) || calls.TryEmit(id, i, instruction) ||
                    memory.TryEmit(id, i, instruction)) continue;
                throw Errors.Create(ErrorCode.Graph);
            }
            control.EndBlock(block);
        }
        memory.EmitColdPaths();
        control.EmitColdExits();
        floating.EmitLiterals();
        FrameAction[] frame = entryFrame.Frame.ToArray();
        for (int i = 0; i < frame.Length; i++) frame[i] = frame[i] with { CodeOffset = 0 };
        var image = new NativeImage(layout, assembler.Code.Position, 0, Limits.NoIndex,
            entryFrame.StackBytes, frame, address => assembler.Code.Finish(address));

~~~

Nouveau code :
~~~csharp
    internal static CompiledRegionImage CompileX64Region(IrRegion source,
        HostLayout layout, GuestMemoryLayout guestMemory, ServiceSet services,
        DispatchGeometry dispatch, NativeImage entryFrame)
    {
        if (layout.Target.Architecture != HostArchitecture.X64 ||
            HostTarget.Current.Architecture != HostArchitecture.X64 || entryFrame.Layout != layout.Key)
            throw Errors.Create(ErrorCode.Layout);
        IrRegion region = RegionOptimizer.Optimize(source, services, out ControlFlow flow);
        services.Verify(region, layout.Abi);
        var budget = new RegionBudgetPlan(region);
        var allocation = new RegisterAllocation(region, flow,
            AbiRegisters.X64Values, AbiRegisters.X64Vectors,
            layout.ReservedGeneral, layout.ReservedVector);
        if (!layout.UsesVectorRegisters && allocation.UsedVector != 0)
            throw Errors.Create(ErrorCode.Layout);
        var preservation = new CallPreservation(region, allocation, layout.Abi);
        var assembler = new IntelAssembler(true);
        var values = new X64ValueEmitter(region, layout, allocation, assembler);
        var floating = new X64FloatingEmitter(region, layout, values, preservation.CopyScratchOffset);
        var control = new X64ControlEmitter(region, layout, values, dispatch, Materialize, Phi);
        var calls = new X64CallEmitter(region, layout, services, values, floating,
            control, preservation, budget, Materialize);
        var memory = new X64MemoryEmitter(region, layout, values, floating, guestMemory, calls.EmitMemory);
        // Emit the declared entry first without adding a dispatch jump.
        var entryOffsets = new int[region.Blocks.Length];
        for (int ordinal = 0; ordinal < region.Blocks.Length; ordinal++)
        {
            int id = ordinal == 0 ? region.Entry : ordinal <= region.Entry ? ordinal - 1 : ordinal;
            IrBlock block = region.Blocks[id];
            entryOffsets[id] = assembler.Code.Position;
            control.BeginBlock(id);
            for (int i = 0; i < block.Instructions.Length; i++)
            {
                IrInstruction instruction = block.Instructions[i];
                if (values.TryEmit(instruction) || floating.TryEmit(instruction) ||
                    control.TryEmit(instruction) || calls.TryEmit(id, i, instruction) ||
                    memory.TryEmit(id, i, instruction)) continue;
                throw Errors.Create(ErrorCode.Graph);
            }
            control.EndBlock(block);
        }
        memory.EmitColdPaths();
        control.EmitColdExits();
        floating.EmitLiterals();
        FrameAction[] frame = entryFrame.Frame.ToArray();
        for (int i = 0; i < frame.Length; i++) frame[i] = frame[i] with { CodeOffset = 0 };
        var image = new NativeImage(layout, assembler.Code.Position, 0, Limits.NoIndex,
            entryFrame.StackBytes, frame, address => assembler.Code.Finish(address),
            entries: region.Entries.ToArray().Select(entry =>
                new NativeEntry(entry.Location, entryOffsets[entry.Block])).ToArray());

~~~

### Émettre les offsets secondaires X86

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/X86/Services/Compilation/Dynarec.X86.cs`

Code remplacé :
~~~csharp
    internal static CompiledRegionImage CompileX86Region(IrRegion source,
        HostLayout layout, GuestMemoryLayout guestMemory, ServiceSet services,
        DispatchGeometry dispatch, NativeImage entryFrame)
    {
        if (layout.Target.Architecture != HostArchitecture.X86 ||
            HostTarget.Current.Architecture != HostArchitecture.X86 || entryFrame.Layout != layout.Key)
            throw Errors.Create(ErrorCode.Layout);
        IrRegion region = RegionOptimizer.Optimize(source, services, out ControlFlow flow);
        services.Verify(region, layout.Abi);
        var budget = new RegionBudgetPlan(region);
        var allocation = new RegisterAllocation(region, flow,
            AbiRegisters.X86Values, AbiRegisters.X86Vectors,
            layout.ReservedGeneral, layout.ReservedVector, general64: false);
        if (!layout.UsesVectorRegisters && allocation.UsedVector != 0)
            throw Errors.Create(ErrorCode.Layout);
        var preservation = new CallPreservation(region, allocation, layout.Abi);
        var assembler = new IntelAssembler(false);
        var values = new X86ValueEmitter(region, layout, allocation, assembler, preservation.CopyScratchOffset);
        var floating = new X86FloatingEmitter(region, layout, values, preservation.CopyScratchOffset);
        var control = new X86ControlEmitter(region, layout, values, dispatch, Materialize, Phi);
        var calls = new X86CallEmitter(region, layout, services, values, floating,
            control, preservation, budget, Materialize);
        var memory = new X86MemoryEmitter(region, layout, values, floating, guestMemory, calls.EmitMemory);
        // Emit the declared entry first without adding a dispatch jump.
        for (int ordinal = 0; ordinal < region.Blocks.Length; ordinal++)
        {
            int id = ordinal == 0 ? region.Entry : ordinal <= region.Entry ? ordinal - 1 : ordinal;
            IrBlock block = region.Blocks[id];
            control.BeginBlock(id);
            for (int i = 0; i < block.Instructions.Length; i++)
            {
                IrInstruction instruction = block.Instructions[i];
                if (values.TryEmit(instruction) || floating.TryEmit(instruction) ||
                    control.TryEmit(instruction) || calls.TryEmit(id, i, instruction) ||
                    memory.TryEmit(id, i, instruction)) continue;
                throw Errors.Create(ErrorCode.Graph);
            }
            control.EndBlock(block);
        }
        memory.EmitColdPaths();
        control.EmitColdExits();
        floating.EmitLiterals();
        values.WideValues.EmitLiterals();
        FrameAction[] frame = entryFrame.Frame.ToArray();
        for (int i = 0; i < frame.Length; i++) frame[i] = frame[i] with { CodeOffset = 0 };
        var image = new NativeImage(layout, assembler.Code.Position, 0, Limits.NoIndex,
            entryFrame.StackBytes, frame, address => assembler.Code.Finish(address));

~~~

Nouveau code :
~~~csharp
    internal static CompiledRegionImage CompileX86Region(IrRegion source,
        HostLayout layout, GuestMemoryLayout guestMemory, ServiceSet services,
        DispatchGeometry dispatch, NativeImage entryFrame)
    {
        if (layout.Target.Architecture != HostArchitecture.X86 ||
            HostTarget.Current.Architecture != HostArchitecture.X86 || entryFrame.Layout != layout.Key)
            throw Errors.Create(ErrorCode.Layout);
        IrRegion region = RegionOptimizer.Optimize(source, services, out ControlFlow flow);
        services.Verify(region, layout.Abi);
        var budget = new RegionBudgetPlan(region);
        var allocation = new RegisterAllocation(region, flow,
            AbiRegisters.X86Values, AbiRegisters.X86Vectors,
            layout.ReservedGeneral, layout.ReservedVector, general64: false);
        if (!layout.UsesVectorRegisters && allocation.UsedVector != 0)
            throw Errors.Create(ErrorCode.Layout);
        var preservation = new CallPreservation(region, allocation, layout.Abi);
        var assembler = new IntelAssembler(false);
        var values = new X86ValueEmitter(region, layout, allocation, assembler, preservation.CopyScratchOffset);
        var floating = new X86FloatingEmitter(region, layout, values, preservation.CopyScratchOffset);
        var control = new X86ControlEmitter(region, layout, values, dispatch, Materialize, Phi);
        var calls = new X86CallEmitter(region, layout, services, values, floating,
            control, preservation, budget, Materialize);
        var memory = new X86MemoryEmitter(region, layout, values, floating, guestMemory, calls.EmitMemory);
        // Emit the declared entry first without adding a dispatch jump.
        var entryOffsets = new int[region.Blocks.Length];
        for (int ordinal = 0; ordinal < region.Blocks.Length; ordinal++)
        {
            int id = ordinal == 0 ? region.Entry : ordinal <= region.Entry ? ordinal - 1 : ordinal;
            IrBlock block = region.Blocks[id];
            entryOffsets[id] = assembler.Code.Position;
            control.BeginBlock(id);
            for (int i = 0; i < block.Instructions.Length; i++)
            {
                IrInstruction instruction = block.Instructions[i];
                if (values.TryEmit(instruction) || floating.TryEmit(instruction) ||
                    control.TryEmit(instruction) || calls.TryEmit(id, i, instruction) ||
                    memory.TryEmit(id, i, instruction)) continue;
                throw Errors.Create(ErrorCode.Graph);
            }
            control.EndBlock(block);
        }
        memory.EmitColdPaths();
        control.EmitColdExits();
        floating.EmitLiterals();
        values.WideValues.EmitLiterals();
        FrameAction[] frame = entryFrame.Frame.ToArray();
        for (int i = 0; i < frame.Length; i++) frame[i] = frame[i] with { CodeOffset = 0 };
        var image = new NativeImage(layout, assembler.Code.Position, 0, Limits.NoIndex,
            entryFrame.StackBytes, frame, address => assembler.Code.Finish(address),
            entries: region.Entries.ToArray().Select(entry =>
                new NativeEntry(entry.Location, entryOffsets[entry.Block])).ToArray());

~~~

### Émettre les offsets secondaires Arm64

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Arm64/Services/Compilation/Dynarec.Arm64.cs`

Code remplacé :
~~~csharp
    internal static CompiledRegionImage CompileArmRegion(IrRegion source,
        HostLayout layout, GuestMemoryLayout guestMemory, ServiceSet services,
        DispatchGeometry dispatch, NativeImage entryFrame)
    {
        if (layout.Target.Architecture != HostArchitecture.Arm64 ||
            HostTarget.Current.Architecture != HostArchitecture.Arm64 || entryFrame.Layout != layout.Key)
            throw Errors.Create(ErrorCode.Layout);
        IrRegion region = RegionOptimizer.Optimize(source, services, out ControlFlow flow);
        services.Verify(region, layout.Abi);
        var budget = new RegionBudgetPlan(region);
        var allocation = new RegisterAllocation(region, flow,
            AbiRegisters.Arm64Values, AbiRegisters.Arm64Vectors,
            layout.ReservedGeneral, layout.ReservedVector);
        if (!layout.UsesVectorRegisters && allocation.UsedVector != 0)
            throw Errors.Create(ErrorCode.Layout);
        var preservation = new CallPreservation(region, allocation, layout.Abi);
        var assembler = new ArmAssembler();
        var values = new ArmValueEmitter(region, layout, allocation, assembler);
        var floating = new ArmFloatingEmitter(region, layout, values, preservation.CopyScratchOffset);
        var control = new ArmControlEmitter(region, layout, values, dispatch, Materialize, Phi);
        var calls = new ArmCallEmitter(region, layout, services, values, floating,
            control, preservation, budget, Materialize);
        var memory = new ArmMemoryEmitter(region, layout, values, floating, guestMemory, calls.EmitMemory);
        // Emit the declared entry first without adding a dispatch jump.
        for (int ordinal = 0; ordinal < region.Blocks.Length; ordinal++)
        {
            int id = ordinal == 0 ? region.Entry : ordinal <= region.Entry ? ordinal - 1 : ordinal;
            IrBlock block = region.Blocks[id];
            control.BeginBlock(id);
            for (int i = 0; i < block.Instructions.Length; i++)
            {
                IrInstruction instruction = block.Instructions[i];
                if (values.TryEmit(instruction) || floating.TryEmit(instruction) ||
                    control.TryEmit(instruction) || calls.TryEmit(id, i, instruction) ||
                    memory.TryEmit(id, i, instruction)) continue;
                throw Errors.Create(ErrorCode.Graph);
            }
            control.EndBlock(block);
        }
        memory.EmitColdPaths();
        control.EmitColdExits();
        floating.EmitLiterals();
        FrameAction[] frame = entryFrame.Frame.ToArray();
        for (int i = 0; i < frame.Length; i++) frame[i] = frame[i] with { CodeOffset = 0 };
        var image = new NativeImage(layout, assembler.Code.Position, 0, Limits.NoIndex,
            entryFrame.StackBytes, frame, assembler.Finish);

~~~

Nouveau code :
~~~csharp
    internal static CompiledRegionImage CompileArmRegion(IrRegion source,
        HostLayout layout, GuestMemoryLayout guestMemory, ServiceSet services,
        DispatchGeometry dispatch, NativeImage entryFrame)
    {
        if (layout.Target.Architecture != HostArchitecture.Arm64 ||
            HostTarget.Current.Architecture != HostArchitecture.Arm64 || entryFrame.Layout != layout.Key)
            throw Errors.Create(ErrorCode.Layout);
        IrRegion region = RegionOptimizer.Optimize(source, services, out ControlFlow flow);
        services.Verify(region, layout.Abi);
        var budget = new RegionBudgetPlan(region);
        var allocation = new RegisterAllocation(region, flow,
            AbiRegisters.Arm64Values, AbiRegisters.Arm64Vectors,
            layout.ReservedGeneral, layout.ReservedVector);
        if (!layout.UsesVectorRegisters && allocation.UsedVector != 0)
            throw Errors.Create(ErrorCode.Layout);
        var preservation = new CallPreservation(region, allocation, layout.Abi);
        var assembler = new ArmAssembler();
        var values = new ArmValueEmitter(region, layout, allocation, assembler);
        var floating = new ArmFloatingEmitter(region, layout, values, preservation.CopyScratchOffset);
        var control = new ArmControlEmitter(region, layout, values, dispatch, Materialize, Phi);
        var calls = new ArmCallEmitter(region, layout, services, values, floating,
            control, preservation, budget, Materialize);
        var memory = new ArmMemoryEmitter(region, layout, values, floating, guestMemory, calls.EmitMemory);
        // Emit the declared entry first without adding a dispatch jump.
        var entryOffsets = new int[region.Blocks.Length];
        for (int ordinal = 0; ordinal < region.Blocks.Length; ordinal++)
        {
            int id = ordinal == 0 ? region.Entry : ordinal <= region.Entry ? ordinal - 1 : ordinal;
            IrBlock block = region.Blocks[id];
            entryOffsets[id] = assembler.Code.Position;
            control.BeginBlock(id);
            for (int i = 0; i < block.Instructions.Length; i++)
            {
                IrInstruction instruction = block.Instructions[i];
                if (values.TryEmit(instruction) || floating.TryEmit(instruction) ||
                    control.TryEmit(instruction) || calls.TryEmit(id, i, instruction) ||
                    memory.TryEmit(id, i, instruction)) continue;
                throw Errors.Create(ErrorCode.Graph);
            }
            control.EndBlock(block);
        }
        memory.EmitColdPaths();
        control.EmitColdExits();
        floating.EmitLiterals();
        FrameAction[] frame = entryFrame.Frame.ToArray();
        for (int i = 0; i < frame.Length; i++) frame[i] = frame[i] with { CodeOffset = 0 };
        var image = new NativeImage(layout, assembler.Code.Position, 0, Limits.NoIndex,
            entryFrame.StackBytes, frame, assembler.Finish);

~~~

### Inclure les entrées dans la clé du cache

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Runtime/Dynarec.Cache.cs`

Code remplacé :
~~~csharp
        writer.Integer(region.StateBytes); writer.Integer(region.Entry);
~~~

Nouveau code :
~~~csharp
        writer.Integer(region.StateBytes); writer.Integer(region.Entry);
        writer.Integer(region.Entries.Length);
        foreach (RegionEntry entry in region.Entries) { Location(entry.Location); writer.Integer(entry.Block); }
~~~

### Retenir les offsets avec leur code publié

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Runtime/Dynarec.Cache.cs`

Code remplacé :
~~~csharp
        private readonly nint _address;
~~~

Nouveau code :
~~~csharp
        private readonly nint _address;
        private readonly NativeEntry[] _entries;
        internal ReadOnlySpan<NativeEntry> Entries => _entries;
~~~

### Associer le contrat des entrées au propriétaire

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Runtime/Dynarec.Cache.cs`

Code remplacé :
~~~csharp
        internal PublishedImage(CodeArena.CodeAllocation allocation, int spillBytes, HostLayoutKey layout)
~~~

Nouveau code :
~~~csharp
        internal PublishedImage(CodeArena.CodeAllocation allocation, int spillBytes, HostLayoutKey layout,
            ReadOnlySpan<NativeEntry> entries)
~~~

### Copier les entrées lors de la publication

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Runtime/Dynarec.Cache.cs`

Code remplacé :
~~~csharp
            Layout = layout;
~~~

Nouveau code :
~~~csharp
            Layout = layout;
            _entries = entries.ToArray();
~~~

### Publier les entrées secondaires avec la même allocation

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Runtime/Dynarec.Cache.cs`

Code remplacé :
~~~csharp
            return new PublishedImage(allocation, spillBytes, image.Layout);
~~~

Nouveau code :
~~~csharp
            return new PublishedImage(allocation, spillBytes, image.Layout, image.Entries);
~~~

### Une seule propriété de code pour toutes ses entrées

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Runtime/Dynarec.Bindings.cs`

Code remplacé :
~~~csharp
            internal readonly SharedCodeCache.CodeLease Code = code;
~~~

Nouveau code :
~~~csharp
            internal readonly SharedCodeCache.CodeLease Code = code;
            internal readonly List<ulong> Entries = [];
~~~

### Index des adresses natives et de leur propriétaire

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Runtime/Dynarec.Bindings.cs`

Code remplacé :
~~~csharp
        private readonly Dictionary<ulong, Binding> _bindings = [];
~~~

Nouveau code :
~~~csharp
        private readonly Dictionary<ulong, Binding> _bindings = [];
        private readonly Dictionary<ulong, (Binding Owner, nint Address)> _entries = [];
~~~

### Rechercher les racines et les entrées internes

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Runtime/Dynarec.Bindings.cs`

Code remplacé :
~~~csharp
            if (_bindings.TryGetValue(pc, out Binding? binding))
            {
                entry = binding.Code.Code.Address;
~~~

Nouveau code :
~~~csharp
            if (_entries.TryGetValue(pc, out var binding))
            {
                entry = binding.Address;
~~~

### Préparer les emplacements de toutes les entrées

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Runtime/Dynarec.Bindings.cs`

Code remplacé :
~~~csharp
            _ = _table.SlotAddress(location.Pc);
            _bindings.EnsureCapacity(checked(_bindings.Count + 1));
            _sources.EnsureCapacity(checked(_sources.Count + keys.Length));
            Remove(location.Pc);
~~~

Nouveau code :
~~~csharp
            _ = _table.SlotAddress(location.Pc);
            foreach (NativeEntry entry in code.Code.Entries)
            {
                if (TranslationDomainKey.From(entry.Location) != Key || entry.Location.Pc == location.Pc)
                    throw Errors.Create(ErrorCode.Code);
                _ = _table.SlotAddress(entry.Location.Pc);
            }
            _bindings.EnsureCapacity(checked(_bindings.Count + 1));
            _entries.EnsureCapacity(checked(_entries.Count + code.Code.Entries.Length + 1));
            _sources.EnsureCapacity(checked(_sources.Count + keys.Length));
            if (_entries.TryGetValue(location.Pc, out var previous)) Remove(previous.Owner.Retirement.Value);
~~~

### Publier les entrées compatibles sans écraser un propriétaire existant

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Runtime/Dynarec.Bindings.cs`

Code remplacé :
~~~csharp
                _table.Publish(location.Pc, code.Code.Address);
                SpillBytes = Math.Max(SpillBytes, code.Code.SpillBytes);
~~~

Nouveau code :
~~~csharp
                PublishEntry(location.Pc, code.Code.Address);
                foreach (NativeEntry entry in code.Code.Entries)
                    if (!_entries.ContainsKey(entry.Location.Pc))
                        PublishEntry(entry.Location.Pc, checked(code.Code.Address + entry.Offset));
                SpillBytes = Math.Max(SpillBytes, code.Code.SpillBytes);

                void PublishEntry(ulong pc, nint address)
                {
                    binding.Entries.Add(pc);
                    _entries.Add(pc, (binding, address));
                    _table.Publish(pc, address);
                }
~~~

### Annuler la publication de toutes les entrées en cas d échec

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Runtime/Dynarec.Bindings.cs`

Code remplacé :
~~~csharp
                RemoveIndex(location.Pc, keys);
                _table.Revoke(location.Pc);
                throw;
~~~

Nouveau code :
~~~csharp
                RemoveIndex(location.Pc, keys);
                foreach (ulong pc in binding.Entries)
                {
                    if (_entries.TryGetValue(pc, out var entry) && ReferenceEquals(entry.Owner, binding))
                    {
                        _entries.Remove(pc);
                        _table.Revoke(pc);
                    }
                }
                throw;
~~~

### Révoquer les alias avant de libérer leur code

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Runtime/Dynarec.Bindings.cs`

Code remplacé :
~~~csharp
            try { _table.Revoke(pc); }
            finally
            {
                RemoveIndex(pc, binding.Pages);
                binding.Code.Dispose();
            }
~~~

Nouveau code :
~~~csharp
            Exception? first = null;
            foreach (ulong address in binding.Entries)
            {
                _entries.Remove(address);
                try { _table.Revoke(address); }
                catch (Exception error) { first ??= error; }
            }
            try { RemoveIndex(pc, binding.Pages); }
            finally { binding.Code.Dispose(); }
            if (first is not null) throw Errors.Wrap(first);
~~~

### Valider les offsets et l unicité avant publication

Fichier : `src/RetroMediaLab.Chips/Common/Dynarec/Runtime/Dynarec.Cache.cs`

Code remplacé :
~~~csharp
        HostTarget target = image.Layout.Target;
        bool windows = target.System == HostSystem.Windows;
~~~

Nouveau code :
~~~csharp
        var entryLocations = new HashSet<TranslationLocation>();
        foreach (NativeEntry entry in image.Entries)
            if ((uint)entry.Offset >= (uint)image.Bytes || !entryLocations.Add(entry.Location))
                throw Errors.Create(ErrorCode.Code);
        HostTarget target = image.Layout.Target;
        bool windows = target.System == HostSystem.Windows;
~~~

### Raccorder le frontend à la recherche Common

Fichier : `src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.Compilation.Builder.cs`

Code remplacé :
~~~csharp
            private readonly Dynarec.TranslationLocation _key;
~~~

Nouveau code :
~~~csharp
            private readonly Dynarec.TranslationLocation _key;
            private readonly Dynarec.NativeRuntime _nativeRuntime;
~~~

### Recevoir le runtime propriétaire

Fichier : `src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.Compilation.Builder.cs`

Code remplacé :
~~~csharp
            internal InstructionEmitter(Dynarec.TranslationLocation key, CpuZ80<TBus> cpu)
~~~

Nouveau code :
~~~csharp
            internal InstructionEmitter(Dynarec.TranslationLocation key, CpuZ80<TBus> cpu,
                Dynarec.NativeRuntime nativeRuntime)
~~~

### Conserver le point d accès Common

Fichier : `src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.Compilation.Builder.cs`

Code remplacé :
~~~csharp
                _key = key;
~~~

Nouveau code :
~~~csharp
                _key = key;
                _nativeRuntime = nativeRuntime;
~~~

### Prologue autonome pour chaque entrée externe

Fichier : `src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.Compilation.Builder.cs`

Code remplacé :
~~~csharp
                _b.Effect(Dynarec.IrOp.BudgetGuard, Dynarec.Value.None, Dynarec.Value.None, Dynarec.Value.None,
                    immediate: Z80InstructionCompilationConstants.ContinuationBudget, auxiliary: _b.AddExit(key, [], false));
                Dynarec.Value entries = _b.Emit(Dynarec.IrOp.LoadState, Dynarec.DataType.I64,
                    auxiliary: Field(Z80InstructionCompilationConstants.NativeEntriesOffset));
                _b.Effect(Dynarec.IrOp.StoreState,
                    _b.Emit(Dynarec.IrOp.Add, Dynarec.DataType.I64, entries, _b.Constant(Dynarec.DataType.I64, 1)),
                    Dynarec.Value.None, Dynarec.Value.None, auxiliary: Field(Z80InstructionCompilationConstants.NativeEntriesOffset));
            }

~~~

Nouveau code :
~~~csharp
                EmitEntry(key);
            }

            private void EmitEntry(Dynarec.TranslationLocation location)
            {
                _b.Effect(Dynarec.IrOp.BudgetGuard, Dynarec.Value.None, Dynarec.Value.None, Dynarec.Value.None,
                    immediate: Z80InstructionCompilationConstants.ContinuationBudget,
                    auxiliary: _b.AddExit(location, [], false));
                Dynarec.Value entries = _b.Emit(Dynarec.IrOp.LoadState, Dynarec.DataType.I64,
                    auxiliary: Field(Z80InstructionCompilationConstants.NativeEntriesOffset));
                _b.Effect(Dynarec.IrOp.StoreState,
                    _b.Emit(Dynarec.IrOp.Add, Dynarec.DataType.I64, entries, _b.Constant(Dynarec.DataType.I64, 1)),
                    Dynarec.Value.None, Dynarec.Value.None,
                    auxiliary: Field(Z80InstructionCompilationConstants.NativeEntriesOffset));
            }

~~~

### Transmettre le runtime au traducteur

Fichier : `src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.Compilation.Compiler.cs`

Code remplacé :
~~~csharp
new InstructionEmitter(key, _cpu).Compile()
~~~

Nouveau code :
~~~csharp
new InstructionEmitter(key, _cpu, _runtime!).Compile()
~~~

### Couper la capture et déclarer les frontières réutilisables

Fichier : `src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.Compilation.Instructions.cs`

Code remplacé :
~~~csharp
                int limit = Math.Max(1, _translationCpu._nativeBlockInstructionLimit);
                for (int instruction = 0; instruction < limit; instruction++)
                {
                    uint address = _captureAddress;
                    InstructionBoundary(address);
~~~

Nouveau code :
~~~csharp
                int limit = Math.Max(1, _translationCpu._nativeBlockInstructionLimit);
                Dynarec.TranslationLocation? tail = null;
                for (int instruction = 0; instruction < limit; instruction++)
                {
                    uint address = _captureAddress;
                    if (instruction != 0)
                    {
                        var location = new Dynarec.TranslationLocation(address,
                            (ulong)Z80InstructionCompilationConstants.Stage.Boundary,
                            _key.Variant, _key.MemoryView, _key.Continuation);
                        if (_nativeRuntime.HasEntry(location))
                        {
                            tail = location;
                            break;
                        }

                        int body = _b.CreateBlock();
                        _b.Jump(body);
                        int entry = _b.CreateBlock();
                        _b.AddEntry(location, entry);
                        _b.SelectBlock(entry);
                        EmitEntry(location);
                        _b.Jump(body);
                        _b.SelectBlock(body);
                    }
                    InstructionBoundary(address);
~~~

### Associer tous les opcodes compilés à leur propriétaire

Fichier : `src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.Compilation.Instructions.cs`

Code remplacé :
~~~csharp
                        complete = EmitPage();
~~~

Nouveau code :
~~~csharp
                        _b.AddDependency(new(Z80InstructionCompilationConstants.CodeSpace,
                            (_captureAddress - 1) & Z80InstructionCompilationConstants.WordMask, 1, _key.Mode));
                        complete = EmitPage();
~~~

### Chaîner vers la destination réutilisée sans recopier son corps

Fichier : `src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.Compilation.Instructions.cs`

Code remplacé :
~~~csharp
                _b.Exit(Dynarec.ExitReason.None, Destination());
                // Captured opcodes are checked at each actual fetch. Operands remain live reads.
                _b.AddDependency(new(Z80InstructionCompilationConstants.CodeSpace, _key.Pc, 1, _key.Mode));
~~~

Nouveau code :
~~~csharp
                _b.Exit(Dynarec.ExitReason.None,
                    tail is { } location ? _b.AddExit(location, [], true) : Destination());
                // Every captured opcode belongs to this image; operands remain live reads.
~~~

### Nom distinct pour la destination finale

Fichier : `src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.Compilation.Instructions.cs`

Code remplacé :
~~~csharp
tail is { } location ? _b.AddExit(location, [], true) : Destination()
~~~

Nouveau code :
~~~csharp
tail is { } tailLocation ? _b.AddExit(tailLocation, [], true) : Destination()
~~~

### Validation du lot de réutilisation

Exécution x64 : suffixes partagés sans recompilation, clés de domaine complètes, invalidation et éviction du propriétaire avec révocation de ses entrées. Master System : états CPU et machine identiques aux 30 points du parcours de 24 images (cinq plafonds), puis aux 60 points du parcours de 240 images (plafond 16). Sur ce dernier : 3145 → 597 installations, 1823 → 0 recompilations de clés, aucune erreur Capacity, 9492688 octets d'arène libres. Les détails et limites figurent dans MasterSystem.Surcouts.md. Banc temporaire et sauvegardes retirés, banc normal reconstruit, manifeste actualisé. Build : zéro erreur ; avertissement NU1900 de consultation NuGet. Exécution ARM64/x86 non vérifiée sur l'hôte x64.

## Cache natif Z80 à 32 Mio

Fichier : `src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Constants/Z80.Compilation.Constants.cs`. Capacité portée à 32 Mio à la demande de l'utilisateur ; nouveau passage Debug dynarec blocs 32 à comparer aux 409,131 FPS obtenus avec 16 Mio.

Code remplacé :
~~~csharp
    internal const int ArenaBytes = 16 * 1024 * 1024;
~~~

Nouveau code :
~~~csharp
    internal const int ArenaBytes = 32 * 1024 * 1024;
~~~
