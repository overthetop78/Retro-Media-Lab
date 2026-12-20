using Z80CompilationArithmetic = RetroMediaLab.Chips.CPU.Zilog.Z80.Common.Services.Compilation.Z80CompilationArithmetic;
using RetroMediaLab.Chips.CPU.Zilog.Z80.Bus.Enums;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Z80BusCompilationConstants = RetroMediaLab.Chips.CPU.Zilog.Z80.Bus.Constants.Z80BusCompilationConstants;
using Z80Flags = RetroMediaLab.Chips.CPU.Zilog.Z80.Bus.Constants.Z80Flags;

namespace RetroMediaLab.Chips.CPU.Zilog.Z80.Bus.Services;

public sealed partial class CpuZ80
{
    private sealed partial class BusInstructionEmitter
    {
        private uint BlockDirection => (_opcode & 8) != 0 ? uint.MaxValue : 1u;

        private void EmitBlockIo()
        {
            if (_operation == CpuZ80Operation.BlockInput)
            {
                Store(Z80BusCompilationConstants.Word.WZ, Word(Add(Load(Z80BusCompilationConstants.Word.BC), C(BlockDirection))));
                Store(Z80BusCompilationConstants.Word.Flow, (uint)CpuZ80Flow.BlockInput);
                Cycle(Z80BusCycle.IoRead, Load(Z80BusCompilationConstants.Word.BC), C(0));
            }
            else Read(Load(Z80BusCompilationConstants.Word.HL), CpuZ80Flow.BlockReadMemory);
        }

        private void EmitBlockRead(Dynarec.Value data)
        {
            Store(Z80BusCompilationConstants.Word.Low, data);
            switch (_operation)
            {
                case CpuZ80Operation.BlockTransfer:
                    Write(Load(Z80BusCompilationConstants.Word.DE), data, CpuZ80Flow.BlockWriteMemory, holdData: true);
                    break;
                case CpuZ80Operation.BlockCompare:
                    Internal(5, CpuZ80Flow.InternalBlockFinish);
                    break;
                case CpuZ80Operation.BlockOutput:
                    SetRegister(0, Sub(Register(0), C(1)));
                    Store(Z80BusCompilationConstants.Word.WZ, Word(Add(Load(Z80BusCompilationConstants.Word.BC), C(BlockDirection))));
                    Store(Z80BusCompilationConstants.Word.Flow, (uint)CpuZ80Flow.BlockOutput);
                    Cycle(Z80BusCycle.IoWrite, Load(Z80BusCompilationConstants.Word.BC), data);
                    break;
                default: throw new InvalidOperationException(Z80BusCompilationConstants.StateError);
            }
        }

        private void EmitBlockIoFlags(Dynarec.Value sum)
        {
            Dynarec.Value b = Register(0);
            Dynarec.Value flags = Or(And(b, Z80Flags.Sign | Z80Flags.ResultBits),
                Choose(Eq(b, 0), C(Z80Flags.Zero), C(0)));
            flags = Or(flags, Choose(And(Load(Z80BusCompilationConstants.Word.Low), Z80Flags.Sign), C(Z80Flags.Subtract), C(0)));
            flags = Or(flags, Choose(Op(Dynarec.IrOp.LessUnsigned, C(Z80BusCompilationConstants.ByteMask), sum),
                C(Z80Flags.HalfCarry | Z80Flags.Carry), C(0)));
            flags = Or(flags, Z80CompilationArithmetic.Parity(_b, FlagsAccess, Byte(Xor(And(sum, 7), b))));
            SetFlags(flags);
        }

