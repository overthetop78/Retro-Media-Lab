using System.Runtime.InteropServices;
using RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Enums;
using N = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Constants.Cpu6502JitConstants;
using C = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Constants.Cpu6502Constants;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using Op = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Enums.Cpu6502Operation;
using Mode = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Enums.Cpu6502AddressMode;
using Phase = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Enums.Cpu6502BusPhase;

namespace RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services;

public partial class Cpu6502
{
    private sealed unsafe partial class PortableFrontend
    {
        private J.IrBlock CompilePhase(J.Key key)
            => new PhaseEmitter(key).Compile(MemoryMarshal.AsBytes(_metadata.AsSpan()));

        private sealed partial class PhaseEmitter
        {
            private readonly J.Builder _b;
            private readonly J.Key _key;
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
            private readonly J.Exit _return;
            private J.Value _exitCondition = J.Value.None;

            private readonly CapturedInstruction[]? _instructions;
            private readonly bool _prepareEveryPhase;
            private byte? _expectedOpcode;
            private uint _expectedDescriptor;
            private J.Value _opcodeMismatch = J.Value.None;
            private J.Value _completionEnabled = J.Value.None;
            private Phase _completionNext;
            private J.Value _branchSampleEnabled = J.Value.None;
            private J.Value _branchSampleAccumulate = J.Value.None;

            internal PhaseEmitter(J.Key key, CapturedInstruction[]? instructions = null, bool prepareEveryPhase = true)
            {
                _key = key;
                _instructions = instructions;
                _prepareEveryPhase = prepareEveryPhase;
                var variant = (Cpu6502Variant)(key.Mode & N.ModelMask);
                _phase = (Phase)((key.Mode >> N.PhaseKeyShift) & N.ByteMask);
                _operation = (Op)((key.Mode >> N.OperationKeyShift) & N.ByteMask);
                _mode = (Mode)((key.Mode >> N.AddressModeKeyShift) & N.ByteMask);
                _repeated = (byte)((key.Mode >> N.RepeatedKeyShift) & N.ByteMask);
                if (!Enum.IsDefined(variant) || !Enum.IsDefined(_phase)
                    || !Enum.IsDefined(_operation) || !Enum.IsDefined(_mode))
                    throw new InvalidOperationException(N.StateError);
                _cmos = variant != Cpu6502Variant.Nmos6502;
                _decimalMode = (key.Mode & (1UL << N.DecimalKeyShift)) != 0;
                _single = (key.Variant & N.SinglePhaseVariant) != 0;
                _present = (key.Variant & N.PresentOnlyVariant) != 0;
                _cycles = _present ? 0u : 1u;
                _return = _single || _present ? J.Exit.Stopped : J.Exit.Dispatch;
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
                _b = new J.Builder(key, N.StateBytes, floatingStatusObservable: false);
            }

            private J.Value Const(uint value) => _b.Constant(value);
            private J.Value Binary(J.IrOp operation, J.Value left, J.Value right)
                => _b.Binary(operation, left, right, J.IrType.I32);
            private J.Value Add(J.Value left, J.Value right) => Binary(J.IrOp.Add, left, right);
            private J.Value Subtract(J.Value left, J.Value right) => Binary(J.IrOp.Subtract, left, right);
            private J.Value And(J.Value left, J.Value right) => Binary(J.IrOp.And, left, right);
            private J.Value And(J.Value value, uint mask) => And(value, Const(mask));
            private J.Value Or(J.Value left, J.Value right) => Binary(J.IrOp.Or, left, right);
            private J.Value Xor(J.Value left, J.Value right) => Binary(J.IrOp.Xor, left, right);
            private J.Value Equal(J.Value left, J.Value right) => Binary(J.IrOp.Equal, left, right);
            private J.Value NotBool(J.Value value) => Xor(value, Const(1));
            private J.Value NonZero(J.Value value) => NotBool(Equal(value, Const(0)));
            private J.Value Byte(J.Value value) => And(value, N.ByteMask);
            private J.Value Word(J.Value value) => And(value, N.WordMask);
            private J.Value ShiftLeft(J.Value value, int bits) => Binary(J.IrOp.ShiftLeft, value, Const((uint)bits));
            private J.Value ShiftRight(J.Value value, int bits) => Binary(J.IrOp.ShiftRight, value, Const((uint)bits));
            private J.Value Load(N.Word word) => _directRegisters is not null && (int)word < N.CachedRegisterCount
                ? _directRegisters[(int)word] : _b.LoadState(N.Offset(word), J.IrType.I32);

