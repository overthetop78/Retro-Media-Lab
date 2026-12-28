using Operation = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Enums.Cpu6502Operation;
using Cpu6502Constants = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Constants.Cpu6502Constants;
using Cpu6502CompilationConstants = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Constants.Cpu6502CompilationConstants;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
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
                => ReadNativeMemory(Unary(Dynarec.IrOp.ZeroExtend, Word(address), Dynarec.DataType.I64),
                    Dynarec.DataType.I32, new Dynarec.MemoryAccess(Cpu6502CompilationConstants.DirectReadSpace,
                        1, 1, false, false, Cpu6502CompilationConstants.ReadDirectHelper));

            private void CompleteDirectInstruction(Dynarec.Value status, uint cycles, bool updateVariant)
            {
                _completedCycles += cycles;
                EmittedInstructions++;
                int leave = _b.CreateBlock(), next = _b.CreateBlock();
                _b.Branch(NonZero(status), leave, next);
                _b.SelectBlock(leave);
                // Write services have already exported their mode and variant.
                if (updateVariant)
                {
                    var precise = NonZero(And(status, Cpu6502CompilationConstants.ReadInterruptPending
                        | Cpu6502CompilationConstants.ReadCapabilityChanged));
                    Store(Cpu6502CompilationConstants.Word.VariantLow, Choose(precise,
                        Const((uint)(Cpu6502CompilationConstants.AtomicReadVariant | Cpu6502CompilationConstants.PreciseReadVariant)),
                        Const((uint)Cpu6502CompilationConstants.AtomicReadVariant)));
                }
                // A stop at an instruction boundary leaves a concurrent interrupt pending.
                int target = Destination();
                Guard(NonZero(And(status, Cpu6502CompilationConstants.ReadBudgetReached)),
                    target, Dynarec.ExitReason.Stop, _completedCycles);
                Guard(NonZero(And(status, Cpu6502CompilationConstants.ReadInterruptPending)),
                    target, Dynarec.ExitReason.Interrupt, _completedCycles);
                Charge(_completedCycles);
                _b.Exit(Dynarec.ExitReason.None, target);
                _b.SelectBlock(next);
            }

            internal Dynarec.IrRegion CompileDirectReads()
            {
                _directRegisters = new Dynarec.Value[Cpu6502CompilationConstants.CachedRegisterCount];
                for (int i = 0; i < _directRegisters.Length; i++)
                    _directRegisters[i] = LoadState(Cpu6502CompilationConstants.Offset((Cpu6502CompilationConstants.Word)i), Dynarec.DataType.I32);
                foreach (var instruction in _instructions!)
                {
                    EnterCapturedInstruction(instruction, reusable: EmittedInstructions != 0);
                    Dynarec.Value opcode = DirectByte(Const(instruction.Address));
                    Dynarec.Value mismatch = NotBool(Equal(opcode, Const(instruction.Opcode)));
                    int invalid = _b.CreateBlock(), valid = _b.CreateBlock();
                    _b.Branch(mismatch, invalid, valid);
                    _b.SelectBlock(invalid);
                    CallService(Cpu6502CompilationConstants.InvalidateCodeHelper, null, [], 0);
                    _b.Exit(Dynarec.ExitReason.Unsupported, Destination());
                    _b.SelectBlock(valid);

                    _operation = (Op)(instruction.Descriptor & Cpu6502CompilationConstants.ByteMask);
                    _mode = (Mode)((instruction.Descriptor >> Cpu6502CompilationConstants.MetadataModeShift) & Cpu6502CompilationConstants.ByteMask);
                    if (_mode == Mode.Relative)
                    {
                        CompileDirectBranch(instruction);
                        continue;
                    }
                    if (_operation is Operation.Jmp or Operation.Rts or Operation.Rti or Operation.Pla or Operation.Plp)
                    {
                        CompileDirectControlRead(instruction);
                        continue;
                    }
                    if (_operation is Operation.Jsr or Operation.Pha or Operation.Php)
                    {
                        CompileDirectStack(instruction);
                        continue;
                    }
                    if (_operation is Operation.Sta or Operation.Stx or Operation.Sty)
                    {
                        CompileDirectStore(instruction);
                        continue;
                    }
                    if (_mode != Mode.Accumulator && (_operation is Operation.Asl or Operation.Lsr
                        or Operation.Rol or Operation.Ror or Operation.Inc or Operation.Dec))
                    {
                        CompileDirectModify(instruction);
                        continue;
                    }
                    uint cycles = Cpu6502CompilationConstants.ImmediateReadCycles;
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
                                cycles = Cpu6502CompilationConstants.AbsoluteReadCycles;
                                break;
                            case Mode.ZeroPage:
                            case Mode.ZeroPageX:
                            case Mode.ZeroPageY:
                                pointer = _mode == Mode.ZeroPage ? pointer : Byte(Add(pointer, Index()));
                                if (_mode != Mode.ZeroPage) DirectByte(low); // NMOS unindexed dummy read.
                                baseAddress = address = pointer;
                                cycles = _mode == Mode.ZeroPage ? Cpu6502CompilationConstants.ZeroPageReadCycles : Cpu6502CompilationConstants.ZeroIndexedReadCycles;
                                break;
                            case Mode.IndexedIndirect:
                            case Mode.IndirectIndexed:
                                if (_mode == Mode.IndexedIndirect)
                                {
                                    DirectByte(pointer);
                                    pointer = Byte(Add(pointer, Load(Cpu6502CompilationConstants.Word.X)));
                                }
                                low = DirectByte(pointer);
                                Dynarec.Value pointerHigh = DirectByte(Byte(Add(pointer, Const(1))));
                                baseAddress = Pair(low, pointerHigh);
                                address = _mode == Mode.IndexedIndirect ? baseAddress : Word(Add(baseAddress, Load(Cpu6502CompilationConstants.Word.Y)));
                                cycles = _mode == Mode.IndexedIndirect ? Cpu6502CompilationConstants.IndexedIndirectReadCycles : Cpu6502CompilationConstants.IndirectIndexedReadCycles;
                                break;
                        }
                        if (!address.IsNone)
                        {
                            if (_mode is Mode.AbsoluteX or Mode.AbsoluteY or Mode.IndirectIndexed)
                            {
                                extra = NotBool(Equal(And(baseAddress, Cpu6502Constants.PageMask), And(address, Cpu6502Constants.PageMask)));
                                BeginIf(extra);
                                DirectByte(Or(And(baseAddress, Cpu6502Constants.PageMask), Byte(address)));
                                EndIf();
                            }
                            value = DirectByte(address);
                        }
                    }
                    Dynarec.Value previousFlags = Load(Cpu6502CompilationConstants.Word.P);
                    Store(Cpu6502CompilationConstants.Word.FlagsBefore, previousFlags);
                    Store(Cpu6502CompilationConstants.Word.InstructionAddress, Const(instruction.Address));
                    Store(Cpu6502CompilationConstants.Word.Pc, Const(instruction.Next));
                    if (!low.IsNone)
                    {
                        Store(Cpu6502CompilationConstants.Word.Low, low);
                        Store(Cpu6502CompilationConstants.Word.Pointer, pointer);
                    }
                    if (!address.IsNone)
                    {
                        Store(Cpu6502CompilationConstants.Word.Base, baseAddress);
                        Store(Cpu6502CompilationConstants.Word.Address, address);
                    }
                    if (_mode is Mode.Implied or Mode.Accumulator) ImpliedOperation();
                    else ReadOperation(value);
                    Store(Cpu6502CompilationConstants.Word.P, Or(Load(Cpu6502CompilationConstants.Word.P), Const(Unused)));
                    Store(Cpu6502CompilationConstants.Word.Operation, Const((uint)_operation));
                    Store(Cpu6502CompilationConstants.Word.AddressMode, Const((uint)_mode));
                    Store(Cpu6502CompilationConstants.Word.RepeatedCycles, Const(0));
                    Store(Cpu6502CompilationConstants.Word.Phase, Const((uint)Phase.Opcode));
                    Store(Cpu6502CompilationConstants.Word.HardwareInterrupt, Const(0));
                    Store(Cpu6502CompilationConstants.Word.OpcodeHeld, Const(0));
                    Store(Cpu6502CompilationConstants.Word.HeldSync, Const(0));
                    Store(Cpu6502CompilationConstants.Word.Advanced, Const(1));
                    Dynarec.Value irqFlags = _operation is Op.Cli or Op.Sei ? previousFlags : Load(Cpu6502CompilationConstants.Word.P);
                    Dynarec.Value status = CallService(Cpu6502CompilationConstants.CommitReadCyclesHelper, Dynarec.DataType.I32,
                        [Or(Const(cycles), ShiftLeft(extra, Cpu6502CompilationConstants.ReadExtraCyclesShift)), irqFlags], 0, false);
                    CompleteDirectInstruction(status, cycles, updateVariant: true);
                }
                return FinishRegion(_completedCycles, _operation == Operation.Rti
                    ? Dynarec.ExitReason.Budget : Dynarec.ExitReason.None);
            }
        }
    }
}