        private void EmitBlockOperation()
        {
            Store(Z80BusCompilationConstants.Word.HL, Word(Add(Load(Z80BusCompilationConstants.Word.HL), C(BlockDirection))));
            switch (_operation)
            {
                case CpuZ80Operation.BlockTransfer:
                {
                    Call(Z80BusCompilationConstants.Helper.ReleaseWrite);
                    Store(Z80BusCompilationConstants.Word.DE, Word(Add(Load(Z80BusCompilationConstants.Word.DE), C(BlockDirection))));
                    Store(Z80BusCompilationConstants.Word.BC, Word(Sub(Load(Z80BusCompilationConstants.Word.BC), C(1))));
                    Dynarec.Value sum = Add(Accumulator, Load(Z80BusCompilationConstants.Word.Low));
                    Dynarec.Value flags = Or(And(Flags, Z80Flags.Sign | Z80Flags.Zero | Z80Flags.Carry),
                        Or(And(sum, 8), Shl(And(sum, 2), 4)));
                    SetFlags(Or(flags, Choose(NonZero(Load(Z80BusCompilationConstants.Word.BC)), C(Z80Flags.ParityOverflow), C(0))));
                    break;
                }
                case CpuZ80Operation.BlockCompare:
                {
                    Z80CompilationArithmetic.Result compared = Z80CompilationArithmetic.AddSubtract8(_b, FlagsAccess, Accumulator,
                        Load(Z80BusCompilationConstants.Word.Low), C(0), subtract: true);
                    Store(Z80BusCompilationConstants.Word.BC, Word(Sub(Load(Z80BusCompilationConstants.Word.BC), C(1))));
                    Store(Z80BusCompilationConstants.Word.WZ, Word(Add(Load(Z80BusCompilationConstants.Word.WZ), C(BlockDirection))));
                    Dynarec.Value adjusted = Sub(Sub(Accumulator, Load(Z80BusCompilationConstants.Word.Low)),
                        NonZero(And(compared.Flags, Z80Flags.HalfCarry)));
                    Dynarec.Value flags = Or(And(compared.Flags, Z80Flags.Sign | Z80Flags.Zero | Z80Flags.HalfCarry | Z80Flags.Subtract),
                        Or(And(Flags, Z80Flags.Carry), Or(And(adjusted, 8), Shl(And(adjusted, 2), 4))));
                    SetFlags(Or(flags, Choose(NonZero(Load(Z80BusCompilationConstants.Word.BC)), C(Z80Flags.ParityOverflow), C(0))));
                    break;
                }
                case CpuZ80Operation.BlockInput:
                    SetRegister(0, Sub(Register(0), C(1)));
                    EmitBlockIoFlags(Add(Load(Z80BusCompilationConstants.Word.Low), Byte(Add(Register(1), C(BlockDirection)))));
                    break;
                case CpuZ80Operation.BlockOutput:
                    EmitBlockIoFlags(Add(Load(Z80BusCompilationConstants.Word.Low), Register(5, substituteIndex: false)));
                    break;
                default: throw new InvalidOperationException(Z80BusCompilationConstants.StateError);
            }
            Dynarec.Value again = C(0);
            if ((_opcode & 0x10) != 0)
            {
                again = _operation switch
                {
                    CpuZ80Operation.BlockTransfer => NonZero(Load(Z80BusCompilationConstants.Word.BC)),
                    CpuZ80Operation.BlockCompare => Op(Dynarec.IrOp.And,
                        NonZero(Load(Z80BusCompilationConstants.Word.BC)), Eq(And(Flags, Z80Flags.Zero), 0)),
                    _ => NonZero(Register(0))
                };
            }
            ConditionalInternal(again, 5, CpuZ80Flow.InternalBlockRepeat);
        }

        private void EmitBlockRepeat()
        {
            Store(Z80BusCompilationConstants.Word.PC, Word(Sub(Load(Z80BusCompilationConstants.Word.PC), C(2))));
            Store(Z80BusCompilationConstants.Word.WZ, Word(Add(Load(Z80BusCompilationConstants.Word.PC), C(1))));
            Dynarec.Value flags = Or(And(Flags, Z80BusCompilationConstants.ByteMask ^ Z80Flags.ResultBits),
                And(Shr(Load(Z80BusCompilationConstants.Word.PC), Z80BusCompilationConstants.ByteBits), Z80Flags.ResultBits));
            if (_operation is CpuZ80Operation.BlockInput or CpuZ80Operation.BlockOutput)
            {
                Dynarec.Value b = Register(0);
                Dynarec.Value negative = NonZero(And(Load(Z80BusCompilationConstants.Word.Low), Z80Flags.Sign));
                Dynarec.Value changedB = Add(b, Choose(negative, C(uint.MaxValue), C(1)));
                Dynarec.Value carryFlags = Xor(flags, Xor(Z80CompilationArithmetic.Parity(_b, FlagsAccess, Byte(And(changedB, 7))), C(Z80Flags.ParityOverflow)));
                Dynarec.Value half = Op(Dynarec.IrOp.Equal, And(b, 15), Choose(negative, C(0), C(15)));
                carryFlags = Or(And(carryFlags, Z80BusCompilationConstants.ByteMask ^ Z80Flags.HalfCarry),
                    Choose(half, C(Z80Flags.HalfCarry), C(0)));
                Dynarec.Value noCarryFlags = Xor(flags,
                    Xor(Z80CompilationArithmetic.Parity(_b, FlagsAccess, Byte(And(b, 7))), C(Z80Flags.ParityOverflow)));
                flags = Choose(And(flags, Z80Flags.Carry), carryFlags, noCarryFlags);
            }
            SetFlags(flags);
            Retire();
        }
    }
}
