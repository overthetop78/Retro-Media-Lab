using System.Runtime.InteropServices;
using RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Enums;
using Cpu6502JitConstants = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Constants.Cpu6502JitConstants;
using Cpu6502Constants = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Constants.Cpu6502Constants;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Jit;
using Op = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Enums.Cpu6502Operation;
using Mode = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Enums.Cpu6502AddressMode;
using Phase = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Enums.Cpu6502BusPhase;

namespace RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services;

public partial class Cpu6502
{
    private sealed unsafe partial class PortableFrontend
    {
        private Dynarec.IrBlock CompilePhase(Dynarec.Key key)
            => new PhaseEmitter(key).Compile(MemoryMarshal.AsBytes(_metadata.AsSpan()));

        private sealed partial class PhaseEmitter
        {
            private readonly Dynarec.Builder _b;
            private readonly Dynarec.Key _key;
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
            private readonly Dynarec.Exit _return;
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

            internal PhaseEmitter(Dynarec.Key key, CapturedInstruction[]? instructions = null, bool prepareEveryPhase = true)
            {
                _key = key;
                _instructions = instructions;
                _prepareEveryPhase = prepareEveryPhase;
                var variant = (Cpu6502Variant)(key.Mode & Cpu6502JitConstants.ModelMask);
                _phase = (Phase)((key.Mode >> Cpu6502JitConstants.PhaseKeyShift) & Cpu6502JitConstants.ByteMask);
                _operation = (Op)((key.Mode >> Cpu6502JitConstants.OperationKeyShift) & Cpu6502JitConstants.ByteMask);
                _mode = (Mode)((key.Mode >> Cpu6502JitConstants.AddressModeKeyShift) & Cpu6502JitConstants.ByteMask);
                _repeated = (byte)((key.Mode >> Cpu6502JitConstants.RepeatedKeyShift) & Cpu6502JitConstants.ByteMask);
                if (!Enum.IsDefined(variant) || !Enum.IsDefined(_phase)
                    || !Enum.IsDefined(_operation) || !Enum.IsDefined(_mode))
                    throw new InvalidOperationException(Cpu6502JitConstants.StateError);
                _cmos = variant != Cpu6502Variant.Nmos6502;
                _decimalMode = (key.Mode & (1UL << Cpu6502JitConstants.DecimalKeyShift)) != 0;
                _single = (key.Variant & Cpu6502JitConstants.SinglePhaseVariant) != 0;
                _present = (key.Variant & Cpu6502JitConstants.PresentOnlyVariant) != 0;
                _cycles = _present ? 0u : 1u;
                _return = _single || _present ? Dynarec.Exit.Stopped : Dynarec.Exit.Dispatch;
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
                _b = new Dynarec.Builder(key, Cpu6502JitConstants.StateBytes, floatingStatusObservable: false);
            }

            private Dynarec.Value Const(uint value) => _b.Constant(value);
            private Dynarec.Value Binary(Dynarec.IrOp operation, Dynarec.Value left, Dynarec.Value right)
                => _b.Binary(operation, left, right, Dynarec.IrType.I32);
            private Dynarec.Value Add(Dynarec.Value left, Dynarec.Value right) => Binary(Dynarec.IrOp.Add, left, right);
            private Dynarec.Value Subtract(Dynarec.Value left, Dynarec.Value right) => Binary(Dynarec.IrOp.Subtract, left, right);
            private Dynarec.Value And(Dynarec.Value left, Dynarec.Value right) => Binary(Dynarec.IrOp.And, left, right);
            private Dynarec.Value And(Dynarec.Value value, uint mask) => And(value, Const(mask));
            private Dynarec.Value Or(Dynarec.Value left, Dynarec.Value right) => Binary(Dynarec.IrOp.Or, left, right);
            private Dynarec.Value Xor(Dynarec.Value left, Dynarec.Value right) => Binary(Dynarec.IrOp.Xor, left, right);
            private Dynarec.Value Equal(Dynarec.Value left, Dynarec.Value right) => Binary(Dynarec.IrOp.Equal, left, right);
            private Dynarec.Value NotBool(Dynarec.Value value) => Xor(value, Const(1));
            private Dynarec.Value NonZero(Dynarec.Value value) => NotBool(Equal(value, Const(0)));
            private Dynarec.Value Byte(Dynarec.Value value) => And(value, Cpu6502JitConstants.ByteMask);
            private Dynarec.Value Word(Dynarec.Value value) => And(value, Cpu6502JitConstants.WordMask);
            private Dynarec.Value ShiftLeft(Dynarec.Value value, int bits) => Binary(Dynarec.IrOp.ShiftLeft, value, Const((uint)bits));
            private Dynarec.Value ShiftRight(Dynarec.Value value, int bits) => Binary(Dynarec.IrOp.ShiftRight, value, Const((uint)bits));
            private Dynarec.Value Load(Cpu6502JitConstants.Word word) => _directRegisters is not null && (int)word < Cpu6502JitConstants.CachedRegisterCount
                ? _directRegisters[(int)word] : _b.LoadState(Cpu6502JitConstants.Offset(word), Dynarec.IrType.I32);

