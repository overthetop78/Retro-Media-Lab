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
            private int ArithmeticInstruction(byte opcode, byte modrm, OperandRef operand)
            {
                int operation = opcode >> Cpu80186Constants.ModRmOperationShift;
                int form = opcode & Cpu80186Constants.RegisterMask;
                bool word = (form & 1) != 0;
                int register = modrm >> Cpu80186Constants.ModRmOperationShift & Cpu80186Constants.RegisterMask;
                Dynarec.Value left = ReadOperand(operand, word);
                Dynarec.Value right = ReadRegister(register, word);
                bool toRegister = (form & 2) != 0;
                Dynarec.Value result = toRegister ? Alu(operation, right, left, word) : Alu(operation, left, right, word);
                if (operation != 7)
                {
                    if (toRegister) WriteRegister(register, result, word);
                    else WriteOperand(operand, result, word);
                }
                return operand.IsRegister ? Cpu80186Timings.RegisterAlu : Cpu80186Timings.MemoryAlu;
            }

            private int ImmediateArithmetic(byte opcode, byte modrm, OperandRef operand)
            {
                bool word = (opcode & 1) != 0;
                int operation = modrm >> Cpu80186Constants.ModRmOperationShift & Cpu80186Constants.RegisterMask;
                Dynarec.Value immediate = opcode == 0x83 ? Word(SignedByte(Fetch())) : word ? FetchWord() : Fetch();
                Dynarec.Value result = Alu(operation, ReadOperand(operand, word), immediate, word);
                if (operation != 7) WriteOperand(operand, result, word);
                return operand.IsRegister ? Cpu80186Timings.ImmediateAlu : operation == 7 ? Cpu80186Timings.MemoryAlu : Cpu80186Timings.ImmediateMemoryAlu;
            }

            private int UnaryGroup(byte opcode, byte modrm, OperandRef operand)
            {
                bool word = (opcode & 1) != 0;
                Dynarec.Value value = ReadOperand(operand, word);
                int operation = modrm >> Cpu80186Constants.ModRmOperationShift & Cpu80186Constants.RegisterMask;
                if (operation <= 1) Alu(4, value, word ? FetchWord() : Fetch(), word);
                else if (operation == 2) WriteOperand(operand, Unary(Dynarec.IrOp.Not, value, Dynarec.DataType.I32), word);
                else if (operation == 3) WriteOperand(operand, Alu(5, Const(0), value, word), word);
                else return MultiplyDivide(operation, value, word, operand.IsRegister);
                return operand.IsRegister ? operation <= 1 ? Cpu80186Timings.ImmediateAlu : Cpu80186Timings.RegisterUnary : Cpu80186Timings.MemoryUnary;
            }

            private int GroupFive(byte opcode, byte modrm, OperandRef operand)
            {
                bool word = opcode == 0xff;
                int operation = modrm >> Cpu80186Constants.ModRmOperationShift & Cpu80186Constants.RegisterMask;
                Dynarec.Value value = ReadOperand(operand, word);
                int cycles = operation switch
                {
                    0 or 1 => operand.IsRegister ? Cpu80186Timings.RegisterAlu : Cpu80186Timings.MemoryIncrement,
                    2 => operand.IsRegister ? Cpu80186Timings.RegisterCall : Cpu80186Timings.MemoryNearCall,
                    3 => Cpu80186Timings.MemoryFarCall,
                    4 => operand.IsRegister ? Cpu80186Timings.RegisterJump : Cpu80186Timings.MemoryNearJump,
                    5 => Cpu80186Timings.MemoryFarJump,
                    6 => operand.IsRegister ? Cpu80186Timings.RegisterPush : Cpu80186Timings.MemoryPush,
                    _ => 0
                };
                if (operation <= 1)
                    WriteOperand(operand, Increment(value, operation == 1, word), word);
                else if (!word || operation == 7)
                    RaiseIf(Const(1), Cpu80186Constants.InvalidOpcodeVector, false, cycles);
                else if (operation == 2)
                {
                    Push(Load(Cpu80186CompilationConstants.Word.Ip));
                    TransferControl(value);
                }
                else if (operation is 3 or 5)
                {
                    if (operand.IsRegister)
                    {
                        RaiseIf(Const(1), Cpu80186Constants.InvalidOpcodeVector, false, Cpu80186Timings.ExceptionDecode);
                        return Cpu80186Timings.ExceptionDecode;
                    }
                    Dynarec.Value segment = ReadOperandWord(operand, Cpu80186Constants.StackWordBytes);
                    if (operation == 3)
                    {
                        Push(Segment(Cpu80186Constants.Cs));
                        Push(Load(Cpu80186CompilationConstants.Word.Ip));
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
