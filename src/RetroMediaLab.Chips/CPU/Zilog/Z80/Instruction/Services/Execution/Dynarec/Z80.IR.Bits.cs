using N = RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction.Z80InstructionJitConstants;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;

namespace RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction;

public sealed partial class CpuZ80<TBus> where TBus : class, ICpuZ80Bus
{
    private sealed unsafe partial class PortableFrontend
    {
        private sealed partial class InstructionEmitter
        {
            private void EmitBits(byte opcode, bool indexed)
            {
                int group = opcode >> N.GroupFieldShift;
                int operation = opcode >> N.RegisterFieldShift & N.RegisterMask;
                int register = opcode & N.RegisterMask;
                bool memory = indexed || register == 6;
                J.Value address = memory
                    ? indexed ? Load(N.Word.EffectiveAddress) : PairWord(N.Word.Hl)
                    : Const(0);
                J.Value value = memory ? Read(address) : Register(register);
                if (group == 1)
                {
                    J.Value undocumented = indexed ? Shr(Load(N.Word.EffectiveAddress), N.ByteBits)
                        : memory ? High(N.Word.Wz) : value;
                    F(PortableArithmetic.Bit(_b, operation, value, F(), undocumented));
                    return;
                }
                J.Value result = group switch
                {
                    0 => Apply(PortableArithmetic.Rotate(_b, operation, value, F())),
                    2 => And(value, ~(1u << operation)),
                    3 => Or(value, Const(1u << operation)),
                    _ => throw new InvalidOperationException(N.StateError)
                };
                if (indexed)
                {
                    if (register == 6) Write(address, result);
                    else
                    {
                        Register(register, result);
                        Write(Load(N.Word.EffectiveAddress), Register(register));
                    }
                }
                else if (memory) Write(address, result);
                else Register(register, result);
            }
        }
    }
}
