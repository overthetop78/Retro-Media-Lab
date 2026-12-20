using Cpu6809Constants = RetroMediaLab.Chips.CPU.Motorola.M6800.Chip6809.Constants.Cpu6809Constants;
using Cpu6809NativeConstants = RetroMediaLab.Chips.CPU.Motorola.M6800.Chip6809.Constants.Cpu6809CompilationConstants;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.CPU.Motorola.M6800.Chip6809.Services;

public sealed partial class Cpu6809
{
    private sealed partial class PortableFrontend
    {
        private sealed partial class InstructionEmitter
        {
            private Dynarec.Value ReadInstructionVector(uint address)
            {
                Call(Cpu6809NativeConstants.BusStatusHelper, [Const(0), Const(1)]);
                Dynarec.Value result = ReadWord(Const(address));
                Call(Cpu6809NativeConstants.BusStatusHelper, [Const(0), Const(0)]);
                return result;
            }

            private int SoftwareInterrupt(int page, bool undocumented)
            {
                Read(Load(Cpu6809NativeConstants.Word.Pc));
                Idle();
                if (!undocumented)
                    Store(Cpu6809NativeConstants.Word.Cc, Or(Load(Cpu6809NativeConstants.Word.Cc), Const(Cpu6809Constants.EntireState)));
                PushRegisters(byte.MaxValue, false);
                if (!undocumented && page == 0)
                    Store(Cpu6809NativeConstants.Word.Cc, Or(Load(Cpu6809NativeConstants.Word.Cc), Const(Cpu6809Constants.IrqMask | Cpu6809Constants.FirqMask)));
                Idle();
                uint vector = undocumented
                    ? page == Cpu6809Constants.FirstPrefix ? Cpu6809Constants.SwiTwoVector
                        : page == Cpu6809Constants.SecondPrefix ? Cpu6809Constants.FirqVector : Cpu6809Constants.ResetVector
                    : page == Cpu6809Constants.FirstPrefix ? Cpu6809Constants.SwiTwoVector
                        : page == Cpu6809Constants.SecondPrefix ? Cpu6809Constants.SwiThreeVector : Cpu6809Constants.SwiVector;
                Store(Cpu6809NativeConstants.Word.Pc, ReadInstructionVector(vector));
                return page == 0 ? 19 : 20;
            }

            private Dynarec.Value Branch(byte opcode, bool longBranch)
            {
                Dynarec.Value displacement = longBranch ? SignedWord(FetchWord()) : SignedByte(Fetch());
                Dynarec.Value taken = Cpu6809Ir.Condition(_b, opcode & Cpu6809Constants.NibbleMask, Load(Cpu6809NativeConstants.Word.Cc));
                Dynarec.Value pc = Load(Cpu6809NativeConstants.Word.Pc);
                Store(Cpu6809NativeConstants.Word.Pc, Choose(taken, Word(Add(pc, displacement)), pc));
                return longBranch && opcode != 0x20
                    ? Choose(taken, Const(6), Const(5))
                    : Const(longBranch ? 5u : 3u);
            }

