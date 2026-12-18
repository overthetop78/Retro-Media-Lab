using RetroMediaLab.Chips.CPU.Zilog.Z80.Z80.Enums;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using N = RetroMediaLab.Chips.CPU.Zilog.Z80.Z80.Constants.Z80BusJitConstants;
using F = RetroMediaLab.Chips.CPU.Zilog.Z80.Z80.Constants.Z80Flags;
using A = RetroMediaLab.Chips.CPU.Zilog.Z80.Z80.Services.Z80BusIrArithmetic;

namespace RetroMediaLab.Chips.CPU.Zilog.Z80.Z80.Services;

public sealed partial class CpuZ80
{
    private sealed partial class BusInstructionEmitter
    {
        private uint BlockDirection => (_opcode & 8) != 0 ? uint.MaxValue : 1u;

        private void EmitBlockIo()
        {
            if (_operation == CpuZ80Operation.BlockInput)
            {
                Store(N.Word.WZ, Word(Add(Load(N.Word.BC), C(BlockDirection))));
                Store(N.Word.Flow, (uint)CpuZ80Flow.BlockInput);
                Cycle(Z80BusCycle.IoRead, Load(N.Word.BC), C(0));
            }
            else Read(Load(N.Word.HL), CpuZ80Flow.BlockReadMemory);
        }

        private void EmitBlockRead(J.Value data)
        {
            Store(N.Word.Low, data);
            switch (_operation)
            {
                case CpuZ80Operation.BlockTransfer:
                    Write(Load(N.Word.DE), data, CpuZ80Flow.BlockWriteMemory, holdData: true);
                    break;
                case CpuZ80Operation.BlockCompare:
                    Internal(5, CpuZ80Flow.InternalBlockFinish);
                    break;
                case CpuZ80Operation.BlockOutput:
                    SetRegister(0, Sub(Register(0), C(1)));
                    Store(N.Word.WZ, Word(Add(Load(N.Word.BC), C(BlockDirection))));
                    Store(N.Word.Flow, (uint)CpuZ80Flow.BlockOutput);
                    Cycle(Z80BusCycle.IoWrite, Load(N.Word.BC), data);
                    break;
                default: throw new InvalidOperationException(N.StateError);
            }
        }

        private void EmitBlockIoFlags(J.Value sum)
        {
            J.Value b = Register(0);
            J.Value flags = Or(And(b, F.Sign | F.ResultBits),
                _b.Choose(Eq(b, 0), C(F.Zero), C(0)));
            flags = Or(flags, _b.Choose(And(Load(N.Word.Low), F.Sign), C(F.Subtract), C(0)));
            flags = Or(flags, _b.Choose(Op(J.IrOp.LessUnsigned, C(N.ByteMask), sum),
                C(F.HalfCarry | F.Carry), C(0)));
            flags = Or(flags, A.Parity(_b, Byte(Xor(And(sum, 7), b))));
            SetFlags(flags);
        }

        private void EmitBlockOperation()
        {
            Store(N.Word.HL, Word(Add(Load(N.Word.HL), C(BlockDirection))));
            switch (_operation)
            {
                case CpuZ80Operation.BlockTransfer:
                {
                    Call(N.Helper.ReleaseWrite);
                    Store(N.Word.DE, Word(Add(Load(N.Word.DE), C(BlockDirection))));
                    Store(N.Word.BC, Word(Sub(Load(N.Word.BC), C(1))));
                    J.Value sum = Add(Accumulator, Load(N.Word.Low));
                    J.Value flags = Or(And(Flags, F.Sign | F.Zero | F.Carry),
                        Or(And(sum, 8), Shl(And(sum, 2), 4)));
                    SetFlags(Or(flags, _b.Choose(NonZero(Load(N.Word.BC)), C(F.ParityOverflow), C(0))));
                    break;
                }
                case CpuZ80Operation.BlockCompare:
                {
                    A.Result compared = A.AddSubtract8(_b, Accumulator,
                        Load(N.Word.Low), C(0), subtract: true);
                    Store(N.Word.BC, Word(Sub(Load(N.Word.BC), C(1))));
                    Store(N.Word.WZ, Word(Add(Load(N.Word.WZ), C(BlockDirection))));
                    J.Value adjusted = Sub(Sub(Accumulator, Load(N.Word.Low)),
                        NonZero(And(compared.Flags, F.HalfCarry)));
                    J.Value flags = Or(And(compared.Flags, F.Sign | F.Zero | F.HalfCarry | F.Subtract),
                        Or(And(Flags, F.Carry), Or(And(adjusted, 8), Shl(And(adjusted, 2), 4))));
                    SetFlags(Or(flags, _b.Choose(NonZero(Load(N.Word.BC)), C(F.ParityOverflow), C(0))));
                    break;
                }
                case CpuZ80Operation.BlockInput:
                    SetRegister(0, Sub(Register(0), C(1)));
                    EmitBlockIoFlags(Add(Load(N.Word.Low), Byte(Add(Register(1), C(BlockDirection)))));
                    break;
                case CpuZ80Operation.BlockOutput:
                    EmitBlockIoFlags(Add(Load(N.Word.Low), Register(5, substituteIndex: false)));
                    break;
                default: throw new InvalidOperationException(N.StateError);
            }
            J.Value again = C(0);
            if ((_opcode & 0x10) != 0)
            {
                again = _operation switch
                {
                    CpuZ80Operation.BlockTransfer => NonZero(Load(N.Word.BC)),
                    CpuZ80Operation.BlockCompare => Op(J.IrOp.And,
                        NonZero(Load(N.Word.BC)), Eq(And(Flags, F.Zero), 0)),
                    _ => NonZero(Register(0))
                };
            }
            ConditionalInternal(again, 5, CpuZ80Flow.InternalBlockRepeat);
        }

        private void EmitBlockRepeat()
        {
            Store(N.Word.PC, Word(Sub(Load(N.Word.PC), C(2))));
            Store(N.Word.WZ, Word(Add(Load(N.Word.PC), C(1))));
            J.Value flags = Or(And(Flags, N.ByteMask ^ F.ResultBits),
                And(Shr(Load(N.Word.PC), N.ByteBits), F.ResultBits));
            if (_operation is CpuZ80Operation.BlockInput or CpuZ80Operation.BlockOutput)
            {
                J.Value b = Register(0);
                J.Value negative = NonZero(And(Load(N.Word.Low), F.Sign));
                J.Value changedB = Add(b, _b.Choose(negative, C(uint.MaxValue), C(1)));
                J.Value carryFlags = Xor(flags, Xor(A.Parity(_b, Byte(And(changedB, 7))), C(F.ParityOverflow)));
                J.Value half = Op(J.IrOp.Equal, And(b, 15), _b.Choose(negative, C(0), C(15)));
                carryFlags = Or(And(carryFlags, N.ByteMask ^ F.HalfCarry),
                    _b.Choose(half, C(F.HalfCarry), C(0)));
                J.Value noCarryFlags = Xor(flags,
                    Xor(A.Parity(_b, Byte(And(b, 7))), C(F.ParityOverflow)));
                flags = _b.Choose(And(flags, F.Carry), carryFlags, noCarryFlags);
            }
            SetFlags(flags);
            Retire();
        }
    }
}
