using C = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Constants.Cpu6502Constants;
using N = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Constants.Cpu6502JitConstants;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using Op = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Enums.Cpu6502Operation;
using Mode = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Enums.Cpu6502AddressMode;
using Phase = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Enums.Cpu6502BusPhase;

namespace RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services;

public partial class Cpu6502
{
    private sealed unsafe partial class PortableFrontend
    {
        private static bool CanCompileDirectRead(CapturedInstruction instruction)
        {
            var operation = (Op)(instruction.Descriptor & N.ByteMask);
            var mode = (Mode)((instruction.Descriptor >> N.MetadataModeShift) & N.ByteMask);
            if (mode == Mode.Accumulator)
                return operation is Op.Asl or Op.Lsr or Op.Rol or Op.Ror;
            if (mode == Mode.Implied)
                return operation is Op.Tax or Op.Tay or Op.Txa or Op.Tya or Op.Tsx or Op.Txs
                    or Op.Dex or Op.Dey or Op.Inx or Op.Iny or Op.Clc or Op.Sec or Op.Cli
                    or Op.Sei or Op.Clv or Op.Nop;
            return mode is Mode.Immediate or Mode.ZeroPage or Mode.Absolute or Mode.ZeroPageX or Mode.ZeroPageY
                    or Mode.AbsoluteX or Mode.AbsoluteY or Mode.IndexedIndirect or Mode.IndirectIndexed
                && operation is Op.Ora or Op.And or Op.Eor or Op.Adc or Op.Sbc or Op.Lda
                    or Op.Ldx or Op.Ldy or Op.Cmp or Op.Cpx or Op.Cpy or Op.Bit or Op.Nop;
        }

        private sealed partial class PhaseEmitter
        {
            private J.Value[]? _directRegisters;

            private J.Value DirectByte(J.Value address)
                => _b.Read(_b.Unary(J.IrOp.ZeroExtend, Word(address), J.IrType.I64),
                    J.IrType.I32, new J.Access(N.DirectReadSpace, 1, 1, J.ByteOrder.Little, false));

