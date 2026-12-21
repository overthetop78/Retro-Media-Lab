using System.Runtime.InteropServices;
using RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Enums;
using Cpu6502CompilationConstants = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Constants.Cpu6502CompilationConstants;
using Cpu6502Constants = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Constants.Cpu6502Constants;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Op = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Enums.Cpu6502Operation;
using Mode = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Enums.Cpu6502AddressMode;
using Phase = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Enums.Cpu6502BusPhase;

namespace RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services;

public partial class Cpu6502
{
    private sealed unsafe partial class PortableFrontend
    {
        private Dynarec.IrRegion CompilePhase(Dynarec.TranslationLocation key)
            => new PhaseEmitter(key).Compile(MemoryMarshal.AsBytes(_metadata.AsSpan()));

        private sealed partial class PhaseEmitter
        {
            private readonly Dynarec.RegionBuilder _b;
            private readonly Dynarec.TranslationLocation _key;
            private Phase _phase;
            private Phase? _nextPhase;
            private uint _completedCycles;
            private uint _checkpointCycleBase;
            internal int EmittedInstructions { get; private set; }
            private Op _operation;
            private Mode _mode;
            private byte _repeated;
            private readonly bool _cmos;
            private readonly bool _decimalMode;
            private bool _stores;
            private bool _modifies;
            private readonly bool _single;
            private readonly bool _present;
            private readonly uint _cycles;
            private readonly uint _blockCycles;
            private readonly Dynarec.ExitReason _return;
            private Dynarec.Value _exitCondition = Dynarec.Value.None;

            private readonly CapturedInstruction[]? _instructions;
            private readonly bool _prepareEveryPhase;
            private byte? _expectedOpcode;
            private uint _expectedDescriptor;
            private Dynarec.Value _opcodeMismatch = Dynarec.Value.None;
            private Dynarec.Value _completionEnabled = Dynarec.Value.None;
            private Phase _completionNext;
            private Dynarec.Value _branchSampleEnabled = Dynarec.Value.None;
            private Dynarec.Value _branchSampleAccumulate = Dynarec.Value.None;

            internal PhaseEmitter(Dynarec.TranslationLocation key, CapturedInstruction[]? instructions = null, bool prepareEveryPhase = true)
            {
                _key = key;
                _instructions = instructions;
                _blockCycles = instructions is null ? Cpu6502CompilationConstants.MaximumPhaseCycles
                    : checked((uint)instructions.Length * Cpu6502CompilationConstants.MaximumPhaseCycles);
                _prepareEveryPhase = prepareEveryPhase;
                var variant = (Cpu6502Variant)(key.Mode & Cpu6502CompilationConstants.ModelMask);
                _phase = (Phase)((key.Mode >> Cpu6502CompilationConstants.PhaseKeyShift) & Cpu6502CompilationConstants.ByteMask);
                _operation = (Op)((key.Mode >> Cpu6502CompilationConstants.OperationKeyShift) & Cpu6502CompilationConstants.ByteMask);
                _mode = (Mode)((key.Mode >> Cpu6502CompilationConstants.AddressModeKeyShift) & Cpu6502CompilationConstants.ByteMask);
                _repeated = (byte)((key.Mode >> Cpu6502CompilationConstants.RepeatedKeyShift) & Cpu6502CompilationConstants.ByteMask);
                if (!Enum.IsDefined(variant) || !Enum.IsDefined(_phase)
                    || !Enum.IsDefined(_operation) || !Enum.IsDefined(_mode))
                    throw new InvalidOperationException(Cpu6502CompilationConstants.StateError);
                _cmos = variant != Cpu6502Variant.Nmos6502;
                _decimalMode = (key.Mode & (1UL << Cpu6502CompilationConstants.DecimalKeyShift)) != 0;
                _single = (key.Variant & Cpu6502CompilationConstants.SinglePhaseVariant) != 0;
                _present = (key.Variant & Cpu6502CompilationConstants.PresentOnlyVariant) != 0;
                _cycles = _present ? 0u : 1u;
                _return = _single || _present ? Dynarec.ExitReason.Stop : Dynarec.ExitReason.None;
                if (_cmos)
                {
                    var definition = new CmosInstruction(_operation, _mode, _repeated);
                    _stores = definition.Stores;
                    _modifies = definition.Modifies;
                }
                else
                {
                    var definition = new NmosInstruction(_operation, _mode);
                    _stores = definition.Stores;
                    _modifies = definition.Modifies;
                }
                _b = new(new(new Guid(Cpu6502CompilationConstants.FrontendId),
                    Cpu6502CompilationConstants.FrontendRevision, Cpu6502CompilationConstants.StateRevision,
                    Cpu6502CompilationConstants.HelperRevision), key, Cpu6502CompilationConstants.StateBytes, Fields);
                _entry = _b.CreateBlock();
                _b.SelectBlock(_entry);
                _b.Effect(Dynarec.IrOp.BudgetGuard, Dynarec.Value.None, Dynarec.Value.None,
                    Dynarec.Value.None, immediate: _blockCycles,
                    auxiliary: _b.AddExit(key, [], false));
            }