            private void Store(N.Word word, J.Value value)
            {
                value = word switch
                {
                    N.Word.Pc or N.Word.InstructionAddress or N.Word.Base or N.Word.Address or N.Word.Vector
                        => Word(value),
                    N.Word.A or N.Word.X or N.Word.Y or N.Word.S or N.Word.P
                        or N.Word.FlagsBefore or N.Word.Low or N.Word.Pointer or N.Word.Data
                        or N.Word.NopRemaining or N.Word.Operation or N.Word.AddressMode
                        or N.Word.RepeatedCycles or N.Word.Phase => Byte(value),
                    _ => value
                };
                if (_directRegisters is not null && (int)word < N.CachedRegisterCount)
                    _directRegisters[(int)word] = value;
                _b.StoreState(N.Offset(word), value);
            }

            private void Next(Phase next)
            {
                _nextPhase = next;
                Store(N.Word.Phase, Const((uint)next));
            }
            private void Next(J.Value condition, Phase yes, Phase no)
            {
                _nextPhase = no;
                _exitCondition = condition;
                Store(N.Word.Phase, _b.Choose(condition, Const((uint)yes), Const((uint)no)));
            }
            private J.Destination Destination()
                => new(_b.Unary(J.IrOp.ZeroExtend, Load(N.Word.Pc), J.IrType.I64),
                    _b.LoadState(N.Offset(N.Word.ModeLow), J.IrType.I64),
                    _b.LoadState(N.Offset(N.Word.VariantLow), J.IrType.I64));
            private uint CallbackOffset(uint cycles) => checked(_completedCycles - _checkpointCycleBase + cycles);
            private void Call(int helper, ReadOnlySpan<J.Value> arguments, uint? cycles = null)
                => _b.Call(helper, null, arguments, CallbackOffset(cycles ?? _cycles),
                    J.HelperStateEffects.ReadWrite);

            private void Complete()
            {
                Complete(Const(1));
                _nextPhase = Phase.Opcode;
            }

            private void Complete(J.Value enabled, Phase next = Phase.Opcode)
            {
                if (!_completionEnabled.IsNone)
                    throw new InvalidOperationException(N.StateError);
                _completionEnabled = enabled;
                _completionNext = next;
            }

            private void SampleBranch(J.Value enabled, J.Value accumulate)
            {
                if (!_branchSampleEnabled.IsNone)
                    throw new InvalidOperationException(N.StateError);
                _branchSampleEnabled = enabled;
                _branchSampleAccumulate = accumulate;
            }

            private J.Value EmitEndCycle(uint totalCycles)
            {
                J.Value prepare = Const(_prepareEveryPhase ? 1u : 0u);
                uint cycles = checked(totalCycles - _checkpointCycleBase);
                if (_cmos && _phase == Phase.Opcode)
                    return _b.Call(N.FinishOpcodeAndEndCycleHelper, J.IrType.I32,
                        [prepare], cycles);
                if (!_completionEnabled.IsNone || !_branchSampleEnabled.IsNone)
                {
                    J.Value complete = _completionEnabled.IsNone ? Const(0) : _completionEnabled;
                    J.Value sample = _branchSampleEnabled.IsNone ? Const(0) : _branchSampleEnabled;
                    J.Value accumulate = _branchSampleAccumulate.IsNone
                        ? Const(0) : _branchSampleAccumulate;
                    return _b.Call(N.FinishPhaseHelper, J.IrType.I32,
                        [Const((uint)_completionNext), complete, sample, accumulate, prepare], cycles);
                }
                return _b.Call(N.EndCycleHelper, J.IrType.I32, [prepare], cycles);
            }

