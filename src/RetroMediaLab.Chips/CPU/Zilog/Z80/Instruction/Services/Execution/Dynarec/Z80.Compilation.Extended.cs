using Z80DecodeTable = RetroMediaLab.Chips.CPU.Zilog.Z80.Common.Services.Z80DecodeTable;
using Z80CompilationArithmetic = RetroMediaLab.Chips.CPU.Zilog.Z80.Common.Services.Compilation.Z80CompilationArithmetic;
using RetroMediaLab.Chips.CPU.Zilog.Z80.Common.Enums;
using Z80InstructionCompilationConstants = RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction.Z80InstructionCompilationConstants;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction;

public sealed partial class CpuZ80<TBus> where TBus : class, ICpuZ80Bus
{
    private sealed unsafe partial class PortableFrontend
    {
        private sealed partial class InstructionEmitter
        {
            private Dynarec.Value FlagLookup(Z80FlagsTable table, Dynarec.Value value) => FlagsAccess.Read(_b, table, value);

            private void NibbleRotate(bool left)
            {
                Dynarec.Value value = Read(PairWord(Z80InstructionCompilationConstants.Word.Hl));
                PairWord(Z80InstructionCompilationConstants.Word.Wz, Add(PairWord(Z80InstructionCompilationConstants.Word.Hl), Const(1)));
                Dynarec.Value memory = left
                    ? Or(Shl(value, 4), And(A(), Z80InstructionCompilationConstants.NibbleMask))
                    : Or(Shr(value, 4), Shl(A(), 4));
                Write(PairWord(Z80InstructionCompilationConstants.Word.Hl), memory);
                A(Or(And(A(), Z80InstructionCompilationConstants.ByteMask & ~(uint)Z80InstructionCompilationConstants.NibbleMask), left ? Shr(value, 4) : And(value, Z80InstructionCompilationConstants.NibbleMask)));
                F(Or(And(F(), CF), FlagLookup(Z80FlagsTable.Parity, A())));
            }

            private void EmitExtended(byte opcode)
            {
                ref readonly var decoded = ref Z80DecodeTable.Decode(opcode);
                if (opcode is >= 0x40 and <= 0x7f)
                {
                    int register = decoded.Register;
                    Z80InstructionCompilationConstants.Word pair = Pair(decoded.Pair);
                    switch (decoded.Source)
                    {
                        case 0:
                        {
                            Dynarec.Value value = Input(PairWord(Z80InstructionCompilationConstants.Word.Bc));
                            if (register != 6) Register(register, value);
                            Dynarec.Value readBack = register == 6 ? value : Register(register);
                            F(Or(And(F(), CF), FlagLookup(Z80FlagsTable.Parity, readBack)));
                            if (register == 7) PairWord(Z80InstructionCompilationConstants.Word.Wz, Add(PairWord(Z80InstructionCompilationConstants.Word.Bc), Const(1)));
                            return;
                        }
                        case 1:
                            Output(PairWord(Z80InstructionCompilationConstants.Word.Bc), register == 6 ? Const(0) : Register(register));
                            if (register == 7) PairWord(Z80InstructionCompilationConstants.Word.Wz, Add(PairWord(Z80InstructionCompilationConstants.Word.Bc), Const(1)));
                            return;
                        case 2:
                        {
                            Dynarec.Value destination = Load(Z80InstructionCompilationConstants.Word.Hl);
                            Dynarec.Value source = Load(pair);
                            PairWord(Z80InstructionCompilationConstants.Word.Wz, Add(PairWord(Z80InstructionCompilationConstants.Word.Hl), Const(1)));
                            PairWord(Z80InstructionCompilationConstants.Word.Hl, Apply(Z80CompilationArithmetic.Carry16(_b, destination, source, F(), (opcode & 8) == 0)));
                            return;
                        }
                        case 3:
                            Store(Z80InstructionCompilationConstants.Word.EffectiveAddress, ArgumentWord());
                            if ((opcode & 8) == 0) WritePair(Load(Z80InstructionCompilationConstants.Word.EffectiveAddress), pair);
                            else ReadPair(Load(Z80InstructionCompilationConstants.Word.EffectiveAddress), pair);
                            PairWord(Z80InstructionCompilationConstants.Word.Wz, Add(Load(Z80InstructionCompilationConstants.Word.EffectiveAddress), Const(1)));
                            return;
                        case 4:
                        {
                            Dynarec.Value original = A();
                            A(Const(0));
                            Alu(2, original);
                            return;
                        }
                        case 5:
                            Pop(Z80InstructionCompilationConstants.Word.Pc);
                            PairWord(Z80InstructionCompilationConstants.Word.Wz, PairWord(Z80InstructionCompilationConstants.Word.Pc));
                            Store(Z80InstructionCompilationConstants.Word.Iff1, Byte(Load(Z80InstructionCompilationConstants.Word.Iff2)));
                            return;
                        case 6:
                        {
                            int mode = opcode >> 3 & 3;
                            Store(Z80InstructionCompilationConstants.Word.Im, Const(mode < 2 ? 0u : (uint)(mode - 1)));
                            return;
                        }
                    }
                    switch (opcode)
                    {
                        case 0x47: Store(Z80InstructionCompilationConstants.Word.I, Byte(A())); break;
                        case 0x4f:
                            Store(Z80InstructionCompilationConstants.Word.R, Byte(A()));
                            Store(Z80InstructionCompilationConstants.Word.R2, And(A(), Z80InstructionCompilationConstants.RefreshHighBit));
                            break;
                        case 0x57:
                            A(Load(Z80InstructionCompilationConstants.Word.I));
                            F(Or(Or(And(F(), CF), FlagLookup(Z80FlagsTable.Sz, A())), Shl(Load(Z80InstructionCompilationConstants.Word.Iff2), 2)));
                            break;
                        case 0x5f:
                            A(Or(And(Load(Z80InstructionCompilationConstants.Word.R), Z80InstructionCompilationConstants.RefreshValueMask), Load(Z80InstructionCompilationConstants.Word.R2)));
                            F(Or(Or(And(F(), CF), FlagLookup(Z80FlagsTable.Sz, A())), Shl(Load(Z80InstructionCompilationConstants.Word.Iff2), 2)));
                            break;
                        case 0x67: NibbleRotate(false); break;
                        case 0x6f: NibbleRotate(true); break;
                    }
                    return;
                }
                switch (opcode)
                {
                    case 0xa0: case 0xa1: case 0xa2: case 0xa3:
                    case 0xa8: case 0xa9: case 0xaa: case 0xab:
                    case 0xb0: case 0xb1: case 0xb2: case 0xb3:
                    case 0xb8: case 0xb9: case 0xba: case 0xbb:
                        EmitBlock(opcode);
                        break;
                }
            }
        }
    }
}