            private Dynarec.Value Const(uint value) => _b.Constant(Dynarec.DataType.I32, value);
            private Dynarec.Value Binary(Dynarec.IrOp operation, Dynarec.Value left, Dynarec.Value right)
                => BinaryValue(operation, left, right, Dynarec.DataType.I32);
            private Dynarec.Value Add(Dynarec.Value left, Dynarec.Value right) => Binary(Dynarec.IrOp.Add, left, right);
            private Dynarec.Value Subtract(Dynarec.Value left, Dynarec.Value right) => Binary(Dynarec.IrOp.Subtract, left, right);
            private Dynarec.Value And(Dynarec.Value left, Dynarec.Value right) => Binary(Dynarec.IrOp.And, left, right);
            private Dynarec.Value And(Dynarec.Value value, uint mask) => And(value, Const(mask));
            private Dynarec.Value Or(Dynarec.Value left, Dynarec.Value right) => Binary(Dynarec.IrOp.Or, left, right);
            private Dynarec.Value Xor(Dynarec.Value left, Dynarec.Value right) => Binary(Dynarec.IrOp.Xor, left, right);
            private Dynarec.Value Equal(Dynarec.Value left, Dynarec.Value right) => Binary(Dynarec.IrOp.Equal, left, right);
            private Dynarec.Value NotBool(Dynarec.Value value) => Xor(value, Const(1));
            private Dynarec.Value NonZero(Dynarec.Value value) => NotBool(Equal(value, Const(0)));
            private Dynarec.Value Byte(Dynarec.Value value) => And(value, Cpu6502CompilationConstants.ByteMask);
            private Dynarec.Value Word(Dynarec.Value value) => And(value, Cpu6502CompilationConstants.WordMask);
            private Dynarec.Value ShiftLeft(Dynarec.Value value, int bits) => Binary(Dynarec.IrOp.ShiftLeft, value, Const((uint)bits));
            private Dynarec.Value ShiftRight(Dynarec.Value value, int bits) => Binary(Dynarec.IrOp.ShiftRight, value, Const((uint)bits));
            private Dynarec.Value Load(Cpu6502CompilationConstants.Word word) => _directRegisters is not null && (int)word < Cpu6502CompilationConstants.CachedRegisterCount
                ? _directRegisters[(int)word] : LoadState(Cpu6502CompilationConstants.Offset(word), Dynarec.DataType.I32);

            private void Store(Cpu6502CompilationConstants.Word word, Dynarec.Value value)
            {
                value = word switch
                {
                    Cpu6502CompilationConstants.Word.Pc or Cpu6502CompilationConstants.Word.InstructionAddress or Cpu6502CompilationConstants.Word.Base or Cpu6502CompilationConstants.Word.Address or Cpu6502CompilationConstants.Word.Vector
                        => Word(value),
                    Cpu6502CompilationConstants.Word.A or Cpu6502CompilationConstants.Word.X or Cpu6502CompilationConstants.Word.Y or Cpu6502CompilationConstants.Word.S or Cpu6502CompilationConstants.Word.P
                        or Cpu6502CompilationConstants.Word.FlagsBefore or Cpu6502CompilationConstants.Word.Low or Cpu6502CompilationConstants.Word.Pointer or Cpu6502CompilationConstants.Word.Data
                        or Cpu6502CompilationConstants.Word.NopRemaining or Cpu6502CompilationConstants.Word.Operation or Cpu6502CompilationConstants.Word.AddressMode
                        or Cpu6502CompilationConstants.Word.RepeatedCycles or Cpu6502CompilationConstants.Word.Phase => Byte(value),
                    _ => value
                };
                if (_directRegisters is not null && (int)word < Cpu6502CompilationConstants.CachedRegisterCount)
                    _directRegisters[(int)word] = value;
                StoreState(Cpu6502CompilationConstants.Offset(word), value);
            }

            private void Next(Phase next)
            {
                _nextPhase = next;
                Store(Cpu6502CompilationConstants.Word.Phase, Const((uint)next));
            }
            private void Next(Dynarec.Value condition, Phase yes, Phase no)
            {
                _nextPhase = no;
                _exitCondition = condition;
                Store(Cpu6502CompilationConstants.Word.Phase, Choose(condition, Const((uint)yes), Const((uint)no)));
            }
            private int Destination(bool effectCommitted = true)
            {
                Dynarec.Value pc = Unary(Dynarec.IrOp.ZeroExtend,
                    Load(Cpu6502CompilationConstants.Word.Pc), Dynarec.DataType.I64);
                if (_directRegisters is null)
                {
                    Dynarec.Value phase = And(ShiftRight(Load(Cpu6502CompilationConstants.Word.ModeLow),
                        Cpu6502CompilationConstants.PhaseKeyShift), Cpu6502CompilationConstants.ByteMask);
                    pc = Choose(Equal(phase, Const((uint)Phase.Opcode)), pc,
                        _b.Constant(Dynarec.DataType.I64, Cpu6502CompilationConstants.PhaseRecipeKeyPc));
                }
                return _b.AddExit(new(0, 0, 0, 0), [], effectCommitted,
                [
                    new(Dynarec.LocationField.Pc, pc),
                    new(Dynarec.LocationField.Mode, LoadState(Cpu6502CompilationConstants.Offset(
                        Cpu6502CompilationConstants.Word.ModeLow), Dynarec.DataType.I64)),
                    new(Dynarec.LocationField.Variant, LoadState(Cpu6502CompilationConstants.Offset(
                        Cpu6502CompilationConstants.Word.VariantLow), Dynarec.DataType.I64))
                ]);
            }
            private uint CallbackOffset(uint cycles) => checked(_completedCycles - _checkpointCycleBase + cycles);
            private void Call(int helper, ReadOnlySpan<Dynarec.Value> arguments, uint? cycles = null)
                => CallService(helper, null, arguments, CallbackOffset(cycles ?? _cycles),
                    true);

