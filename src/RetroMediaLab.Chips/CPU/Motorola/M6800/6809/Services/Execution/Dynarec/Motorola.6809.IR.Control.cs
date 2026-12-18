using C = RetroMediaLab.Chips.CPU.Motorola.M6800.Chip6809.Constants.Cpu6809Constants;
using N = RetroMediaLab.Chips.CPU.Motorola.M6800.Chip6809.Constants.Cpu6809JitConstants;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;

namespace RetroMediaLab.Chips.CPU.Motorola.M6800.Chip6809.Services;

public sealed partial class Cpu6809
{
    private sealed partial class PortableFrontend
    {
        private sealed partial class InstructionEmitter
        {
            private J.Value ReadInstructionVector(uint address)
            {
                Call(N.BusStatusHelper, [Const(0), Const(1)]);
                J.Value result = ReadWord(Const(address));
                Call(N.BusStatusHelper, [Const(0), Const(0)]);
                return result;
            }

            private int SoftwareInterrupt(int page, bool undocumented)
            {
                Read(Load(N.Word.Pc));
                Idle();
                if (!undocumented)
                    Store(N.Word.Cc, Or(Load(N.Word.Cc), Const(C.EntireState)));
                PushRegisters(byte.MaxValue, false);
                if (!undocumented && page == 0)
                    Store(N.Word.Cc, Or(Load(N.Word.Cc), Const(C.IrqMask | C.FirqMask)));
                Idle();
                uint vector = undocumented
                    ? page == C.FirstPrefix ? C.SwiTwoVector
                        : page == C.SecondPrefix ? C.FirqVector : C.ResetVector
                    : page == C.FirstPrefix ? C.SwiTwoVector
                        : page == C.SecondPrefix ? C.SwiThreeVector : C.SwiVector;
                Store(N.Word.Pc, ReadInstructionVector(vector));
                return page == 0 ? 19 : 20;
            }

            private J.Value Branch(byte opcode, bool longBranch)
            {
                J.Value displacement = longBranch ? SignedWord(FetchWord()) : SignedByte(Fetch());
                J.Value taken = Cpu6809Ir.Condition(_b, opcode & C.NibbleMask, Load(N.Word.Cc));
                J.Value pc = Load(N.Word.Pc);
                Store(N.Word.Pc, _b.Choose(taken, Word(Add(pc, displacement)), pc));
                return longBranch && opcode != 0x20
                    ? _b.Choose(taken, Const(6), Const(5))
                    : Const(longBranch ? 5u : 3u);
            }

            private int SimpleInstruction(byte opcode)
            {
                switch (opcode)
                {
                    case 0x12:
                    case 0x1b:
                        Read(Load(N.Word.Pc));
                        return 2;
                    case 0x13:
                        Read(Load(N.Word.Pc));
                        Store(N.Word.Sync, Const(1));
                        Call(N.BusStatusHelper, [Const(1), Const(0)]);
                        return 4;
                    case 0x14:
                    case 0x15:
                        Store(N.Word.FreeRun, Const(1));
                        return 1;
                    case 0x16:
                    {
                        J.Value offset = SignedWord(FetchWord());
                        Store(N.Word.Pc, Word(Add(Load(N.Word.Pc), offset)));
                        return 5;
                    }
                    case 0x17:
                    {
                        J.Value offset = SignedWord(FetchWord());
                        Idle(4);
                        PushPc();
                        Store(N.Word.Pc, Word(Add(Load(N.Word.Pc), offset)));
                        return 9;
                    }
                    case 0x18:
                    {
                        J.Value cc = Load(N.Word.Cc);
                        J.Value data = Read(Load(N.Word.Pc));
                        Store(N.Word.Cc, Byte(Or(ShiftLeft(Binary(J.IrOp.And, cc, data), 1),
                            ShiftRight(And(Load(N.Word.Cc), C.Zero), 1))));
                        return 3;
                    }
                    case 0x19:
                    {
                        Read(Load(N.Word.Pc));
                        Cpu6809Ir.Result adjusted = Cpu6809Ir.DecimalAdjust(_b, Load(N.Word.A), Load(N.Word.Cc));
                        Store(N.Word.A, Publish(adjusted));
                        return 2;
                    }
                    case 0x1a:
                    {
                        J.Value cc = Load(N.Word.Cc);
                        Store(N.Word.Cc, Or(cc, Fetch()));
                        return 3;
                    }
                    case 0x1c:
                    {
                        J.Value cc = Load(N.Word.Cc);
                        Store(N.Word.Cc, Binary(J.IrOp.And, cc, Fetch()));
                        return 3;
                    }
                    case 0x1d:
                        Read(Load(N.Word.Pc));
                        Store(N.Word.A, _b.Choose(IsNonZero(And(Load(N.Word.B), C.ByteSign)), Const(N.ByteMask), Const(0)));
                        Store(N.Word.Cc, Cpu6809Ir.Nz(_b, Load(N.Word.Cc), D(), true));
                        return 2;
                    case 0x38:
                    {
                        Idle();
                        J.Value cc = Load(N.Word.Cc);
                        Store(N.Word.Cc, Binary(J.IrOp.And, cc, Fetch()));
                        return 4;
                    }
                    case 0x39:
                        Read(Load(N.Word.Pc));
                        Store(N.Word.Pc, PullPc());
                        Read(Load(N.Word.S));
                        return 5;
                    case 0x3a:
                        Read(Load(N.Word.Pc));
                        Store(N.Word.X, Word(Add(Load(N.Word.X), Load(N.Word.B))));
                        return 3;
                    case 0x3c:
                    {
                        J.Value cc = Load(N.Word.Cc);
                        Store(N.Word.Cc, Binary(J.IrOp.And, cc, Fetch()));
                        Read(Load(N.Word.Pc));
                        Idle();
                        Store(N.Word.Cc, Or(Load(N.Word.Cc), Const(C.EntireState)));
                        PushRegisters(byte.MaxValue, false);
                        Store(N.Word.Cwai, Const(1));
                        return 16;
                    }
                    case 0x3d:
                    {
                        Read(Load(N.Word.Pc));
                        J.Value result = Word(Binary(J.IrOp.Multiply, Load(N.Word.A), Load(N.Word.B)));
                        SetD(result);
                        J.Value cc = SetFlag(Load(N.Word.Cc), C.Zero, Equal(result, Const(0)));
                        Store(N.Word.Cc, SetFlag(cc, C.Carry, IsNonZero(And(Byte(result), C.ByteSign))));
                        return 11;
                    }
                    default:
                        throw Illegal(opcode);
                }
            }
        }
    }
}
