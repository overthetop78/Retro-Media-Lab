using N = RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction.Z80InstructionJitConstants;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;

namespace RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction;

public sealed partial class CpuZ80<TBus> where TBus : class, ICpuZ80Bus
{
    private sealed unsafe partial class PortableFrontend
    {
        private sealed partial class InstructionEmitter
        {
            private bool EmitIndexed(byte opcode, N.Word index)
            {
                if (opcode is 0x09 or 0x19 or 0x29 or 0x39)
                {
                    int source = opcode >> 4 & 3;
                    AddPair(index, source == 2 ? index : Pair(source));
                    return true;
                }
                if (opcode is >= 0x40 and <= 0x7f && opcode != 0x76)
                {
                    int destination = opcode >> 3 & 7;
                    int source = opcode & 7;
                    if (source == 6 || destination == 6)
                    {
                        IndexedAddress(index);
                        if (source == 6) Register(destination, Read(Load(N.Word.EffectiveAddress)));
                        else Write(Load(N.Word.EffectiveAddress), Register(source));
                    }
                    else Register(destination, Register(source, index), index);
                    return true;
                }
                if (opcode is >= 0x80 and <= 0xbf)
                {
                    int source = opcode & 7;
                    if (source == 6)
                    {
                        IndexedAddress(index);
                        Alu(opcode >> 3 & 7, Read(Load(N.Word.EffectiveAddress)));
                    }
                    else Alu(opcode >> 3 & 7, Register(source, index));
                    return true;
                }
                switch (opcode)
                {
                    case 0x21: PairWord(index, ArgumentWord()); break;
                    case 0x22:
                        Store(N.Word.EffectiveAddress, ArgumentWord());
                        WritePair(Load(N.Word.EffectiveAddress), index);
                        PairWord(N.Word.Wz, Add(Load(N.Word.EffectiveAddress), Const(1)));
                        break;
                    case 0x23: PairWord(index, Add(PairWord(index), Const(1))); break;
                    case 0x24: High(index, Apply(PortableArithmetic.Increment(_b, High(index), F(), false))); break;
                    case 0x25: High(index, Apply(PortableArithmetic.Increment(_b, High(index), F(), true))); break;
                    case 0x26: High(index, Argument()); break;
                    case 0x2a:
                        Store(N.Word.EffectiveAddress, ArgumentWord());
                        ReadPair(Load(N.Word.EffectiveAddress), index);
                        PairWord(N.Word.Wz, Add(Load(N.Word.EffectiveAddress), Const(1)));
                        break;
                    case 0x2b: PairWord(index, Sub(PairWord(index), Const(1))); break;
                    case 0x2c: Low(index, Apply(PortableArithmetic.Increment(_b, Low(index), F(), false))); break;
                    case 0x2d: Low(index, Apply(PortableArithmetic.Increment(_b, Low(index), F(), true))); break;
                    case 0x2e: Low(index, Argument()); break;
                    case 0x34:
                    case 0x35:
                    {
                        IndexedAddress(index);
                        J.Value address = Load(N.Word.EffectiveAddress);
                        J.Value value = Read(address);
                        Write(address, Apply(PortableArithmetic.Increment(_b, value, F(), opcode == 0x35)));
                        break;
                    }
                    case 0x36:
                        IndexedAddress(index);
                        Write(Load(N.Word.EffectiveAddress), Argument());
                        break;
                    case 0xcb:
                        IndexedAddress(index);
                        Store(N.Word.Continuation, Const((uint)N.Stage.IndexedBits));
                        return false;
                    case 0xdd: Acquire(N.Page.Ix, false); return false;
                    case 0xe1: Pop(index); break;
                    case 0xe3: ExchangeStack(index); break;
                    case 0xe5: Push(index); break;
                    case 0xe9: PairWord(N.Word.Pc, PairWord(index)); break;
                    case 0xf9: PairWord(N.Word.Sp, PairWord(index)); break;
                    case 0xfd: Acquire(N.Page.Iy, false); return false;
                    default: return EmitBase(opcode);
                }
                return true;
            }
        }
    }
}