            private void Store(Cpu6502JitConstants.Word word, Dynarec.Value value)
            {
                value = word switch
                {
                    Cpu6502JitConstants.Word.Pc or Cpu6502JitConstants.Word.InstructionAddress or Cpu6502JitConstants.Word.Base or Cpu6502JitConstants.Word.Address or Cpu6502JitConstants.Word.Vector
                        => Word(value),
                    Cpu6502JitConstants.Word.A or Cpu6502JitConstants.Word.X or Cpu6502JitConstants.Word.Y or Cpu6502JitConstants.Word.S or Cpu6502JitConstants.Word.P
                        or Cpu6502JitConstants.Word.FlagsBefore or Cpu6502JitConstants.Word.Low or Cpu6502JitConstants.Word.Pointer or Cpu6502JitConstants.Word.Data
                        or Cpu6502JitConstants.Word.NopRemaining or Cpu6502JitConstants.Word.Operation or Cpu6502JitConstants.Word.AddressMode
                        or Cpu6502JitConstants.Word.RepeatedCycles or Cpu6502JitConstants.Word.Phase => Byte(value),
                    _ => value
                };
                if (_directRegisters is not null && (int)word < Cpu6502JitConstants.CachedRegisterCount)
                    _directRegisters[(int)word] = value;
                _b.StoreState(Cpu6502JitConstants.Offset(word), value);
            }

            private void Next(Phase next)
            {
                _nextPhase = next;
                Store(Cpu6502JitConstants.Word.Phase, Const((uint)next));
            }
            private void Next(Dynarec.Value condition, Phase yes, Phase no)
            {
                _nextPhase = no;
                _exitCondition = condition;
                Store(Cpu6502JitConstants.Word.Phase, _b.Choose(condition, Const((uint)yes), Const((uint)no)));
            }
            private Dynarec.Destination Destination()
                => new(_b.Unary(Dynarec.IrOp.ZeroExtend, Load(Cpu6502JitConstants.Word.Pc), Dynarec.IrType.I64),
                    _b.LoadState(Cpu6502JitConstants.Offset(Cpu6502JitConstants.Word.ModeLow), Dynarec.IrType.I64),
                    _b.LoadState(Cpu6502JitConstants.Offset(Cpu6502JitConstants.Word.VariantLow), Dynarec.IrType.I64));
            private uint CallbackOffset(uint cycles) => checked(_completedCycles - _checkpointCycleBase + cycles);
            private void Call(int helper, ReadOnlySpan<Dynarec.Value> arguments, uint? cycles = null)
                => _b.Call(helper, null, arguments, CallbackOffset(cycles ?? _cycles),
                    Dynarec.HelperStateEffects.ReadWrite);

            private void Complete()
            {
                Complete(Const(1));
                _nextPhase = Phase.Opcode;
            }

            private void Complete(Dynarec.Value enabled, Phase next = Phase.Opcode)
            {
                if (!_completionEnabled.IsNone)
                    throw new InvalidOperationException(Cpu6502JitConstants.StateError);
                _completionEnabled = enabled;
                _completionNext = next;
            }

            private void SampleBranch(Dynarec.Value enabled, Dynarec.Value accumulate)
            {
                if (!_branchSampleEnabled.IsNone)
                    throw new InvalidOperationException(Cpu6502JitConstants.StateError);
                _branchSampleEnabled = enabled;
                _branchSampleAccumulate = accumulate;
            }

