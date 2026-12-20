using Cpu6502Constants = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Constants.Cpu6502Constants;
using Cpu6502JitConstants = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Constants.Cpu6502JitConstants;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Jit;
using Op = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Enums.Cpu6502Operation;
using Mode = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Enums.Cpu6502AddressMode;
using Phase = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Enums.Cpu6502BusPhase;

namespace RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services;

public partial class Cpu6502
{
    private sealed unsafe partial class PortableFrontend
    {
        private static bool CanCompileDirectRead(CapturedInstruction instruction)
            => instruction.DirectReadCandidate;

        private sealed partial class PhaseEmitter
        {
            private Dynarec.Value[]? _directRegisters;

            private Dynarec.Value DirectByte(Dynarec.Value address)
                => _b.Read(_b.Unary(Dynarec.IrOp.ZeroExtend, Word(address), Dynarec.IrType.I64),
                    Dynarec.IrType.I32, new Dynarec.Access(Cpu6502JitConstants.DirectReadSpace, 1, 1, Dynarec.ByteOrder.Little, false));

            internal Dynarec.IrBlock CompileDirectReads(ReadOnlySpan<byte> snapshot)
            {
                _directRegisters = new Dynarec.Value[Cpu6502JitConstants.CachedRegisterCount];
                for (int i = 0; i < _directRegisters.Length; i++)
                    _directRegisters[i] = _b.LoadState(Cpu6502JitConstants.Offset((Cpu6502JitConstants.Word)i), Dynarec.IrType.I32);
                foreach (var instruction in _instructions!)
                {
                    _b.Checkpoint(instruction.Address, _completedCycles);
                    _checkpointCycleBase = _completedCycles;
                    Dynarec.Value opcode = DirectByte(Const(instruction.Address));
                    Dynarec.Value mismatch = NotBool(Equal(opcode, Const(instruction.Opcode)));
                    _b.BeginIf(mismatch);
                    _b.Call(Cpu6502JitConstants.InvalidateCodeHelper, null, [], 0);
                    _b.EndIf();
                    _b.Guard(mismatch, Destination(), Dynarec.Exit.Interpret, _completedCycles);

                    _operation = (Op)(instruction.Descriptor & Cpu6502JitConstants.ByteMask);
                    _mode = (Mode)((instruction.Descriptor >> Cpu6502JitConstants.MetadataModeShift) & Cpu6502JitConstants.ByteMask);
                    uint cycles = Cpu6502JitConstants.ImmediateReadCycles;
                    Dynarec.Value low = Dynarec.Value.None, pointer = Dynarec.Value.None, baseAddress = Dynarec.Value.None;
                    Dynarec.Value address = Dynarec.Value.None, value, extra = Const(0);
                    // Read faults precede all changes to the current guest instruction.
                    if (_mode is Mode.Implied or Mode.Accumulator)
                        value = DirectByte(Const(unchecked((ushort)(instruction.Address + 1))));
                    else
                    {
                        low = pointer = DirectByte(Const(unchecked((ushort)(instruction.Address + 1))));
                        value = low;
                        switch (_mode)
                        {
                            case Mode.Absolute:
                            case Mode.AbsoluteX:
                            case Mode.AbsoluteY:
                                Dynarec.Value high = DirectByte(Const(unchecked((ushort)(instruction.Address + 2))));
                                baseAddress = Pair(low, high);
                                address = _mode == Mode.Absolute ? baseAddress : Word(Add(baseAddress, Index()));
                                cycles = Cpu6502JitConstants.AbsoluteReadCycles;
                                break;
                            case Mode.ZeroPage:
                            case Mode.ZeroPageX:
                            case Mode.ZeroPageY:
                                pointer = _mode == Mode.ZeroPage ? pointer : Byte(Add(pointer, Index()));
                                if (_mode != Mode.ZeroPage) DirectByte(low); // NMOS unindexed dummy read.
                                baseAddress = address = pointer;
                                cycles = _mode == Mode.ZeroPage ? Cpu6502JitConstants.ZeroPageReadCycles : Cpu6502JitConstants.ZeroIndexedReadCycles;
                                break;
                            case Mode.IndexedIndirect:
                            case Mode.IndirectIndexed:
                                if (_mode == Mode.IndexedIndirect)
                                {
                                    DirectByte(pointer);
                                    pointer = Byte(Add(pointer, Load(Cpu6502JitConstants.Word.X)));
                                }
                                low = DirectByte(pointer);
                                Dynarec.Value pointerHigh = DirectByte(Byte(Add(pointer, Const(1))));
                                baseAddress = Pair(low, pointerHigh);
                                address = _mode == Mode.IndexedIndirect ? baseAddress : Word(Add(baseAddress, Load(Cpu6502JitConstants.Word.Y)));
                                cycles = _mode == Mode.IndexedIndirect ? Cpu6502JitConstants.IndexedIndirectReadCycles : Cpu6502JitConstants.IndirectIndexedReadCycles;
                                break;
                        }
                        if (!address.IsNone)
                        {
                            if (_mode is Mode.AbsoluteX or Mode.AbsoluteY or Mode.IndirectIndexed)
                            {
                                extra = NotBool(Equal(And(baseAddress, Cpu6502Constants.PageMask), And(address, Cpu6502Constants.PageMask)));
                                _b.BeginIf(extra);
                                DirectByte(Or(And(baseAddress, Cpu6502Constants.PageMask), Byte(address)));
                                _b.EndIf();
                            }
                            value = DirectByte(address);
                        }
                    }
                    Dynarec.Value previousFlags = Load(Cpu6502JitConstants.Word.P);
                    Store(Cpu6502JitConstants.Word.FlagsBefore, previousFlags);
                    Store(Cpu6502JitConstants.Word.InstructionAddress, Const(instruction.Address));
                    Store(Cpu6502JitConstants.Word.Pc, Const(instruction.Next));
                    if (!low.IsNone)
                    {
                        Store(Cpu6502JitConstants.Word.Low, low);
                        Store(Cpu6502JitConstants.Word.Pointer, pointer);
                    }
                    if (!address.IsNone)
                    {
                        Store(Cpu6502JitConstants.Word.Base, baseAddress);
                        Store(Cpu6502JitConstants.Word.Address, address);
                    }
                    if (_mode is Mode.Implied or Mode.Accumulator) ImpliedOperation();
                    else ReadOperation(value);
                    Store(Cpu6502JitConstants.Word.P, Or(Load(Cpu6502JitConstants.Word.P), Const(Unused)));
                    Store(Cpu6502JitConstants.Word.Operation, Const((uint)_operation));
                    Store(Cpu6502JitConstants.Word.AddressMode, Const((uint)_mode));
                    Store(Cpu6502JitConstants.Word.RepeatedCycles, Const(0));
                    Store(Cpu6502JitConstants.Word.Phase, Const((uint)Phase.Opcode));
                    Store(Cpu6502JitConstants.Word.HardwareInterrupt, Const(0));
                    Store(Cpu6502JitConstants.Word.OpcodeHeld, Const(0));
                    Store(Cpu6502JitConstants.Word.HeldSync, Const(0));
                    Store(Cpu6502JitConstants.Word.Advanced, Const(1));
                    Dynarec.Value irqFlags = _operation is Op.Cli or Op.Sei ? previousFlags : Load(Cpu6502JitConstants.Word.P);
                    Dynarec.Value status = _b.Call(Cpu6502JitConstants.CommitReadCyclesHelper, Dynarec.IrType.I32,
                        [Or(Const(cycles), ShiftLeft(extra, Cpu6502JitConstants.ReadExtraCyclesShift)), irqFlags], 0, Dynarec.HelperStateEffects.None);
                    _completedCycles += cycles;
                    Dynarec.Value precise = NonZero(And(status, Cpu6502JitConstants.ReadInterruptPending | Cpu6502JitConstants.ReadCapabilityChanged));
                    Store(Cpu6502JitConstants.Word.VariantLow, _b.Choose(precise,
                        Const((uint)(Cpu6502JitConstants.AtomicReadVariant | Cpu6502JitConstants.PreciseReadVariant)), Const((uint)Cpu6502JitConstants.AtomicReadVariant)));
                    // The frame deadline wins over a newly pending interrupt, like Step at a frame boundary.
                    _b.Guard(NonZero(And(status, Cpu6502JitConstants.ReadBudgetReached)), Destination(), Dynarec.Exit.Stopped, _completedCycles);
                    _b.Guard(NonZero(And(status, Cpu6502JitConstants.ReadInterruptPending)), Destination(), Dynarec.Exit.Interrupt, _completedCycles);
                    _b.Guard(NonZero(And(status, Cpu6502JitConstants.ReadCapabilityChanged)), Destination(), Dynarec.Exit.Dispatch, _completedCycles);
                    EmittedInstructions++;
                }
                Dynarec.Destination next = Destination();
                return _b.Finish(new(Dynarec.Value.None, next, next, _completedCycles, Dynarec.Exit.Dispatch), snapshot, []);
            }
        }
    }
}
