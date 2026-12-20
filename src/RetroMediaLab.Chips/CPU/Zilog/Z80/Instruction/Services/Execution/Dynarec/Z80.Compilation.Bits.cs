using Z80DecodeTable = RetroMediaLab.Chips.CPU.Zilog.Z80.Common.Services.Z80DecodeTable;
using Z80CompilationArithmetic = RetroMediaLab.Chips.CPU.Zilog.Z80.Common.Services.Compilation.Z80CompilationArithmetic;
using Z80InstructionCompilationConstants = RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction.Z80InstructionCompilationConstants;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction;

public sealed partial class CpuZ80<TBus> where TBus : class, ICpuZ80Bus
{
    private sealed unsafe partial class PortableFrontend
    {
        private sealed partial class InstructionEmitter
        {
            private void EmitBits(byte opcode, bool indexed)
            {
                ref readonly var decoded = ref Z80DecodeTable.Decode(opcode);
                int group = decoded.Group;
                int operation = decoded.Register;
                int register = decoded.Source;
                bool memory = indexed || register == 6;
                Dynarec.Value address = memory
                    ? indexed ? Load(Z80InstructionCompilationConstants.Word.EffectiveAddress) : PairWord(Z80InstructionCompilationConstants.Word.Hl)
                    : Const(0);
                Dynarec.Value value = memory ? Read(address) : Register(register);
                if (group == 1)
                {
                    Dynarec.Value undocumented = indexed ? Shr(Load(Z80InstructionCompilationConstants.Word.EffectiveAddress), Z80InstructionCompilationConstants.ByteBits)
                        : memory ? High(Z80InstructionCompilationConstants.Word.Wz) : value;
                    F(Z80CompilationArithmetic.Bit(_b, operation, value, F(), undocumented));
                    return;
                }
                Dynarec.Value result = group switch
                {
                    0 => Apply(Z80CompilationArithmetic.Rotate(_b, FlagsAccess, operation, value, F())),
                    2 => And(value, ~(1u << operation)),
                    3 => Or(value, Const(1u << operation)),
                    _ => throw new InvalidOperationException(Z80InstructionCompilationConstants.StateError)
                };
                if (indexed)
                {
                    if (register == 6) Write(address, result);
                    else
                    {
                        Register(register, result);
                        Write(Load(Z80InstructionCompilationConstants.Word.EffectiveAddress), Register(register));
                    }
                }
                else if (memory) Write(address, result);
                else Register(register, result);
            }
        }
    }
}