            private Dynarec.Value EmitEndCycle(uint totalCycles)
            {
                Dynarec.Value prepare = Const(_prepareEveryPhase ? 1u : 0u);
                uint cycles = checked(totalCycles - _checkpointCycleBase);
                if (_cmos && _phase == Phase.Opcode)
                    return _b.Call(Cpu6502JitConstants.FinishOpcodeAndEndCycleHelper, Dynarec.IrType.I32,
                        [prepare], cycles);
                if (!_completionEnabled.IsNone || !_branchSampleEnabled.IsNone)
                {
                    Dynarec.Value complete = _completionEnabled.IsNone ? Const(0) : _completionEnabled;
                    Dynarec.Value sample = _branchSampleEnabled.IsNone ? Const(0) : _branchSampleEnabled;
                    Dynarec.Value accumulate = _branchSampleAccumulate.IsNone
                        ? Const(0) : _branchSampleAccumulate;
                    return _b.Call(Cpu6502JitConstants.FinishPhaseHelper, Dynarec.IrType.I32,
                        [Const((uint)_completionNext), complete, sample, accumulate, prepare], cycles);
                }
                return _b.Call(Cpu6502JitConstants.EndCycleHelper, Dynarec.IrType.I32, [prepare], cycles);
            }

            private Dynarec.Value Read(Dynarec.Value address, bool sync = false)
            {
                Dynarec.Value encoded = _b.Call(Cpu6502JitConstants.ReadHelper, Dynarec.IrType.I32,
                    [Word(address), Const(sync ? 1u : 0u)], CallbackOffset(0));
                _b.Guard(Equal(And(encoded, Cpu6502JitConstants.ReadSuccess), Const(0)), Destination(), _return, checked(_completedCycles + _cycles));
                return Byte(encoded);
            }

            private void Write(Dynarec.Value address, Dynarec.Value value)
            {
                Dynarec.Value encoded = _b.Call(Cpu6502JitConstants.WriteHelper, Dynarec.IrType.I32, [Word(address), Byte(value)], CallbackOffset(0));
                _b.Guard(Equal(And(encoded, Cpu6502JitConstants.ReadSuccess), Const(0)), Destination(), _return, checked(_completedCycles + _cycles));
            }