            private void Complete()
            {
                Complete(Const(1));
                _nextPhase = Phase.Opcode;
            }

            private void Complete(Dynarec.Value enabled, Phase next = Phase.Opcode)
            {
                if (!_completionEnabled.IsNone)
                    throw new InvalidOperationException(Cpu6502CompilationConstants.StateError);
                _completionEnabled = enabled;
                _completionNext = next;
            }

            private void SampleBranch(Dynarec.Value enabled, Dynarec.Value accumulate)
            {
                if (!_branchSampleEnabled.IsNone)
                    throw new InvalidOperationException(Cpu6502CompilationConstants.StateError);
                _branchSampleEnabled = enabled;
                _branchSampleAccumulate = accumulate;
            }

            private Dynarec.Value EmitEndCycle(uint totalCycles)
            {
                Dynarec.Value prepare = Const(_prepareEveryPhase ? 1u : 0u);
                uint cycles = checked(totalCycles - _checkpointCycleBase);
                if (_cmos && _phase == Phase.Opcode)
                    return CallService(Cpu6502CompilationConstants.FinishOpcodeAndEndCycleHelper, Dynarec.DataType.I32,
                        [prepare], cycles);
                if (!_completionEnabled.IsNone || !_branchSampleEnabled.IsNone)
                {
                    Dynarec.Value complete = _completionEnabled.IsNone ? Const(0) : _completionEnabled;
                    Dynarec.Value sample = _branchSampleEnabled.IsNone ? Const(0) : _branchSampleEnabled;
                    Dynarec.Value accumulate = _branchSampleAccumulate.IsNone
                        ? Const(0) : _branchSampleAccumulate;
                    return CallService(Cpu6502CompilationConstants.FinishPhaseHelper, Dynarec.DataType.I32,
                        [Const((uint)_completionNext), complete, sample, accumulate, prepare], cycles);
                }
                return CallService(Cpu6502CompilationConstants.EndCycleHelper, Dynarec.DataType.I32, [prepare], cycles);
            }

            private Dynarec.Value Read(Dynarec.Value address, bool sync = false)
            {
                Dynarec.Value encoded = CallService(Cpu6502CompilationConstants.ReadHelper, Dynarec.DataType.I32,
                    [Word(address), Const(sync ? 1u : 0u)], CallbackOffset(0));
                Guard(Equal(And(encoded, Cpu6502CompilationConstants.ReadSuccess), Const(0)), Destination(), _return, checked(_completedCycles + _cycles));
                return Byte(encoded);
            }

            private void Write(Dynarec.Value address, Dynarec.Value value)
            {
                Dynarec.Value encoded = CallService(Cpu6502CompilationConstants.WriteHelper, Dynarec.DataType.I32, [Word(address), Byte(value)], CallbackOffset(0));
                Guard(Equal(And(encoded, Cpu6502CompilationConstants.ReadSuccess), Const(0)), Destination(), _return, checked(_completedCycles + _cycles));
            }

