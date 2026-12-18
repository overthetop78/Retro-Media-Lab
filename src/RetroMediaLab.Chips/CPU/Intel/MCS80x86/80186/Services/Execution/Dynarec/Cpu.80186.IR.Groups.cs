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
            private int ArithmeticInstruction(byte opcode, byte modrm, OperandRef operand)
            {
                int operation = opcode >> C.ModRmOperationShift;
                int form = opcode & C.RegisterMask;
                bool word = (form & 1) != 0;
                int register = modrm >> C.ModRmOperationShift & C.RegisterMask;
                J.Value left = ReadOperand(operand, word);
                J.Value right = ReadRegister(register, word);
                bool toRegister = (form & 2) != 0;
                J.Value result = toRegister ? Alu(operation, right, left, word) : Alu(operation, left, right, word);
                if (operation != 7)
                {
                    if (toRegister) WriteRegister(register, result, word);
                    else WriteOperand(operand, result, word);
                }
                return operand.IsRegister ? T.RegisterAlu : T.MemoryAlu;
            }

            private int ImmediateArithmetic(byte opcode, byte modrm, OperandRef operand)
            {
                bool word = (opcode & 1) != 0;
                int operation = modrm >> C.ModRmOperationShift & C.RegisterMask;
                J.Value immediate = opcode == 0x83 ? Word(SignedByte(Fetch())) : word ? FetchWord() : Fetch();
                J.Value result = Alu(operation, ReadOperand(operand, word), immediate, word);
                if (operation != 7) WriteOperand(operand, result, word);
                return operand.IsRegister ? T.ImmediateAlu : operation == 7 ? T.MemoryAlu : T.ImmediateMemoryAlu;
            }

            private int UnaryGroup(byte opcode, byte modrm, OperandRef operand)
            {
                bool word = (opcode & 1) != 0;
                J.Value value = ReadOperand(operand, word);
                int operation = modrm >> C.ModRmOperationShift & C.RegisterMask;
                if (operation <= 1) Alu(4, value, word ? FetchWord() : Fetch(), word);
                else if (operation == 2) WriteOperand(operand, _b.Unary(J.IrOp.Not, value, J.IrType.I32), word);
                else if (operation == 3) WriteOperand(operand, Alu(5, Const(0), value, word), word);
                else return MultiplyDivide(operation, value, word, operand.IsRegister);
                return operand.IsRegister ? operation <= 1 ? T.ImmediateAlu : T.RegisterUnary : T.MemoryUnary;
            }

            private int GroupFive(byte opcode, byte modrm, OperandRef operand)
            {
                bool word = opcode == 0xff;
                int operation = modrm >> C.ModRmOperationShift & C.RegisterMask;
                J.Value value = ReadOperand(operand, word);
                int cycles = operation switch
                {
                    0 or 1 => operand.IsRegister ? T.RegisterAlu : T.MemoryIncrement,
                    2 => operand.IsRegister ? T.RegisterCall : T.MemoryNearCall,
                    3 => T.MemoryFarCall,
                    4 => operand.IsRegister ? T.RegisterJump : T.MemoryNearJump,
                    5 => T.MemoryFarJump,
                    6 => operand.IsRegister ? T.RegisterPush : T.MemoryPush,
                    _ => 0
                };
                if (operation <= 1)
                    WriteOperand(operand, Increment(value, operation == 1, word), word);
                else if (!word || operation == 7)
                    RaiseIf(Const(1), C.InvalidOpcodeVector, false, cycles);
                else if (operation == 2)
                {
                    Push(Load(N.Word.Ip));
                    TransferControl(value);
                }
                else if (operation is 3 or 5)
                {
                    if (operand.IsRegister)
                    {
                        RaiseIf(Const(1), C.InvalidOpcodeVector, false, T.ExceptionDecode);
                        return T.ExceptionDecode;
                    }
                    J.Value segment = ReadOperandWord(operand, C.StackWordBytes);
                    if (operation == 3)
                    {
                        Push(Segment(C.Cs));
                        Push(Load(N.Word.Ip));
                    }
                    TransferControl(value, segment);
                }
                else if (operation == 4) TransferControl(value);
                else if (operation == 6)
                {
                    if (operand.IsRegister) PushRegister(operand.Index);
                    else Push(value);
                }
                return cycles;
            }
        }
    }
}