            internal J.IrBlock CompileDirectReads(ReadOnlySpan<byte> snapshot)
            {
                _directRegisters = new J.Value[N.CachedRegisterCount];
                for (int i = 0; i < _directRegisters.Length; i++)
                    _directRegisters[i] = _b.LoadState(N.Offset((N.Word)i), J.IrType.I32);
                foreach (var instruction in _instructions!)
                {
                    _b.Checkpoint(instruction.Address, _completedCycles);
                    _checkpointCycleBase = _completedCycles;
                    J.Value opcode = DirectByte(Const(instruction.Address));
                    J.Value mismatch = NotBool(Equal(opcode, Const(instruction.Opcode)));
                    _b.BeginIf(mismatch);
                    _b.Call(N.InvalidateCodeHelper, null, [], 0);
                    _b.EndIf();
                    _b.Guard(mismatch, Destination(), J.Exit.Interpret, _completedCycles);

                    _operation = (Op)(instruction.Descriptor & N.ByteMask);
                    _mode = (Mode)((instruction.Descriptor >> N.MetadataModeShift) & N.ByteMask);
                    uint cycles = N.ImmediateReadCycles;
                    J.Value low = J.Value.None, pointer = J.Value.None, baseAddress = J.Value.None;
                    J.Value address = J.Value.None, value, extra = Const(0);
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
                                J.Value high = DirectByte(Const(unchecked((ushort)(instruction.Address + 2))));
                                baseAddress = Pair(low, high);
                                address = _mode == Mode.Absolute ? baseAddress : Word(Add(baseAddress, Index()));
                                cycles = N.AbsoluteReadCycles;
                                break;
                            case Mode.ZeroPage:
                            case Mode.ZeroPageX:
                            case Mode.ZeroPageY:
                                pointer = _mode == Mode.ZeroPage ? pointer : Byte(Add(pointer, Index()));
                                if (_mode != Mode.ZeroPage) DirectByte(low); // NMOS unindexed dummy read.
                                baseAddress = address = pointer;
                                cycles = _mode == Mode.ZeroPage ? N.ZeroPageReadCycles : N.ZeroIndexedReadCycles;
                                break;
                            case Mode.IndexedIndirect:
                            case Mode.IndirectIndexed:
                                if (_mode == Mode.IndexedIndirect)
                                {
                                    DirectByte(pointer);
                                    pointer = Byte(Add(pointer, Load(N.Word.X)));
                                }
                                low = DirectByte(pointer);
                                J.Value pointerHigh = DirectByte(Byte(Add(pointer, Const(1))));
                                baseAddress = Pair(low, pointerHigh);
                                address = _mode == Mode.IndexedIndirect ? baseAddress : Word(Add(baseAddress, Load(N.Word.Y)));
                                cycles = _mode == Mode.IndexedIndirect ? N.IndexedIndirectReadCycles : N.IndirectIndexedReadCycles;
                                break;
                        }
                        if (!address.IsNone)
                        {
                            if (_mode is Mode.AbsoluteX or Mode.AbsoluteY or Mode.IndirectIndexed)
                            {
                                extra = NotBool(Equal(And(baseAddress, C.PageMask), And(address, C.PageMask)));
                                _b.BeginIf(extra);
                                DirectByte(Or(And(baseAddress, C.PageMask), Byte(address)));
                                _b.EndIf();
                            }
                            value = DirectByte(address);
                        }
                    }
                    J.Value previousFlags = Load(N.Word.P);
                    Store(N.Word.FlagsBefore, previousFlags);
                    Store(N.Word.InstructionAddress, Const(instruction.Address));
                    Store(N.Word.Pc, Const(instruction.Next));
                    if (!low.IsNone)
                    {
                        Store(N.Word.Low, low);
                        Store(N.Word.Pointer, pointer);
                    }
                    if (!address.IsNone)
                    {
                        Store(N.Word.Base, baseAddress);
                        Store(N.Word.Address, address);
                    }
                    if (_mode is Mode.Implied or Mode.Accumulator) ImpliedOperation();
                    else ReadOperation(value);
                    Store(N.Word.P, Or(Load(N.Word.P), Const(Unused)));
                    Store(N.Word.Operation, Const((uint)_operation));
                    Store(N.Word.AddressMode, Const((uint)_mode));
                    Store(N.Word.RepeatedCycles, Const(0));
                    Store(N.Word.Phase, Const((uint)Phase.Opcode));
                    Store(N.Word.HardwareInterrupt, Const(0));
                    Store(N.Word.OpcodeHeld, Const(0));
                    Store(N.Word.HeldSync, Const(0));
                    Store(N.Word.Advanced, Const(1));
                    J.Value irqFlags = _operation is Op.Cli or Op.Sei ? previousFlags : Load(N.Word.P);
                    J.Value status = _b.Call(N.CommitReadCyclesHelper, J.IrType.I32,
                        [Or(Const(cycles), ShiftLeft(extra, N.ReadExtraCyclesShift)), irqFlags], 0, J.HelperStateEffects.None);
                    _completedCycles += cycles;
                    J.Value precise = NonZero(And(status, N.ReadInterruptPending | N.ReadCapabilityChanged));
                    Store(N.Word.VariantLow, _b.Choose(precise,
                        Const((uint)(N.AtomicReadVariant | N.PreciseReadVariant)), Const((uint)N.AtomicReadVariant)));
                    // The frame deadline wins over a newly pending interrupt, like Step at a frame boundary.
                    _b.Guard(NonZero(And(status, N.ReadBudgetReached)), Destination(), J.Exit.Stopped, _completedCycles);
                    _b.Guard(NonZero(And(status, N.ReadInterruptPending)), Destination(), J.Exit.Interrupt, _completedCycles);
                    _b.Guard(NonZero(And(status, N.ReadCapabilityChanged)), Destination(), J.Exit.Dispatch, _completedCycles);
                    EmittedInstructions++;
                }
                J.Destination next = Destination();
                return _b.Finish(new(J.Value.None, next, next, _completedCycles, J.Exit.Dispatch), snapshot, []);
            }
        }
    }
}