            private J.Value Read(J.Value address, bool sync = false)
            {
                J.Value encoded = _b.Call(N.ReadHelper, J.IrType.I32,
                    [Word(address), Const(sync ? 1u : 0u)], CallbackOffset(0));
                _b.Guard(Equal(And(encoded, N.ReadSuccess), Const(0)), Destination(), _return, checked(_completedCycles + _cycles));
                return Byte(encoded);
            }

            private void Write(J.Value address, J.Value value)
            {
                J.Value encoded = _b.Call(N.WriteHelper, J.IrType.I32, [Word(address), Byte(value)], CallbackOffset(0));
                _b.Guard(Equal(And(encoded, N.ReadSuccess), Const(0)), Destination(), _return, checked(_completedCycles + _cycles));
            }

            internal J.IrBlock Compile(ReadOnlySpan<byte> snapshot)
            {
                _b.Checkpoint(_key.Pc, 0);
                uint totalCycles;
                int instructionIndex = 0;
                while (true)
                {
                    _nextPhase = null;
                    _exitCondition = J.Value.None;
                    _opcodeMismatch = J.Value.None;
                    _completionEnabled = J.Value.None;
                    _completionNext = Phase.Opcode;
                    _branchSampleEnabled = J.Value.None;
                    _branchSampleAccumulate = J.Value.None;
                    if (_phase == Phase.Opcode && _instructions is not null)
                    {
                        CapturedInstruction instruction = _instructions[instructionIndex];
                        _expectedOpcode = instruction.Opcode;
                        _expectedDescriptor = instruction.Descriptor;
                        _operation = (Op)(instruction.Descriptor & N.ByteMask);
                        _mode = (Mode)((instruction.Descriptor >> N.MetadataModeShift) & N.ByteMask);
                        _repeated = (byte)(instruction.Descriptor >> N.MetadataRepeatedShift);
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
                            _b.Guard(NotBool(Equal(Load(N.Word.Pc), Const(instruction.Address))),
                                Destination(), J.Exit.Dispatch, _completedCycles);
                        }
                    }
                    if (_prepareEveryPhase && _phase != Phase.Opcode)
                    {
                        J.Value state = _b.Call(N.BeforePhaseHelper, J.IrType.I32, [], CallbackOffset(0));
                        _b.Guard(Equal(state, Const(N.PhaseConsumed)), Destination(),
                            _single || _present ? J.Exit.Stopped : J.Exit.CodeChanged, _completedCycles);
                        _b.Guard(Equal(state, Const(N.PhaseChanged)), Destination(), J.Exit.CodeChanged, _completedCycles);
                    }
                    EmitPhase();
                    totalCycles = checked(_completedCycles + _cycles);
                    J.Value deadline = EmitEndCycle(totalCycles);
                    if (!_opcodeMismatch.IsNone)
                    {
                        _b.BeginIf(_opcodeMismatch);
                        Call(N.InvalidateCodeHelper, [], _cycles);
                        _b.EndIf();
                        _b.Guard(_opcodeMismatch, Destination(), J.Exit.CodeChanged, totalCycles);
                    }
                    if (!_exitCondition.IsNone)
                        break; // The terminal retains both native chaining slots.
                    if (_single || _present || _nextPhase is not Phase nextPhase ||
                        totalCycles >= (_instructions is null ? N.MaximumPhaseCycles : N.MaximumBlockCycles))
                        break;
                    if (nextPhase == Phase.Opcode)
                    {
                        if (_instructions is null || _instructions[instructionIndex].EndsBlock ||
                            ++instructionIndex == _instructions.Length)
                            break;
                    }
                    _b.Guard(deadline, Destination(), J.Exit.Budget, totalCycles);
                    _completedCycles = totalCycles;
                    _phase = nextPhase;
                }
                J.Destination next = Destination();
                if (_instructions is not null)
                {
                    EmittedInstructions = Math.Min(_instructions.Length, instructionIndex + 1);
                    snapshot = snapshot[..(EmittedInstructions * N.CapturedInstructionBytes)];
                }
                return _b.Finish(new J.Terminal(_exitCondition, next, next, totalCycles, _return), snapshot, []);
            }