            internal Dynarec.IrRegion Compile(ReadOnlySpan<byte> snapshot)
            {
                Checkpoint(_key.Pc, 0);
                uint totalCycles;
                int instructionIndex = 0;
                Dynarec.Value finalDeadline = Dynarec.Value.None;
                while (true)
                {
                    _nextPhase = null;
                    _exitCondition = Dynarec.Value.None;
                    _opcodeMismatch = Dynarec.Value.None;
                    _completionEnabled = Dynarec.Value.None;
                    _completionNext = Phase.Opcode;
                    _branchSampleEnabled = Dynarec.Value.None;
                    _branchSampleAccumulate = Dynarec.Value.None;
                    if (_phase == Phase.Opcode && _instructions is not null)
                    {
                        CapturedInstruction instruction = _instructions[instructionIndex];
                        _expectedOpcode = instruction.Opcode;
                        _expectedDescriptor = instruction.Descriptor;
                        _operation = (Op)(instruction.Descriptor & Cpu6502CompilationConstants.ByteMask);
                        _mode = (Mode)((instruction.Descriptor >> Cpu6502CompilationConstants.MetadataModeShift) & Cpu6502CompilationConstants.ByteMask);
                        _repeated = (byte)(instruction.Descriptor >> Cpu6502CompilationConstants.MetadataRepeatedShift);
                        if (_cmos)
                        {
                            var definition = new CmosInstruction(_operation, _mode, _repeated);
                            _stores = definition.Stores;
                            _modifies = definition.Modifies;
                        }
                        else
                        {
                            var definition = new NmosInstruction(_operation, _mode);
                            _stores = definition.Stores;
                            _modifies = definition.Modifies;
                        }
                        if (_completedCycles != 0)
                        {
                            EnterCapturedInstruction(instruction, reusable: true);
                            Guard(NotBool(Equal(Load(Cpu6502CompilationConstants.Word.Pc), Const(instruction.Address))),
                                Destination(), Dynarec.ExitReason.None, _completedCycles);
                        }
                    }
                    if (_prepareEveryPhase && _phase != Phase.Opcode)
                    {
                        Dynarec.Value state = CallService(Cpu6502CompilationConstants.BeforePhaseHelper, Dynarec.DataType.I32, [], CallbackOffset(0));
                        Guard(Equal(state, Const(Cpu6502CompilationConstants.PhaseConsumed)), Destination(),
                            _single || _present ? Dynarec.ExitReason.Stop : Dynarec.ExitReason.Invalidated, _completedCycles);
                        Guard(Equal(state, Const(Cpu6502CompilationConstants.PhaseChanged)), Destination(), Dynarec.ExitReason.Invalidated, _completedCycles);
                    }
                    EmitPhase();
                    totalCycles = checked(_completedCycles + _cycles);
                    Dynarec.Value deadline = EmitEndCycle(totalCycles);
                    finalDeadline = deadline;
                    if (!_opcodeMismatch.IsNone)
                    {
                        BeginIf(_opcodeMismatch);
                        Call(Cpu6502CompilationConstants.InvalidateCodeHelper, [], _cycles);
                        EndIf();
                        Guard(_opcodeMismatch, Destination(), Dynarec.ExitReason.Invalidated, totalCycles);
                    }
                    if (!_exitCondition.IsNone)
                        break; // The terminal retains both native chaining slots.
                    if (_single || _present || _nextPhase is not Phase nextPhase ||
                        totalCycles >= _blockCycles)
                        break;
                    if (nextPhase == Phase.Opcode)
                    {
                        if (_instructions is null || _instructions[instructionIndex].EndsBlock ||
                            ++instructionIndex == _instructions.Length)
                            break;
                    }
                    Guard(deadline, Destination(), Dynarec.ExitReason.Budget, totalCycles);
                    _completedCycles = totalCycles;
                    _phase = nextPhase;
                }
                if (!_single && !_present)
                    Guard(finalDeadline, Destination(), Dynarec.ExitReason.Budget, totalCycles);
                if (_instructions is not null)
                {
                    EmittedInstructions = Math.Min(_instructions.Length, instructionIndex + 1);
                    snapshot = snapshot[..(EmittedInstructions * Cpu6502CompilationConstants.CapturedInstructionBytes)];
                }
                // RTI ends this native instruction quantum before its arbitrary return PC.
                // The frontend can rejoin an existing block instead of compiling a suffix.
                Dynarec.ExitReason reason = _return;
                if (reason == Dynarec.ExitReason.None && _operation == Op.Rti
                    && _phase == Phase.PullHigh
                    && (_key.Variant & Cpu6502CompilationConstants.AtomicReadVariant) != 0)
                    reason = Dynarec.ExitReason.Budget;
                return FinishRegion(totalCycles, reason);
            }

            private void Opcode()
            {
                Dynarec.Value encoded = CallService(Cpu6502CompilationConstants.ReadOpcodeHelper, Dynarec.DataType.I32, [], CallbackOffset(0));
                Guard(NonZero(And(encoded, Cpu6502CompilationConstants.OpcodePhaseConsumed)), Destination(),
                    _single || _present ? Dynarec.ExitReason.Stop : Dynarec.ExitReason.Invalidated, _completedCycles);
                Guard(NonZero(And(encoded, Cpu6502CompilationConstants.OpcodePhaseChanged)), Destination(),
                    Dynarec.ExitReason.Invalidated, _completedCycles);
                Guard(Equal(And(encoded, Cpu6502CompilationConstants.ReadSuccess), Const(0)),
                    Destination(), _return, checked(_completedCycles + _cycles));
                Guard(NonZero(And(encoded, Cpu6502CompilationConstants.OpcodeDiverted)), Destination(),
                    _return, checked(_completedCycles + _cycles));
                Dynarec.Value opcode = Byte(encoded);
                if (_expectedOpcode is byte expected)
                    _opcodeMismatch = NotBool(Equal(opcode, Const(expected)));
                Store(Cpu6502CompilationConstants.Word.Pc, Add(Load(Cpu6502CompilationConstants.Word.Pc), Const(1)));
                if (_expectedOpcode.HasValue)
                {
                    PublishDescriptor(Const(_expectedDescriptor));
                    BeginIf(_opcodeMismatch);
                    Call(Cpu6502CompilationConstants.DecodeActualOpcodeHelper, [opcode]);
                    EndIf();
                }
                else
                {
                    Dynarec.Value address = Unary(Dynarec.IrOp.ZeroExtend,
                        ShiftLeft(opcode, Cpu6502CompilationConstants.MetadataWordShift), Dynarec.DataType.I64);
                    Dynarec.Value descriptor = ReadNativeMemory(address, Dynarec.DataType.I32,
                        new Dynarec.MemoryAccess(Cpu6502CompilationConstants.MetadataSpace,
                            Cpu6502CompilationConstants.MetadataWordBytes, Cpu6502CompilationConstants.MetadataWordBytes,
                            false, false, Cpu6502CompilationConstants.ReadMetadataHelper), CallbackOffset(_cycles));
                    PublishDescriptor(descriptor);
                }
                if (_expectedOpcode.HasValue)
                    _nextPhase = (Phase)(_expectedDescriptor >> Cpu6502CompilationConstants.MetadataPhaseShift);
            }