            private int SimpleInstruction(byte opcode)
            {
                switch (opcode)
                {
                    case 0x12:
                    case 0x1b:
                        Read(Load(Cpu6809NativeConstants.Word.Pc));
                        return 2;
                    case 0x13:
                        Read(Load(Cpu6809NativeConstants.Word.Pc));
                        Store(Cpu6809NativeConstants.Word.Sync, Const(1));
                        Call(Cpu6809NativeConstants.BusStatusHelper, [Const(1), Const(0)]);
                        return 4;
                    case 0x14:
                    case 0x15:
                        Store(Cpu6809NativeConstants.Word.FreeRun, Const(1));
                        return 1;
                    case 0x16:
                    {
                        Dynarec.Value offset = SignedWord(FetchWord());
                        Store(Cpu6809NativeConstants.Word.Pc, Word(Add(Load(Cpu6809NativeConstants.Word.Pc), offset)));
                        return 5;
                    }
                    case 0x17:
                    {
                        Dynarec.Value offset = SignedWord(FetchWord());
                        Idle(4);
                        PushPc();
                        Store(Cpu6809NativeConstants.Word.Pc, Word(Add(Load(Cpu6809NativeConstants.Word.Pc), offset)));
                        return 9;
                    }
                    case 0x18:
                    {
                        Dynarec.Value cc = Load(Cpu6809NativeConstants.Word.Cc);
                        Dynarec.Value data = Read(Load(Cpu6809NativeConstants.Word.Pc));
                        Store(Cpu6809NativeConstants.Word.Cc, Byte(Or(ShiftLeft(Binary(Dynarec.IrOp.And, cc, data), 1),
                            ShiftRight(And(Load(Cpu6809NativeConstants.Word.Cc), Cpu6809Constants.Zero), 1))));
                        return 3;
                    }
                    case 0x19:
                    {
                        Read(Load(Cpu6809NativeConstants.Word.Pc));
                        Cpu6809Ir.Result adjusted = Cpu6809Ir.DecimalAdjust(_b, Load(Cpu6809NativeConstants.Word.A), Load(Cpu6809NativeConstants.Word.Cc));
                        Store(Cpu6809NativeConstants.Word.A, Publish(adjusted));
                        return 2;
                    }
                    case 0x1a:
                    {
                        Dynarec.Value cc = Load(Cpu6809NativeConstants.Word.Cc);
                        Store(Cpu6809NativeConstants.Word.Cc, Or(cc, Fetch()));
                        return 3;
                    }
                    case 0x1c:
                    {
                        Dynarec.Value cc = Load(Cpu6809NativeConstants.Word.Cc);
                        Store(Cpu6809NativeConstants.Word.Cc, Binary(Dynarec.IrOp.And, cc, Fetch()));
                        return 3;
                    }
                    case 0x1d:
                        Read(Load(Cpu6809NativeConstants.Word.Pc));
                        Store(Cpu6809NativeConstants.Word.A, Choose(IsNonZero(And(Load(Cpu6809NativeConstants.Word.B), Cpu6809Constants.ByteSign)), Const(Cpu6809NativeConstants.ByteMask), Const(0)));
                        Store(Cpu6809NativeConstants.Word.Cc, Cpu6809Ir.Nz(_b, Load(Cpu6809NativeConstants.Word.Cc), D(), true));
                        return 2;
                    case 0x38:
                    {
                        Idle();
                        Dynarec.Value cc = Load(Cpu6809NativeConstants.Word.Cc);
                        Store(Cpu6809NativeConstants.Word.Cc, Binary(Dynarec.IrOp.And, cc, Fetch()));
                        return 4;
                    }
                    case 0x39:
                        Read(Load(Cpu6809NativeConstants.Word.Pc));
                        Store(Cpu6809NativeConstants.Word.Pc, PullPc());
                        Read(Load(Cpu6809NativeConstants.Word.S));
                        return 5;
                    case 0x3a:
                        Read(Load(Cpu6809NativeConstants.Word.Pc));
                        Store(Cpu6809NativeConstants.Word.X, Word(Add(Load(Cpu6809NativeConstants.Word.X), Load(Cpu6809NativeConstants.Word.B))));
                        return 3;
                    case 0x3c:
                    {
                        Dynarec.Value cc = Load(Cpu6809NativeConstants.Word.Cc);
                        Store(Cpu6809NativeConstants.Word.Cc, Binary(Dynarec.IrOp.And, cc, Fetch()));
                        Read(Load(Cpu6809NativeConstants.Word.Pc));
                        Idle();
                        Store(Cpu6809NativeConstants.Word.Cc, Or(Load(Cpu6809NativeConstants.Word.Cc), Const(Cpu6809Constants.EntireState)));
                        PushRegisters(byte.MaxValue, false);
                        Store(Cpu6809NativeConstants.Word.Cwai, Const(1));
                        return 16;
                    }
                    case 0x3d:
                    {
                        Read(Load(Cpu6809NativeConstants.Word.Pc));
                        Dynarec.Value result = Word(Binary(Dynarec.IrOp.Multiply, Load(Cpu6809NativeConstants.Word.A), Load(Cpu6809NativeConstants.Word.B)));
                        SetD(result);
                        Dynarec.Value cc = SetFlag(Load(Cpu6809NativeConstants.Word.Cc), Cpu6809Constants.Zero, Equal(result, Const(0)));
                        Store(Cpu6809NativeConstants.Word.Cc, SetFlag(cc, Cpu6809Constants.Carry, IsNonZero(And(Byte(result), Cpu6809Constants.ByteSign))));
                        return 11;
                    }
                    default:
                        throw Illegal(opcode);
                }
            }
        }
    }
}
