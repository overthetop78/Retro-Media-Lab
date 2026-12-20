using Cpu80186Constants = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Cpu80186Constants;
using Cpu80186CompilationConstants = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Cpu80186CompilationConstants;
using Cpu80186Timings = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Cpu80186Timings;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Services;

public sealed partial class Cpu80186
{
    private sealed unsafe partial class PortableFrontend
    {
        private sealed partial class InstructionEmitter
        {
            private int MemoryInstruction(byte opcode, byte modrm, OperandRef operand)
            {
                bool word = (opcode & 1) != 0;
                int index = modrm >> Cpu80186Constants.ModRmOperationShift & Cpu80186Constants.RegisterMask;
                switch (opcode)
                {
                    case 0x62:
                    {
                        if (operand.IsRegister)
                        {
                            RaiseIf(Const(1), Cpu80186Constants.InvalidOpcodeVector, false, Cpu80186Timings.ExceptionDecode);
                            return Cpu80186Timings.ExceptionDecode;
                        }
                        Dynarec.Value bound = SignedWord(Register(index));
                        Dynarec.Value lower = SignedWord(ReadOperandWord(operand, 0));
                        Dynarec.Value upper = SignedWord(ReadOperandWord(operand, Cpu80186Constants.StackWordBytes));
                        RaiseIf(Or(Binary(Dynarec.IrOp.LessSigned, bound, lower), Binary(Dynarec.IrOp.LessSigned, upper, bound)),
                            Cpu80186Constants.BoundsVector, false, Cpu80186Timings.Bounds);
                        return Cpu80186Timings.Bounds;
                    }
                    case 0x69:
                    case 0x6b:
                        return ImmediateMultiply(opcode, modrm, operand);
                    case 0x84:
                    case 0x85:
                    {
                        Dynarec.Value left = ReadOperand(operand, word);
                        Alu(4, left, ReadRegister(index, word), word);
                        return operand.IsRegister ? Cpu80186Timings.RegisterAlu : Cpu80186Timings.MemoryAlu;
                    }
                    case 0x86:
                    case 0x87:
                    {
                        Dynarec.Value value = ReadOperand(operand, word);
                        WriteOperand(operand, ReadRegister(index, word), word);
                        WriteRegister(index, value, word);
                        return operand.IsRegister ? Cpu80186Timings.RegisterExchange : Cpu80186Timings.MemoryExchange;
                    }
                    case >= 0x88 and <= 0x8b:
                        if ((opcode & 2) == 0) WriteOperand(operand, ReadRegister(index, word), word);
                        else WriteRegister(index, ReadOperand(operand, word), word);
                        return operand.IsRegister ? Cpu80186Timings.RegisterMove
                            : (opcode & 2) != 0 ? Cpu80186Timings.MemoryToRegisterMove : Cpu80186Timings.RegisterToMemoryMove;
                    case 0x8c:
                    case 0x8e:
                        if (index >= Cpu80186CompilationConstants.SegmentCount || opcode == 0x8e && index == Cpu80186Constants.Cs)
                        {
                            RaiseIf(Const(1), Cpu80186Constants.InvalidOpcodeVector, false, Cpu80186Timings.ExceptionDecode);
                            return Cpu80186Timings.ExceptionDecode;
                        }
                        if (opcode == 0x8c) WriteOperand(operand, Segment(index), true);
                        else
                        {
                            Segment(index, ReadOperand(operand, true));
                            Store(Cpu80186CompilationConstants.Word.InterruptDelay, Const(1));
                            Store(Cpu80186CompilationConstants.Word.SuppressSingleStep, Const(1));
                        }
                        return operand.IsRegister ? Cpu80186Timings.RegisterMove
                            : opcode == 0x8c ? Cpu80186Timings.SegmentToMemoryMove : Cpu80186Timings.MemoryToRegisterMove;
                    case 0x8d:
                        if (operand.IsRegister) RaiseIf(Const(1), Cpu80186Constants.InvalidOpcodeVector, false, Cpu80186Timings.EffectiveAddress);
                        else Register(index, operand.Offset);
                        return Cpu80186Timings.EffectiveAddress;
                    case 0x8f:
                        if (index != 0)
                        {
                            RaiseIf(Const(1), Cpu80186Constants.InvalidOpcodeVector, false, Cpu80186Timings.ExceptionDecode);
                            return Cpu80186Timings.ExceptionDecode;
                        }
                        WriteOperand(operand, Pop(), true);
                        return operand.IsRegister ? Cpu80186Timings.RegisterPop : Cpu80186Timings.MemoryPop;
                    case 0xc4:
                    case 0xc5:
                        if (operand.IsRegister)
                        {
                            RaiseIf(Const(1), Cpu80186Constants.InvalidOpcodeVector, false, Cpu80186Timings.ExceptionDecode);
                            return Cpu80186Timings.ExceptionDecode;
                        }
                        Register(index, ReadOperandWord(operand, 0));
                        Segment(opcode == 0xc4 ? Cpu80186Constants.Es : Cpu80186Constants.Ds, ReadOperandWord(operand, Cpu80186Constants.StackWordBytes));
                        return Cpu80186Timings.PointerLoad;
                    case 0xc6:
                    case 0xc7:
                        if (index != 0)
                        {
                            RaiseIf(Const(1), Cpu80186Constants.InvalidOpcodeVector, false, Cpu80186Timings.ExceptionDecode);
                            return Cpu80186Timings.ExceptionDecode;
                        }
                        WriteOperand(operand, word ? FetchWord() : Fetch(), word);
                        return operand.IsRegister ? word ? Cpu80186Timings.WordImmediateMove : Cpu80186Timings.ByteImmediateMove
                            : word ? Cpu80186Timings.WordImmediateMemoryMove : Cpu80186Timings.ByteImmediateMemoryMove;
                    case >= 0xd8 and <= 0xdf:
                        if (!operand.IsRegister) ReadOperand(operand, true);
                        return Cpu80186Timings.Escape;
                    default:
                        throw new InvalidOperationException(Cpu80186CompilationConstants.StateError);
                }
            }
        }
    }
}