            internal Dynarec.IrBlock Compile(ReadOnlySpan<byte> snapshot)
            {
                _b.Checkpoint(_key.Pc, 0);
                uint totalCycles;
                int instructionIndex = 0;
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
                        _operation = (Op)(instruction.Descriptor & Cpu6502JitConstants.ByteMask);
                        _mode = (Mode)((instruction.Descriptor >> Cpu6502JitConstants.MetadataModeShift) & Cpu6502JitConstants.ByteMask);
                        _repeated = (byte)(instruction.Descriptor >> Cpu6502JitConstants.MetadataRepeatedShift);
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
                            _b.Checkpoint(instruction.Address, _completedCycles);
                            _checkpointCycleBase = _completedCycles;
                            _b.Guard(NotBool(Equal(Load(Cpu6502JitConstants.Word.Pc), Const(instruction.Address))),
                                Destination(), Dynarec.Exit.Dispatch, _completedCycles);
                        }
                    }
                    if (_prepareEveryPhase && _phase != Phase.Opcode)
                    {
                        Dynarec.Value state = _b.Call(Cpu6502JitConstants.BeforePhaseHelper, Dynarec.IrType.I32, [], CallbackOffset(0));
                        _b.Guard(Equal(state, Const(Cpu6502JitConstants.PhaseConsumed)), Destination(),
                            _single || _present ? Dynarec.Exit.Stopped : Dynarec.Exit.CodeChanged, _completedCycles);
                        _b.Guard(Equal(state, Const(Cpu6502JitConstants.PhaseChanged)), Destination(), Dynarec.Exit.CodeChanged, _completedCycles);
                    }
                    EmitPhase();
                    totalCycles = checked(_completedCycles + _cycles);
                    Dynarec.Value deadline = EmitEndCycle(totalCycles);
                    if (!_opcodeMismatch.IsNone)
                    {
                        _b.BeginIf(_opcodeMismatch);
                        Call(Cpu6502JitConstants.InvalidateCodeHelper, [], _cycles);
                        _b.EndIf();
                        _b.Guard(_opcodeMismatch, Destination(), Dynarec.Exit.CodeChanged, totalCycles);
                    }
                    if (!_exitCondition.IsNone)
                        break; // The terminal retains both native chaining slots.
                    if (_single || _present || _nextPhase is not Phase nextPhase ||
                        totalCycles >= (_instructions is null ? Cpu6502JitConstants.MaximumPhaseCycles : Cpu6502JitConstants.MaximumBlockCycles))
                        break;
                    if (nextPhase == Phase.Opcode)
                    {
                        if (_instructions is null || _instructions[instructionIndex].EndsBlock ||
                            ++instructionIndex == _instructions.Length)
                            break;
                    }
                    _b.Guard(deadline, Destination(), Dynarec.Exit.Budget, totalCycles);
                    _completedCycles = totalCycles;
                    _phase = nextPhase;
                }
                Dynarec.Destination next = Destination();
                if (_instructions is not null)
                {
                    EmittedInstructions = Math.Min(_instructions.Length, instructionIndex + 1);
                    snapshot = snapshot[..(EmittedInstructions * Cpu6502JitConstants.CapturedInstructionBytes)];
                }
                return _b.Finish(new Dynarec.Terminal(_exitCondition, next, next, totalCycles, _return), snapshot, []);
            }

            private void Opcode()
            {
                Dynarec.Value encoded = _b.Call(Cpu6502JitConstants.ReadOpcodeHelper, Dynarec.IrType.I32, [], CallbackOffset(0));
                _b.Guard(NonZero(And(encoded, Cpu6502JitConstants.OpcodePhaseConsumed)), Destination(),
                    _single || _present ? Dynarec.Exit.Stopped : Dynarec.Exit.CodeChanged, _completedCycles);
                _b.Guard(NonZero(And(encoded, Cpu6502JitConstants.OpcodePhaseChanged)), Destination(),
                    Dynarec.Exit.CodeChanged, _completedCycles);
                _b.Guard(Equal(And(encoded, Cpu6502JitConstants.ReadSuccess), Const(0)),
                    Destination(), _return, checked(_completedCycles + _cycles));
                _b.Guard(NonZero(And(encoded, Cpu6502JitConstants.OpcodeDiverted)), Destination(),
                    _return, checked(_completedCycles + _cycles));
                Dynarec.Value opcode = Byte(encoded);
                if (_expectedOpcode is byte expected)
                    _opcodeMismatch = NotBool(Equal(opcode, Const(expected)));
                Store(Cpu6502JitConstants.Word.Pc, Add(Load(Cpu6502JitConstants.Word.Pc), Const(1)));
                if (_expectedOpcode.HasValue)
                {
                    PublishDescriptor(Const(_expectedDescriptor));
                    _b.BeginIf(_opcodeMismatch);
                    Call(Cpu6502JitConstants.DecodeActualOpcodeHelper, [opcode]);
                    _b.EndIf();
                }
                else
                {
                    Dynarec.Value address = _b.Unary(Dynarec.IrOp.ZeroExtend,
                        ShiftLeft(opcode, Cpu6502JitConstants.MetadataWordShift), Dynarec.IrType.I64);
                    Dynarec.Value descriptor = _b.Read(address, Dynarec.IrType.I32,
                        new Dynarec.Access(Cpu6502JitConstants.MetadataSpace, Cpu6502JitConstants.MetadataWordBytes, Cpu6502JitConstants.MetadataWordBytes,
                            Dynarec.ByteOrder.Little, SignExtend: false), CallbackOffset(_cycles));
                    PublishDescriptor(descriptor);
                }
                if (_expectedOpcode.HasValue)
                    _nextPhase = (Phase)(_expectedDescriptor >> Cpu6502JitConstants.MetadataPhaseShift);
            }

            private void PublishDescriptor(Dynarec.Value descriptor)
            {
                Store(Cpu6502JitConstants.Word.Operation, Byte(descriptor));
                Store(Cpu6502JitConstants.Word.AddressMode, Byte(ShiftRight(descriptor, Cpu6502JitConstants.MetadataModeShift)));
                Store(Cpu6502JitConstants.Word.RepeatedCycles, Byte(ShiftRight(descriptor, Cpu6502JitConstants.MetadataRepeatedShift)));
                Store(Cpu6502JitConstants.Word.NopRemaining, Load(Cpu6502JitConstants.Word.RepeatedCycles));
                Store(Cpu6502JitConstants.Word.Phase, Byte(ShiftRight(descriptor, Cpu6502JitConstants.MetadataPhaseShift)));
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
                        Read(Load(Cpu6502JitConstants.Word.Pointer));
                        Store(Cpu6502JitConstants.Word.Pointer, Add(Load(Cpu6502JitConstants.Word.Pointer), Index()));
                        if (_mode == Mode.IndexedIndirect) Next(Phase.PointerLow);
                        else
                        {
                            Store(Cpu6502JitConstants.Word.Address, Load(Cpu6502JitConstants.Word.Pointer));
                            Store(Cpu6502JitConstants.Word.Base, Load(Cpu6502JitConstants.Word.Pointer));
                            BeginData();
                        }
                        break;
                    case Phase.PointerLow:
                        value = Read(Load(Cpu6502JitConstants.Word.Pointer));
                        Store(Cpu6502JitConstants.Word.Low, value); Next(Phase.PointerHigh); break;
                    case Phase.PointerHigh:
                        value = Read(Byte(Add(Load(Cpu6502JitConstants.Word.Pointer), Const(1))));
                        Store(Cpu6502JitConstants.Word.Base, Pair(Load(Cpu6502JitConstants.Word.Low), value));
                        FinishAddress(); break;
                    case Phase.IndexedRead:
                        if (_cmos)
                        {
                            Dynarec.Value usePc = _mode == Mode.IndirectIndexed ? Const(1) : PageCrossing();
                            value = _b.Choose(usePc, Word(Subtract(Load(Cpu6502JitConstants.Word.Pc), Const(1))), Load(Cpu6502JitConstants.Word.Address));
                        }
                        else value = Or(And(Load(Cpu6502JitConstants.Word.Base), Cpu6502Constants.PageMask), Byte(Load(Cpu6502JitConstants.Word.Address)));
                        Read(value); BeginData(); break;
                    case Phase.Data:
                        if (_stores)
                        {
                            Write(Load(Cpu6502JitConstants.Word.Address), Load(Cpu6502JitConstants.Word.Data)); Complete();
                        }
                        else
                        {
                            value = Read(Load(Cpu6502JitConstants.Word.Address));
                            if (_modifies) { Store(Cpu6502JitConstants.Word.Data, value); Next(Phase.RmwOriginal); }
                            else if (_cmos) FinishRead(value);
                            else { ReadOperation(value); Complete(); }
                        }
                        break;
                    case Phase.RmwOriginal:
                        if (_cmos)
                        {
                            Call(Cpu6502JitConstants.MemoryLockHelper, [Const(1)], 0);
                            Read(Load(Cpu6502JitConstants.Word.Address));
                        }
                        else Write(Load(Cpu6502JitConstants.Word.Address), Load(Cpu6502JitConstants.Word.Data));
                        Store(Cpu6502JitConstants.Word.Data, ModifyValue(Load(Cpu6502JitConstants.Word.Data)));
                        Next(Phase.RmwResult); break;
                    case Phase.RmwResult:
                        Write(Load(Cpu6502JitConstants.Word.Address), Load(Cpu6502JitConstants.Word.Data));
                        if (_cmos) Call(Cpu6502JitConstants.MemoryLockHelper, [Const(0)]);
                        else ModifiedOperation(Load(Cpu6502JitConstants.Word.Data));
                        Complete(); break;
                    case Phase.Implied:
                        Read(Load(Cpu6502JitConstants.Word.Pc));
                        if (_operation is Op.Pha or Op.Php or Op.Phx or Op.Phy)
                            Next(Phase.StackPush);
                        else if (_operation is Op.Pla or Op.Plp or Op.Plx or Op.Ply or Op.Rts or Op.Rti)
                            Next(Phase.StackDummy);
                        else { ImpliedOperation(); Complete(); }
                        break;
                    case Phase.BranchTaken:
                        Read(Load(Cpu6502JitConstants.Word.Pc));
                        Store(Cpu6502JitConstants.Word.Base, Load(Cpu6502JitConstants.Word.Pc));
                        value = Binary(Dynarec.IrOp.ShiftArithmetic,
                            ShiftLeft(Load(Cpu6502JitConstants.Word.Low), Cpu6502JitConstants.ByteSignExtendShift), Const((uint)Cpu6502JitConstants.ByteSignExtendShift));
                        Store(Cpu6502JitConstants.Word.Pc, Add(Load(Cpu6502JitConstants.Word.Pc), value));
                        value = NotBool(Equal(And(Load(Cpu6502JitConstants.Word.Pc), Cpu6502Constants.PageMask), And(Load(Cpu6502JitConstants.Word.Base), Cpu6502Constants.PageMask)));
                        Next(value, Phase.BranchCross, Phase.Opcode);
                        Complete(NotBool(value)); break;
                    case Phase.BranchCross:
                        Read(Or(And(Load(Cpu6502JitConstants.Word.Base), Cpu6502Constants.PageMask), Byte(Load(Cpu6502JitConstants.Word.Pc))));
                        if (!_cmos) SampleBranch(Const(1), Const(1));
                        Complete(); break;
                    case Phase.StackPush:
                        value = _operation switch
                        {
                            Op.Pha => Load(Cpu6502JitConstants.Word.A), Op.Phx => Load(Cpu6502JitConstants.Word.X), Op.Phy => Load(Cpu6502JitConstants.Word.Y),
                            _ => Or(Load(Cpu6502JitConstants.Word.P), Const(Break | Unused))
                        };
                        Write(StackAddress(), value);
                        Store(Cpu6502JitConstants.Word.S, Subtract(Load(Cpu6502JitConstants.Word.S), Const(1)));
                        Complete(); break;
                    case Phase.StackDummy:
                        Read(StackAddress()); Store(Cpu6502JitConstants.Word.S, Add(Load(Cpu6502JitConstants.Word.S), Const(1)));
                        Next(_operation == Op.Rti ? Phase.PullStatus : _operation == Op.Rts ? Phase.PullLow : Phase.StackPull);
                        break;
                    case Phase.StackPull:
                        value = Read(StackAddress());
                        if (_operation is Op.Pla or Op.Plx or Op.Ply)
                            Store(_operation == Op.Pla ? Cpu6502JitConstants.Word.A : _operation == Op.Plx ? Cpu6502JitConstants.Word.X : Cpu6502JitConstants.Word.Y, Nz(value));
                        else Store(Cpu6502JitConstants.Word.P, Or(And(value, unchecked((uint)~Break)), Const(Unused)));
                        Complete(); break;
                    case Phase.PullStatus:
                        value = Read(StackAddress());
                        Store(Cpu6502JitConstants.Word.P, Or(And(value, unchecked((uint)~Break)), Const(Unused)));
                        Store(Cpu6502JitConstants.Word.S, Add(Load(Cpu6502JitConstants.Word.S), Const(1))); Next(Phase.PullLow); break;
                    case Phase.PullLow:
                        value = Read(StackAddress()); Store(Cpu6502JitConstants.Word.Low, value);
                        Store(Cpu6502JitConstants.Word.S, Add(Load(Cpu6502JitConstants.Word.S), Const(1))); Next(Phase.PullHigh); break;
                    case Phase.PullHigh:
                        value = Read(StackAddress()); Store(Cpu6502JitConstants.Word.Address, Pair(Load(Cpu6502JitConstants.Word.Low), value));
                        if (_operation == Op.Rts) Next(Phase.ReturnRead);
                        else { Store(Cpu6502JitConstants.Word.Pc, Load(Cpu6502JitConstants.Word.Address)); Complete(); }
                        break;
                    case Phase.ReturnRead:
                        Read(Load(Cpu6502JitConstants.Word.Address)); Store(Cpu6502JitConstants.Word.Pc, Add(Load(Cpu6502JitConstants.Word.Address), Const(1)));
                        Complete(); break;
                    case Phase.JsrDummy:
                        Read(StackAddress()); Next(Phase.PushHigh); break;
                    case Phase.PushHigh:
                        Write(StackAddress(), ShiftRight(Load(Cpu6502JitConstants.Word.Pc), Cpu6502Constants.HighByteShift));
                        Store(Cpu6502JitConstants.Word.S, Subtract(Load(Cpu6502JitConstants.Word.S), Const(1))); Next(Phase.PushLow); break;
                    case Phase.PushLow:
                        Write(StackAddress(), Byte(Load(Cpu6502JitConstants.Word.Pc)));
                        Store(Cpu6502JitConstants.Word.S, Subtract(Load(Cpu6502JitConstants.Word.S), Const(1)));
                        if (_operation == Op.Jsr)
                            Next(NonZero(Load(Cpu6502JitConstants.Word.HardwareInterrupt)), Phase.PushStatus, Phase.OperandHigh);
                        else Next(Phase.PushStatus);
                        break;
                    case Phase.BrkPadding:
                        Read(Load(Cpu6502JitConstants.Word.Pc)); Store(Cpu6502JitConstants.Word.Pc, Add(Load(Cpu6502JitConstants.Word.Pc), Const(1)));
                        Store(Cpu6502JitConstants.Word.Vector, Const(Cpu6502Constants.IrqVector)); Next(Phase.PushHigh); break;
                    case Phase.InterruptOpcode:
                        Read(Load(Cpu6502JitConstants.Word.Pc), sync: true); Next(Phase.InterruptDummy); break;
                    case Phase.InterruptDummy:
                        Read(Load(Cpu6502JitConstants.Word.Pc)); Next(Phase.PushHigh); break;
                    case Phase.PushStatus:
                        value = _b.Choose(NonZero(Load(Cpu6502JitConstants.Word.HardwareInterrupt)),
                            And(Or(Load(Cpu6502JitConstants.Word.P), Const(Unused)), unchecked((uint)~Break)),
                            Or(Load(Cpu6502JitConstants.Word.P), Const(Unused | Break)));
                        Write(StackAddress(), value);
                        if (_cmos) Call(Cpu6502JitConstants.ResolveVectorHelper, []);
                        Store(Cpu6502JitConstants.Word.S, Subtract(Load(Cpu6502JitConstants.Word.S), Const(1)));
                        Store(Cpu6502JitConstants.Word.P, _cmos
                            ? And(Or(Load(Cpu6502JitConstants.Word.P), Const(InterruptDisable)), unchecked((uint)~Decimal))
                            : Or(Load(Cpu6502JitConstants.Word.P), Const(InterruptDisable)));
                        if (!_cmos) Call(Cpu6502JitConstants.ResolveVectorHelper, []);
                        Next(Phase.VectorLow); break;
                    case Phase.VectorLow:
                        value = Read(Load(Cpu6502JitConstants.Word.Vector)); Store(Cpu6502JitConstants.Word.Low, value); Next(Phase.VectorHigh); break;
                    case Phase.VectorHigh:
                        value = Read(Word(Add(Load(Cpu6502JitConstants.Word.Vector), Const(1))));
                        Store(Cpu6502JitConstants.Word.Pc, Pair(Load(Cpu6502JitConstants.Word.Low), value)); Complete(); break;
                    case Phase.JumpIndirectLow:
                        value = Read(Load(Cpu6502JitConstants.Word.Base)); Store(Cpu6502JitConstants.Word.Low, value);
                        Next(_cmos && _mode != Mode.Indirect ? Phase.JumpIndirectCarry : Phase.JumpIndirectHigh);
                        break;
                    case Phase.JumpIndirectHigh:
                        value = Read(Or(And(Load(Cpu6502JitConstants.Word.Base), Cpu6502Constants.PageMask), Byte(Add(Load(Cpu6502JitConstants.Word.Base), Const(1)))));
                        if (_cmos) Next(Phase.JumpIndirectCarry);
                        else { Store(Cpu6502JitConstants.Word.Pc, Pair(Load(Cpu6502JitConstants.Word.Low), value)); Complete(); }
                        break;
                    case Phase.ResetFirst:
                        Read(Load(Cpu6502JitConstants.Word.Pc)); Next(_cmos ? Phase.ResetStackFirst : Phase.ResetSecond); break;
                    case Phase.ResetSecond:
                        if (_cmos) throw new InvalidOperationException(Cpu6502JitConstants.StateError);
                        Read(Load(Cpu6502JitConstants.Word.Pc)); Next(Phase.ResetStackFirst); break;
                    case Phase.ResetStackFirst:
                        if (_cmos) Write(StackAddress(), ShiftRight(Load(Cpu6502JitConstants.Word.Pc), Cpu6502Constants.HighByteShift));
                        else Read(StackAddress());
                        Store(Cpu6502JitConstants.Word.S, Subtract(Load(Cpu6502JitConstants.Word.S), Const(1))); Next(Phase.ResetStackSecond); break;
                    case Phase.ResetStackSecond:
                        if (_cmos) Write(StackAddress(), Byte(Load(Cpu6502JitConstants.Word.Pc)));
                        else Read(StackAddress());
                        Store(Cpu6502JitConstants.Word.S, Subtract(Load(Cpu6502JitConstants.Word.S), Const(1))); Next(Phase.ResetStackThird); break;
                    case Phase.ResetStackThird:
                        if (_cmos) Write(StackAddress(), And(Or(Load(Cpu6502JitConstants.Word.P), Const(Unused)), unchecked((uint)~Break)));
                        else Read(StackAddress());
                        Store(Cpu6502JitConstants.Word.S, Subtract(Load(Cpu6502JitConstants.Word.S), Const(1)));
                        Store(Cpu6502JitConstants.Word.P, _cmos
                            ? And(Or(Load(Cpu6502JitConstants.Word.P), Const(InterruptDisable)), unchecked((uint)~Decimal))
                            : Or(Load(Cpu6502JitConstants.Word.P), Const(InterruptDisable)));
                        Next(Phase.ResetVectorLow); break;
                    case Phase.ResetVectorLow:
                        value = Read(Const(Cpu6502Constants.ResetVector)); Store(Cpu6502JitConstants.Word.Low, value); Next(Phase.ResetVectorHigh); break;
                    case Phase.ResetVectorHigh:
                        value = Read(Const(Cpu6502Constants.ResetVector + 1u)); Store(Cpu6502JitConstants.Word.Pc, Pair(Load(Cpu6502JitConstants.Word.Low), value));
                        Call(Cpu6502JitConstants.ResetCompleteHelper, []); break;
                    case Phase.DecimalAdjust:
                        if (!_cmos) throw new InvalidOperationException(Cpu6502JitConstants.StateError);
                        Read(Load(Cpu6502JitConstants.Word.Pc)); ReadOperation(Load(Cpu6502JitConstants.Word.Data)); Complete(); break;
                    case Phase.JumpIndexed:
                        if (!_cmos) throw new InvalidOperationException(Cpu6502JitConstants.StateError);
                        Read(Word(Subtract(Load(Cpu6502JitConstants.Word.Pc), Const(2))));
                        Store(Cpu6502JitConstants.Word.Base, Add(Load(Cpu6502JitConstants.Word.Base), Load(Cpu6502JitConstants.Word.X))); Next(Phase.JumpIndirectLow); break;
                    case Phase.JumpIndirectCarry:
                        if (!_cmos) throw new InvalidOperationException(Cpu6502JitConstants.StateError);
                        value = Read(Word(Add(Load(Cpu6502JitConstants.Word.Base), Const(1))));
                        Store(Cpu6502JitConstants.Word.Pc, Pair(Load(Cpu6502JitConstants.Word.Low), value)); Complete(); break;
                    case Phase.NopRepeat:
                        if (!_cmos) throw new InvalidOperationException(Cpu6502JitConstants.StateError);
                        Read(Load(Cpu6502JitConstants.Word.Pc)); Store(Cpu6502JitConstants.Word.NopRemaining, Subtract(Load(Cpu6502JitConstants.Word.NopRemaining), Const(1)));
                        Next(Equal(Load(Cpu6502JitConstants.Word.NopRemaining), Const(0)), Phase.OperandLow, Phase.NopRepeat); break;
                    case Phase.JamOperand:
                    case Phase.JamHigh:
                    case Phase.JamLowFirst:
                    case Phase.JamLowSecond:
                    case Phase.Jammed:
                        if (_cmos) throw new InvalidOperationException(Cpu6502JitConstants.StateError);
                        if (_phase == Phase.JamOperand) { Read(Load(Cpu6502JitConstants.Word.Pc)); Next(Phase.JamHigh); }
                        else if (_phase == Phase.JamHigh) { Read(Const(Cpu6502Constants.JamBusAddress)); Next(Phase.JamLowFirst); }
                        else if (_phase == Phase.JamLowFirst) { Read(Const(Cpu6502Constants.IrqVector)); Next(Phase.JamLowSecond); }
                        else if (_phase == Phase.JamLowSecond) { Read(Const(Cpu6502Constants.IrqVector)); Complete(Const(1), Phase.Jammed); }
                        else Read(Const(Cpu6502Constants.JamBusAddress));
                        break;
                    default:
                        throw new InvalidOperationException(Cpu6502JitConstants.StateError);
                }
            }
        }
    }
}