            private void Opcode()
            {
                J.Value encoded = _b.Call(N.ReadOpcodeHelper, J.IrType.I32, [], CallbackOffset(0));
                _b.Guard(NonZero(And(encoded, N.OpcodePhaseConsumed)), Destination(),
                    _single || _present ? J.Exit.Stopped : J.Exit.CodeChanged, _completedCycles);
                _b.Guard(NonZero(And(encoded, N.OpcodePhaseChanged)), Destination(),
                    J.Exit.CodeChanged, _completedCycles);
                _b.Guard(Equal(And(encoded, N.ReadSuccess), Const(0)),
                    Destination(), _return, checked(_completedCycles + _cycles));
                _b.Guard(NonZero(And(encoded, N.OpcodeDiverted)), Destination(),
                    _return, checked(_completedCycles + _cycles));
                J.Value opcode = Byte(encoded);
                if (_expectedOpcode is byte expected)
                    _opcodeMismatch = NotBool(Equal(opcode, Const(expected)));
                Store(N.Word.Pc, Add(Load(N.Word.Pc), Const(1)));
                if (_expectedOpcode.HasValue)
                {
                    PublishDescriptor(Const(_expectedDescriptor));
                    _b.BeginIf(_opcodeMismatch);
                    Call(N.DecodeActualOpcodeHelper, [opcode]);
                    _b.EndIf();
                }
                else
                {
                    J.Value address = _b.Unary(J.IrOp.ZeroExtend,
                        ShiftLeft(opcode, N.MetadataWordShift), J.IrType.I64);
                    J.Value descriptor = _b.Read(address, J.IrType.I32,
                        new J.Access(N.MetadataSpace, N.MetadataWordBytes, N.MetadataWordBytes,
                            J.ByteOrder.Little, SignExtend: false), CallbackOffset(_cycles));
                    PublishDescriptor(descriptor);
                }
                if (_expectedOpcode.HasValue)
                    _nextPhase = (Phase)(_expectedDescriptor >> N.MetadataPhaseShift);
            }

            private void PublishDescriptor(J.Value descriptor)
            {
                Store(N.Word.Operation, Byte(descriptor));
                Store(N.Word.AddressMode, Byte(ShiftRight(descriptor, N.MetadataModeShift)));
                Store(N.Word.RepeatedCycles, Byte(ShiftRight(descriptor, N.MetadataRepeatedShift)));
                Store(N.Word.NopRemaining, Load(N.Word.RepeatedCycles));
                Store(N.Word.Phase, Byte(ShiftRight(descriptor, N.MetadataPhaseShift)));
            }

