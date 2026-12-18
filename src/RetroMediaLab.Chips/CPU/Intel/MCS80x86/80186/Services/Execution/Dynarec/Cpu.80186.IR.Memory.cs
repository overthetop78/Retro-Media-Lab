using C = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Cpu80186Constants;
using N = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Cpu80186JitConstants;
using T = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Cpu80186Timings;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;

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
                int index = modrm >> C.ModRmOperationShift & C.RegisterMask;
                switch (opcode)
                {
                    case 0x62:
                    {
                        if (operand.IsRegister)
                        {
                            RaiseIf(Const(1), C.InvalidOpcodeVector, false, T.ExceptionDecode);
                            return T.ExceptionDecode;
                        }
                        J.Value bound = SignedWord(Register(index));
                        J.Value lower = SignedWord(ReadOperandWord(operand, 0));
                        J.Value upper = SignedWord(ReadOperandWord(operand, C.StackWordBytes));
                        RaiseIf(Or(Binary(J.IrOp.LessSigned, bound, lower), Binary(J.IrOp.LessSigned, upper, bound)),
                            C.BoundsVector, false, T.Bounds);
                        return T.Bounds;
                    }
                    case 0x69:
                    case 0x6b:
                        return ImmediateMultiply(opcode, modrm, operand);
                    case 0x84:
                    case 0x85:
                    {
                        J.Value left = ReadOperand(operand, word);
                        Alu(4, left, ReadRegister(index, word), word);
                        return operand.IsRegister ? T.RegisterAlu : T.MemoryAlu;
                    }
                    case 0x86:
                    case 0x87:
                    {
                        J.Value value = ReadOperand(operand, word);
                        WriteOperand(operand, ReadRegister(index, word), word);
                        WriteRegister(index, value, word);
                        return operand.IsRegister ? T.RegisterExchange : T.MemoryExchange;
                    }
                    case >= 0x88 and <= 0x8b:
                        if ((opcode & 2) == 0) WriteOperand(operand, ReadRegister(index, word), word);
                        else WriteRegister(index, ReadOperand(operand, word), word);
                        return operand.IsRegister ? T.RegisterMove
                            : (opcode & 2) != 0 ? T.MemoryToRegisterMove : T.RegisterToMemoryMove;
                    case 0x8c:
                    case 0x8e:
                        if (index >= N.SegmentCount || opcode == 0x8e && index == C.Cs)
                        {
                            RaiseIf(Const(1), C.InvalidOpcodeVector, false, T.ExceptionDecode);
                            return T.ExceptionDecode;
                        }
                        if (opcode == 0x8c) WriteOperand(operand, Segment(index), true);
                        else
                        {
                            Segment(index, ReadOperand(operand, true));
                            Store(N.Word.InterruptDelay, Const(1));
                            Store(N.Word.SuppressSingleStep, Const(1));
                        }
                        return operand.IsRegister ? T.RegisterMove
                            : opcode == 0x8c ? T.SegmentToMemoryMove : T.MemoryToRegisterMove;
                    case 0x8d:
                        if (operand.IsRegister) RaiseIf(Const(1), C.InvalidOpcodeVector, false, T.EffectiveAddress);
                        else Register(index, operand.Offset);
                        return T.EffectiveAddress;
                    case 0x8f:
                        if (index != 0)
                        {
                            RaiseIf(Const(1), C.InvalidOpcodeVector, false, T.ExceptionDecode);
                            return T.ExceptionDecode;
                        }
                        WriteOperand(operand, Pop(), true);
                        return operand.IsRegister ? T.RegisterPop : T.MemoryPop;
                    case 0xc4:
                    case 0xc5:
                        if (operand.IsRegister)
                        {
                            RaiseIf(Const(1), C.InvalidOpcodeVector, false, T.ExceptionDecode);
                            return T.ExceptionDecode;
                        }
                        Register(index, ReadOperandWord(operand, 0));
                        Segment(opcode == 0xc4 ? C.Es : C.Ds, ReadOperandWord(operand, C.StackWordBytes));
                        return T.PointerLoad;
                    case 0xc6:
                    case 0xc7:
                        if (index != 0)
                        {
                            RaiseIf(Const(1), C.InvalidOpcodeVector, false, T.ExceptionDecode);
                            return T.ExceptionDecode;
                        }
                        WriteOperand(operand, word ? FetchWord() : Fetch(), word);
                        return operand.IsRegister ? word ? T.WordImmediateMove : T.ByteImmediateMove
                            : word ? T.WordImmediateMemoryMove : T.ByteImmediateMemoryMove;
                    case >= 0xd8 and <= 0xdf:
                        if (!operand.IsRegister) ReadOperand(operand, true);
                        return T.Escape;
                    default:
                        throw new InvalidOperationException(N.StateError);
                }
            }
        }
    }
}