            private void PublishDescriptor(Dynarec.Value descriptor)
            {
                Store(Cpu6502CompilationConstants.Word.Operation, Byte(descriptor));
                Store(Cpu6502CompilationConstants.Word.AddressMode, Byte(ShiftRight(descriptor, Cpu6502CompilationConstants.MetadataModeShift)));
                Store(Cpu6502CompilationConstants.Word.RepeatedCycles, Byte(ShiftRight(descriptor, Cpu6502CompilationConstants.MetadataRepeatedShift)));
                Store(Cpu6502CompilationConstants.Word.NopRemaining, Load(Cpu6502CompilationConstants.Word.RepeatedCycles));
                Store(Cpu6502CompilationConstants.Word.Phase, Byte(ShiftRight(descriptor, Cpu6502CompilationConstants.MetadataPhaseShift)));
            }

            private void EmitPhase()
            {
                Dynarec.Value value;
                switch (_phase)
                {
                    case Phase.Opcode:
                        Opcode(); break;
                    case Phase.OperandLow:
                        OperandLow(); break;
                    case Phase.OperandHigh:
                        OperandHigh(); break;
                    case Phase.ZeroIndex:
                        Read(Load(Cpu6502CompilationConstants.Word.Pointer));
                        Store(Cpu6502CompilationConstants.Word.Pointer, Add(Load(Cpu6502CompilationConstants.Word.Pointer), Index()));
                        if (_mode == Mode.IndexedIndirect) Next(Phase.PointerLow);
                        else
                        {
                            Store(Cpu6502CompilationConstants.Word.Address, Load(Cpu6502CompilationConstants.Word.Pointer));
                            Store(Cpu6502CompilationConstants.Word.Base, Load(Cpu6502CompilationConstants.Word.Pointer));
                            BeginData();
                        }
                        break;
                    case Phase.PointerLow:
                        value = Read(Load(Cpu6502CompilationConstants.Word.Pointer));
                        Store(Cpu6502CompilationConstants.Word.Low, value); Next(Phase.PointerHigh); break;
                    case Phase.PointerHigh:
                        value = Read(Byte(Add(Load(Cpu6502CompilationConstants.Word.Pointer), Const(1))));
                        Store(Cpu6502CompilationConstants.Word.Base, Pair(Load(Cpu6502CompilationConstants.Word.Low), value));
                        FinishAddress(); break;
                    case Phase.IndexedRead:
                        if (_cmos)
                        {
                            Dynarec.Value usePc = _mode == Mode.IndirectIndexed ? Const(1) : PageCrossing();
                            value = Choose(usePc, Word(Subtract(Load(Cpu6502CompilationConstants.Word.Pc), Const(1))), Load(Cpu6502CompilationConstants.Word.Address));
                        }
                        else value = Or(And(Load(Cpu6502CompilationConstants.Word.Base), Cpu6502Constants.PageMask), Byte(Load(Cpu6502CompilationConstants.Word.Address)));
                        Read(value); BeginData(); break;
                    case Phase.Data:
                        if (_stores)
                        {
                            Write(Load(Cpu6502CompilationConstants.Word.Address), Load(Cpu6502CompilationConstants.Word.Data)); Complete();
                        }
                        else
                        {
                            value = Read(Load(Cpu6502CompilationConstants.Word.Address));
                            if (_modifies) { Store(Cpu6502CompilationConstants.Word.Data, value); Next(Phase.RmwOriginal); }
                            else if (_cmos) FinishRead(value);
                            else { ReadOperation(value); Complete(); }
                        }
                        break;
                    case Phase.RmwOriginal:
                        if (_cmos)
                        {
                            Call(Cpu6502CompilationConstants.MemoryLockHelper, [Const(1)], 0);
                            Read(Load(Cpu6502CompilationConstants.Word.Address));
                        }
                        else Write(Load(Cpu6502CompilationConstants.Word.Address), Load(Cpu6502CompilationConstants.Word.Data));
                        Store(Cpu6502CompilationConstants.Word.Data, ModifyValue(Load(Cpu6502CompilationConstants.Word.Data)));
                        Next(Phase.RmwResult); break;
                    case Phase.RmwResult:
                        Write(Load(Cpu6502CompilationConstants.Word.Address), Load(Cpu6502CompilationConstants.Word.Data));
                        if (_cmos) Call(Cpu6502CompilationConstants.MemoryLockHelper, [Const(0)]);
                        else ModifiedOperation(Load(Cpu6502CompilationConstants.Word.Data));
                        Complete(); break;
                    case Phase.Implied:
                        Read(Load(Cpu6502CompilationConstants.Word.Pc));
                        if (_operation is Op.Pha or Op.Php or Op.Phx or Op.Phy)
                            Next(Phase.StackPush);
                        else if (_operation is Op.Pla or Op.Plp or Op.Plx or Op.Ply or Op.Rts or Op.Rti)
                            Next(Phase.StackDummy);
                        else { ImpliedOperation(); Complete(); }
                        break;
                    case Phase.BranchTaken:
                        Read(Load(Cpu6502CompilationConstants.Word.Pc));
                        Store(Cpu6502CompilationConstants.Word.Base, Load(Cpu6502CompilationConstants.Word.Pc));
                        value = Binary(Dynarec.IrOp.ShiftArithmetic,
                            ShiftLeft(Load(Cpu6502CompilationConstants.Word.Low), Cpu6502CompilationConstants.ByteSignExtendShift), Const((uint)Cpu6502CompilationConstants.ByteSignExtendShift));
                        Store(Cpu6502CompilationConstants.Word.Pc, Add(Load(Cpu6502CompilationConstants.Word.Pc), value));
                        value = NotBool(Equal(And(Load(Cpu6502CompilationConstants.Word.Pc), Cpu6502Constants.PageMask), And(Load(Cpu6502CompilationConstants.Word.Base), Cpu6502Constants.PageMask)));
                        Next(value, Phase.BranchCross, Phase.Opcode);
                        Complete(NotBool(value)); break;
                    case Phase.BranchCross:
                        Read(Or(And(Load(Cpu6502CompilationConstants.Word.Base), Cpu6502Constants.PageMask), Byte(Load(Cpu6502CompilationConstants.Word.Pc))));
                        if (!_cmos) SampleBranch(Const(1), Const(1));
                        Complete(); break;
                    case Phase.StackPush:
                        value = _operation switch
                        {
                            Op.Pha => Load(Cpu6502CompilationConstants.Word.A), Op.Phx => Load(Cpu6502CompilationConstants.Word.X), Op.Phy => Load(Cpu6502CompilationConstants.Word.Y),
                            _ => Or(Load(Cpu6502CompilationConstants.Word.P), Const(Break | Unused))
                        };
                        Write(StackAddress(), value);
                        Store(Cpu6502CompilationConstants.Word.S, Subtract(Load(Cpu6502CompilationConstants.Word.S), Const(1)));
                        Complete(); break;
                    case Phase.StackDummy:
                        Read(StackAddress()); Store(Cpu6502CompilationConstants.Word.S, Add(Load(Cpu6502CompilationConstants.Word.S), Const(1)));
                        Next(_operation == Op.Rti ? Phase.PullStatus : _operation == Op.Rts ? Phase.PullLow : Phase.StackPull);
                        break;
                    case Phase.StackPull:
                        value = Read(StackAddress());
                        if (_operation is Op.Pla or Op.Plx or Op.Ply)
                            Store(_operation == Op.Pla ? Cpu6502CompilationConstants.Word.A : _operation == Op.Plx ? Cpu6502CompilationConstants.Word.X : Cpu6502CompilationConstants.Word.Y, Nz(value));
                        else Store(Cpu6502CompilationConstants.Word.P, Or(And(value, unchecked((uint)~Break)), Const(Unused)));
                        Complete(); break;
                    case Phase.PullStatus:
                        value = Read(StackAddress());
                        Store(Cpu6502CompilationConstants.Word.P, Or(And(value, unchecked((uint)~Break)), Const(Unused)));
                        Store(Cpu6502CompilationConstants.Word.S, Add(Load(Cpu6502CompilationConstants.Word.S), Const(1))); Next(Phase.PullLow); break;
                    case Phase.PullLow:
                        value = Read(StackAddress()); Store(Cpu6502CompilationConstants.Word.Low, value);
                        Store(Cpu6502CompilationConstants.Word.S, Add(Load(Cpu6502CompilationConstants.Word.S), Const(1))); Next(Phase.PullHigh); break;
                    case Phase.PullHigh:
                        value = Read(StackAddress()); Store(Cpu6502CompilationConstants.Word.Address, Pair(Load(Cpu6502CompilationConstants.Word.Low), value));
                        if (_operation == Op.Rts) Next(Phase.ReturnRead);
                        else { Store(Cpu6502CompilationConstants.Word.Pc, Load(Cpu6502CompilationConstants.Word.Address)); Complete(); }
                        break;
                    case Phase.ReturnRead:
                        Read(Load(Cpu6502CompilationConstants.Word.Address)); Store(Cpu6502CompilationConstants.Word.Pc, Add(Load(Cpu6502CompilationConstants.Word.Address), Const(1)));
                        Complete(); break;
                    case Phase.JsrDummy:
                        Read(StackAddress()); Next(Phase.PushHigh); break;
                    case Phase.PushHigh:
                        Write(StackAddress(), ShiftRight(Load(Cpu6502CompilationConstants.Word.Pc), Cpu6502Constants.HighByteShift));
                        Store(Cpu6502CompilationConstants.Word.S, Subtract(Load(Cpu6502CompilationConstants.Word.S), Const(1))); Next(Phase.PushLow); break;
                    case Phase.PushLow:
                        Write(StackAddress(), Byte(Load(Cpu6502CompilationConstants.Word.Pc)));
                        Store(Cpu6502CompilationConstants.Word.S, Subtract(Load(Cpu6502CompilationConstants.Word.S), Const(1)));
                        if (_operation == Op.Jsr)
                            Next(NonZero(Load(Cpu6502CompilationConstants.Word.HardwareInterrupt)), Phase.PushStatus, Phase.OperandHigh);
                        else Next(Phase.PushStatus);
                        break;
                    case Phase.BrkPadding:
                        Read(Load(Cpu6502CompilationConstants.Word.Pc)); Store(Cpu6502CompilationConstants.Word.Pc, Add(Load(Cpu6502CompilationConstants.Word.Pc), Const(1)));
                        Store(Cpu6502CompilationConstants.Word.Vector, Const(Cpu6502Constants.IrqVector)); Next(Phase.PushHigh); break;
                    case Phase.InterruptOpcode:
                        Read(Load(Cpu6502CompilationConstants.Word.Pc), sync: true); Next(Phase.InterruptDummy); break;
                    case Phase.InterruptDummy:
                        Read(Load(Cpu6502CompilationConstants.Word.Pc)); Next(Phase.PushHigh); break;
                    case Phase.PushStatus:
                        value = Choose(NonZero(Load(Cpu6502CompilationConstants.Word.HardwareInterrupt)),
                            And(Or(Load(Cpu6502CompilationConstants.Word.P), Const(Unused)), unchecked((uint)~Break)),
                            Or(Load(Cpu6502CompilationConstants.Word.P), Const(Unused | Break)));
                        Write(StackAddress(), value);
                        if (_cmos) Call(Cpu6502CompilationConstants.ResolveVectorHelper, []);
                        Store(Cpu6502CompilationConstants.Word.S, Subtract(Load(Cpu6502CompilationConstants.Word.S), Const(1)));
                        Store(Cpu6502CompilationConstants.Word.P, _cmos
                            ? And(Or(Load(Cpu6502CompilationConstants.Word.P), Const(InterruptDisable)), unchecked((uint)~Decimal))
                            : Or(Load(Cpu6502CompilationConstants.Word.P), Const(InterruptDisable)));
                        if (!_cmos) Call(Cpu6502CompilationConstants.ResolveVectorHelper, []);
                        Next(Phase.VectorLow); break;
                    case Phase.VectorLow:
                        value = Read(Load(Cpu6502CompilationConstants.Word.Vector)); Store(Cpu6502CompilationConstants.Word.Low, value); Next(Phase.VectorHigh); break;
                    case Phase.VectorHigh:
                        value = Read(Word(Add(Load(Cpu6502CompilationConstants.Word.Vector), Const(1))));
                        Store(Cpu6502CompilationConstants.Word.Pc, Pair(Load(Cpu6502CompilationConstants.Word.Low), value)); Complete(); break;
                    case Phase.JumpIndirectLow:
                        value = Read(Load(Cpu6502CompilationConstants.Word.Base)); Store(Cpu6502CompilationConstants.Word.Low, value);
                        Next(_cmos && _mode != Mode.Indirect ? Phase.JumpIndirectCarry : Phase.JumpIndirectHigh);
                        break;
                    case Phase.JumpIndirectHigh:
                        value = Read(Or(And(Load(Cpu6502CompilationConstants.Word.Base), Cpu6502Constants.PageMask), Byte(Add(Load(Cpu6502CompilationConstants.Word.Base), Const(1)))));
                        if (_cmos) Next(Phase.JumpIndirectCarry);
                        else { Store(Cpu6502CompilationConstants.Word.Pc, Pair(Load(Cpu6502CompilationConstants.Word.Low), value)); Complete(); }
                        break;
                    case Phase.ResetFirst:
                        Read(Load(Cpu6502CompilationConstants.Word.Pc)); Next(_cmos ? Phase.ResetStackFirst : Phase.ResetSecond); break;
                    case Phase.ResetSecond:
                        if (_cmos) throw new InvalidOperationException(Cpu6502CompilationConstants.StateError);
                        Read(Load(Cpu6502CompilationConstants.Word.Pc)); Next(Phase.ResetStackFirst); break;
                    case Phase.ResetStackFirst:
                        if (_cmos) Write(StackAddress(), ShiftRight(Load(Cpu6502CompilationConstants.Word.Pc), Cpu6502Constants.HighByteShift));
                        else Read(StackAddress());
                        Store(Cpu6502CompilationConstants.Word.S, Subtract(Load(Cpu6502CompilationConstants.Word.S), Const(1))); Next(Phase.ResetStackSecond); break;
                    case Phase.ResetStackSecond:
                        if (_cmos) Write(StackAddress(), Byte(Load(Cpu6502CompilationConstants.Word.Pc)));
                        else Read(StackAddress());
                        Store(Cpu6502CompilationConstants.Word.S, Subtract(Load(Cpu6502CompilationConstants.Word.S), Const(1))); Next(Phase.ResetStackThird); break;
                    case Phase.ResetStackThird:
                        if (_cmos) Write(StackAddress(), And(Or(Load(Cpu6502CompilationConstants.Word.P), Const(Unused)), unchecked((uint)~Break)));
                        else Read(StackAddress());
                        Store(Cpu6502CompilationConstants.Word.S, Subtract(Load(Cpu6502CompilationConstants.Word.S), Const(1)));
                        Store(Cpu6502CompilationConstants.Word.P, _cmos
                            ? And(Or(Load(Cpu6502CompilationConstants.Word.P), Const(InterruptDisable)), unchecked((uint)~Decimal))
                            : Or(Load(Cpu6502CompilationConstants.Word.P), Const(InterruptDisable)));
                        Next(Phase.ResetVectorLow); break;
                    case Phase.ResetVectorLow:
                        value = Read(Const(Cpu6502Constants.ResetVector)); Store(Cpu6502CompilationConstants.Word.Low, value); Next(Phase.ResetVectorHigh); break;
                    case Phase.ResetVectorHigh:
                        value = Read(Const(Cpu6502Constants.ResetVector + 1u)); Store(Cpu6502CompilationConstants.Word.Pc, Pair(Load(Cpu6502CompilationConstants.Word.Low), value));
                        Call(Cpu6502CompilationConstants.ResetCompleteHelper, []); break;
                    case Phase.DecimalAdjust:
                        if (!_cmos) throw new InvalidOperationException(Cpu6502CompilationConstants.StateError);
                        Read(Load(Cpu6502CompilationConstants.Word.Pc)); ReadOperation(Load(Cpu6502CompilationConstants.Word.Data)); Complete(); break;
                    case Phase.JumpIndexed:
                        if (!_cmos) throw new InvalidOperationException(Cpu6502CompilationConstants.StateError);
                        Read(Word(Subtract(Load(Cpu6502CompilationConstants.Word.Pc), Const(2))));
                        Store(Cpu6502CompilationConstants.Word.Base, Add(Load(Cpu6502CompilationConstants.Word.Base), Load(Cpu6502CompilationConstants.Word.X))); Next(Phase.JumpIndirectLow); break;
                    case Phase.JumpIndirectCarry:
                        if (!_cmos) throw new InvalidOperationException(Cpu6502CompilationConstants.StateError);
                        value = Read(Word(Add(Load(Cpu6502CompilationConstants.Word.Base), Const(1))));
                        Store(Cpu6502CompilationConstants.Word.Pc, Pair(Load(Cpu6502CompilationConstants.Word.Low), value)); Complete(); break;
                    case Phase.NopRepeat:
                        if (!_cmos) throw new InvalidOperationException(Cpu6502CompilationConstants.StateError);
                        Read(Load(Cpu6502CompilationConstants.Word.Pc)); Store(Cpu6502CompilationConstants.Word.NopRemaining, Subtract(Load(Cpu6502CompilationConstants.Word.NopRemaining), Const(1)));
                        Next(Equal(Load(Cpu6502CompilationConstants.Word.NopRemaining), Const(0)), Phase.OperandLow, Phase.NopRepeat); break;
                    case Phase.JamOperand:
                    case Phase.JamHigh:
                    case Phase.JamLowFirst:
                    case Phase.JamLowSecond:
                    case Phase.Jammed:
                        if (_cmos) throw new InvalidOperationException(Cpu6502CompilationConstants.StateError);
                        if (_phase == Phase.JamOperand) { Read(Load(Cpu6502CompilationConstants.Word.Pc)); Next(Phase.JamHigh); }
                        else if (_phase == Phase.JamHigh) { Read(Const(Cpu6502Constants.JamBusAddress)); Next(Phase.JamLowFirst); }
                        else if (_phase == Phase.JamLowFirst) { Read(Const(Cpu6502Constants.IrqVector)); Next(Phase.JamLowSecond); }
                        else if (_phase == Phase.JamLowSecond) { Read(Const(Cpu6502Constants.IrqVector)); Complete(Const(1), Phase.Jammed); }
                        else Read(Const(Cpu6502Constants.JamBusAddress));
                        break;
                    default:
                        throw new InvalidOperationException(Cpu6502CompilationConstants.StateError);
                }
            }
        }
    }
}