            private void EmitPhase()
            {
                J.Value value;
                switch (_phase)
                {
                    case Phase.Opcode:
                        Opcode(); break;
                    case Phase.OperandLow:
                        OperandLow(); break;
                    case Phase.OperandHigh:
                        OperandHigh(); break;
                    case Phase.ZeroIndex:
                        Read(Load(N.Word.Pointer));
                        Store(N.Word.Pointer, Add(Load(N.Word.Pointer), Index()));
                        if (_mode == Mode.IndexedIndirect) Next(Phase.PointerLow);
                        else
                        {
                            Store(N.Word.Address, Load(N.Word.Pointer));
                            Store(N.Word.Base, Load(N.Word.Pointer));
                            BeginData();
                        }
                        break;
                    case Phase.PointerLow:
                        value = Read(Load(N.Word.Pointer));
                        Store(N.Word.Low, value); Next(Phase.PointerHigh); break;
                    case Phase.PointerHigh:
                        value = Read(Byte(Add(Load(N.Word.Pointer), Const(1))));
                        Store(N.Word.Base, Pair(Load(N.Word.Low), value));
                        FinishAddress(); break;
                    case Phase.IndexedRead:
                        if (_cmos)
                        {
                            J.Value usePc = _mode == Mode.IndirectIndexed ? Const(1) : PageCrossing();
                            value = _b.Choose(usePc, Word(Subtract(Load(N.Word.Pc), Const(1))), Load(N.Word.Address));
                        }
                        else value = Or(And(Load(N.Word.Base), C.PageMask), Byte(Load(N.Word.Address)));
                        Read(value); BeginData(); break;
                    case Phase.Data:
                        if (_stores)
                        {
                            Write(Load(N.Word.Address), Load(N.Word.Data)); Complete();
                        }
                        else
                        {
                            value = Read(Load(N.Word.Address));
                            if (_modifies) { Store(N.Word.Data, value); Next(Phase.RmwOriginal); }
                            else if (_cmos) FinishRead(value);
                            else { ReadOperation(value); Complete(); }
                        }
                        break;
                    case Phase.RmwOriginal:
                        if (_cmos)
                        {
                            Call(N.MemoryLockHelper, [Const(1)], 0);
                            Read(Load(N.Word.Address));
                        }
                        else Write(Load(N.Word.Address), Load(N.Word.Data));
                        Store(N.Word.Data, ModifyValue(Load(N.Word.Data)));
                        Next(Phase.RmwResult); break;
                    case Phase.RmwResult:
                        Write(Load(N.Word.Address), Load(N.Word.Data));
                        if (_cmos) Call(N.MemoryLockHelper, [Const(0)]);
                        else ModifiedOperation(Load(N.Word.Data));
                        Complete(); break;
                    case Phase.Implied:
                        Read(Load(N.Word.Pc));
                        if (_operation is Op.Pha or Op.Php or Op.Phx or Op.Phy)
                            Next(Phase.StackPush);
                        else if (_operation is Op.Pla or Op.Plp or Op.Plx or Op.Ply or Op.Rts or Op.Rti)
                            Next(Phase.StackDummy);
                        else { ImpliedOperation(); Complete(); }
                        break;
                    case Phase.BranchTaken:
                        Read(Load(N.Word.Pc));
                        Store(N.Word.Base, Load(N.Word.Pc));
                        value = Binary(J.IrOp.ShiftArithmetic,
                            ShiftLeft(Load(N.Word.Low), N.ByteSignExtendShift), Const((uint)N.ByteSignExtendShift));
                        Store(N.Word.Pc, Add(Load(N.Word.Pc), value));
                        value = NotBool(Equal(And(Load(N.Word.Pc), C.PageMask), And(Load(N.Word.Base), C.PageMask)));
                        Next(value, Phase.BranchCross, Phase.Opcode);
                        Complete(NotBool(value)); break;
                    case Phase.BranchCross:
                        Read(Or(And(Load(N.Word.Base), C.PageMask), Byte(Load(N.Word.Pc))));
                        if (!_cmos) SampleBranch(Const(1), Const(1));
                        Complete(); break;
                    case Phase.StackPush:
                        value = _operation switch
                        {
                            Op.Pha => Load(N.Word.A), Op.Phx => Load(N.Word.X), Op.Phy => Load(N.Word.Y),
                            _ => Or(Load(N.Word.P), Const(Break | Unused))
                        };
                        Write(StackAddress(), value);
                        Store(N.Word.S, Subtract(Load(N.Word.S), Const(1)));
                        Complete(); break;
                    case Phase.StackDummy:
                        Read(StackAddress()); Store(N.Word.S, Add(Load(N.Word.S), Const(1)));
                        Next(_operation == Op.Rti ? Phase.PullStatus : _operation == Op.Rts ? Phase.PullLow : Phase.StackPull);
                        break;
                    case Phase.StackPull:
                        value = Read(StackAddress());
                        if (_operation is Op.Pla or Op.Plx or Op.Ply)
                            Store(_operation == Op.Pla ? N.Word.A : _operation == Op.Plx ? N.Word.X : N.Word.Y, Nz(value));
                        else Store(N.Word.P, Or(And(value, unchecked((uint)~Break)), Const(Unused)));
                        Complete(); break;
                    case Phase.PullStatus:
                        value = Read(StackAddress());
                        Store(N.Word.P, Or(And(value, unchecked((uint)~Break)), Const(Unused)));
                        Store(N.Word.S, Add(Load(N.Word.S), Const(1))); Next(Phase.PullLow); break;
                    case Phase.PullLow:
                        value = Read(StackAddress()); Store(N.Word.Low, value);
                        Store(N.Word.S, Add(Load(N.Word.S), Const(1))); Next(Phase.PullHigh); break;
                    case Phase.PullHigh:
                        value = Read(StackAddress()); Store(N.Word.Address, Pair(Load(N.Word.Low), value));
                        if (_operation == Op.Rts) Next(Phase.ReturnRead);
                        else { Store(N.Word.Pc, Load(N.Word.Address)); Complete(); }
                        break;
                    case Phase.ReturnRead:
                        Read(Load(N.Word.Address)); Store(N.Word.Pc, Add(Load(N.Word.Address), Const(1)));
                        Complete(); break;
                    case Phase.JsrDummy:
                        Read(StackAddress()); Next(Phase.PushHigh); break;
                    case Phase.PushHigh:
                        Write(StackAddress(), ShiftRight(Load(N.Word.Pc), C.HighByteShift));
                        Store(N.Word.S, Subtract(Load(N.Word.S), Const(1))); Next(Phase.PushLow); break;
                    case Phase.PushLow:
                        Write(StackAddress(), Byte(Load(N.Word.Pc)));
                        Store(N.Word.S, Subtract(Load(N.Word.S), Const(1)));
                        if (_operation == Op.Jsr)
                            Next(NonZero(Load(N.Word.HardwareInterrupt)), Phase.PushStatus, Phase.OperandHigh);
                        else Next(Phase.PushStatus);
                        break;
                    case Phase.BrkPadding:
                        Read(Load(N.Word.Pc)); Store(N.Word.Pc, Add(Load(N.Word.Pc), Const(1)));
                        Store(N.Word.Vector, Const(C.IrqVector)); Next(Phase.PushHigh); break;
                    case Phase.InterruptOpcode:
                        Read(Load(N.Word.Pc), sync: true); Next(Phase.InterruptDummy); break;
                    case Phase.InterruptDummy:
                        Read(Load(N.Word.Pc)); Next(Phase.PushHigh); break;
                    case Phase.PushStatus:
                        value = _b.Choose(NonZero(Load(N.Word.HardwareInterrupt)),
                            And(Or(Load(N.Word.P), Const(Unused)), unchecked((uint)~Break)),
                            Or(Load(N.Word.P), Const(Unused | Break)));
                        Write(StackAddress(), value);
                        if (_cmos) Call(N.ResolveVectorHelper, []);
                        Store(N.Word.S, Subtract(Load(N.Word.S), Const(1)));
                        Store(N.Word.P, _cmos
                            ? And(Or(Load(N.Word.P), Const(InterruptDisable)), unchecked((uint)~Decimal))
                            : Or(Load(N.Word.P), Const(InterruptDisable)));
                        if (!_cmos) Call(N.ResolveVectorHelper, []);
                        Next(Phase.VectorLow); break;
                    case Phase.VectorLow:
                        value = Read(Load(N.Word.Vector)); Store(N.Word.Low, value); Next(Phase.VectorHigh); break;
                    case Phase.VectorHigh:
                        value = Read(Word(Add(Load(N.Word.Vector), Const(1))));
                        Store(N.Word.Pc, Pair(Load(N.Word.Low), value)); Complete(); break;
                    case Phase.JumpIndirectLow:
                        value = Read(Load(N.Word.Base)); Store(N.Word.Low, value);
                        Next(_cmos && _mode != Mode.Indirect ? Phase.JumpIndirectCarry : Phase.JumpIndirectHigh);
                        break;
                    case Phase.JumpIndirectHigh:
                        value = Read(Or(And(Load(N.Word.Base), C.PageMask), Byte(Add(Load(N.Word.Base), Const(1)))));
                        if (_cmos) Next(Phase.JumpIndirectCarry);
                        else { Store(N.Word.Pc, Pair(Load(N.Word.Low), value)); Complete(); }
                        break;
                    case Phase.ResetFirst:
                        Read(Load(N.Word.Pc)); Next(_cmos ? Phase.ResetStackFirst : Phase.ResetSecond); break;
                    case Phase.ResetSecond:
                        if (_cmos) throw new InvalidOperationException(N.StateError);
                        Read(Load(N.Word.Pc)); Next(Phase.ResetStackFirst); break;
                    case Phase.ResetStackFirst:
                        if (_cmos) Write(StackAddress(), ShiftRight(Load(N.Word.Pc), C.HighByteShift));
                        else Read(StackAddress());
                        Store(N.Word.S, Subtract(Load(N.Word.S), Const(1))); Next(Phase.ResetStackSecond); break;
                    case Phase.ResetStackSecond:
                        if (_cmos) Write(StackAddress(), Byte(Load(N.Word.Pc)));
                        else Read(StackAddress());
                        Store(N.Word.S, Subtract(Load(N.Word.S), Const(1))); Next(Phase.ResetStackThird); break;
                    case Phase.ResetStackThird:
                        if (_cmos) Write(StackAddress(), And(Or(Load(N.Word.P), Const(Unused)), unchecked((uint)~Break)));
                        else Read(StackAddress());
                        Store(N.Word.S, Subtract(Load(N.Word.S), Const(1)));
                        Store(N.Word.P, _cmos
                            ? And(Or(Load(N.Word.P), Const(InterruptDisable)), unchecked((uint)~Decimal))
                            : Or(Load(N.Word.P), Const(InterruptDisable)));
                        Next(Phase.ResetVectorLow); break;
                    case Phase.ResetVectorLow:
                        value = Read(Const(C.ResetVector)); Store(N.Word.Low, value); Next(Phase.ResetVectorHigh); break;
                    case Phase.ResetVectorHigh:
                        value = Read(Const(C.ResetVector + 1u)); Store(N.Word.Pc, Pair(Load(N.Word.Low), value));
                        Call(N.ResetCompleteHelper, []); break;
                    case Phase.DecimalAdjust:
                        if (!_cmos) throw new InvalidOperationException(N.StateError);
                        Read(Load(N.Word.Pc)); ReadOperation(Load(N.Word.Data)); Complete(); break;
                    case Phase.JumpIndexed:
                        if (!_cmos) throw new InvalidOperationException(N.StateError);
                        Read(Word(Subtract(Load(N.Word.Pc), Const(2))));
                        Store(N.Word.Base, Add(Load(N.Word.Base), Load(N.Word.X))); Next(Phase.JumpIndirectLow); break;
                    case Phase.JumpIndirectCarry:
                        if (!_cmos) throw new InvalidOperationException(N.StateError);
                        value = Read(Word(Add(Load(N.Word.Base), Const(1))));
                        Store(N.Word.Pc, Pair(Load(N.Word.Low), value)); Complete(); break;
                    case Phase.NopRepeat:
                        if (!_cmos) throw new InvalidOperationException(N.StateError);
                        Read(Load(N.Word.Pc)); Store(N.Word.NopRemaining, Subtract(Load(N.Word.NopRemaining), Const(1)));
                        Next(Equal(Load(N.Word.NopRemaining), Const(0)), Phase.OperandLow, Phase.NopRepeat); break;
                    case Phase.JamOperand:
                    case Phase.JamHigh:
                    case Phase.JamLowFirst:
                    case Phase.JamLowSecond:
                    case Phase.Jammed:
                        if (_cmos) throw new InvalidOperationException(N.StateError);
                        if (_phase == Phase.JamOperand) { Read(Load(N.Word.Pc)); Next(Phase.JamHigh); }
                        else if (_phase == Phase.JamHigh) { Read(Const(C.JamBusAddress)); Next(Phase.JamLowFirst); }
                        else if (_phase == Phase.JamLowFirst) { Read(Const(C.IrqVector)); Next(Phase.JamLowSecond); }
                        else if (_phase == Phase.JamLowSecond) { Read(Const(C.IrqVector)); Complete(Const(1), Phase.Jammed); }
                        else Read(Const(C.JamBusAddress));
                        break;
                    default:
                        throw new InvalidOperationException(N.StateError);
                }
            }
        }
    }
}
