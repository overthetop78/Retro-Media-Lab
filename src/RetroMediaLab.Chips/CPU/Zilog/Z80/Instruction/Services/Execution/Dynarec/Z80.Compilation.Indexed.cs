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
            private bool EmitIndexed(byte opcode, Z80InstructionCompilationConstants.Word index)
            {
                ref readonly var decoded = ref Z80DecodeTable.Decode(opcode);
                if (opcode is 0x09 or 0x19 or 0x29 or 0x39)
                {
                    int source = decoded.Pair;
                    AddPair(index, source == 2 ? index : Pair(source));
                    return true;
                }
                if (opcode is >= 0x40 and <= 0x7f && opcode != 0x76)
                {
                    int destination = decoded.Register;
                    int source = decoded.Source;
                    if (source == 6 || destination == 6)
                    {
                        IndexedAddress(index);
                        if (source == 6) Register(destination, Read(Load(Z80InstructionCompilationConstants.Word.EffectiveAddress)));
                        else Write(Load(Z80InstructionCompilationConstants.Word.EffectiveAddress), Register(source));
                    }
                    else Register(destination, Register(source, index), index);
                    return true;
                }
                if (opcode is >= 0x80 and <= 0xbf)
                {
                    int source = decoded.Source;
                    if (source == 6)
                    {
                        IndexedAddress(index);
                        Alu(decoded.Register, Read(Load(Z80InstructionCompilationConstants.Word.EffectiveAddress)));
                    }
                    else Alu(decoded.Register, Register(source, index));
                    return true;
                }
                switch (opcode)
                {
                    case 0x21: PairWord(index, ArgumentWord()); break;
                    case 0x22:
                        Store(Z80InstructionCompilationConstants.Word.EffectiveAddress, ArgumentWord());
                        WritePair(Load(Z80InstructionCompilationConstants.Word.EffectiveAddress), index);
                        PairWord(Z80InstructionCompilationConstants.Word.Wz, Add(Load(Z80InstructionCompilationConstants.Word.EffectiveAddress), Const(1)));
                        break;
                    case 0x23: PairWord(index, Add(PairWord(index), Const(1))); break;
                    case 0x24: High(index, Apply(Z80CompilationArithmetic.Increment(_b, FlagsAccess, High(index), F(), false))); break;
                    case 0x25: High(index, Apply(Z80CompilationArithmetic.Increment(_b, FlagsAccess, High(index), F(), true))); break;
                    case 0x26: High(index, Argument()); break;
                    case 0x2a:
                        Store(Z80InstructionCompilationConstants.Word.EffectiveAddress, ArgumentWord());
                        ReadPair(Load(Z80InstructionCompilationConstants.Word.EffectiveAddress), index);
                        PairWord(Z80InstructionCompilationConstants.Word.Wz, Add(Load(Z80InstructionCompilationConstants.Word.EffectiveAddress), Const(1)));
                        break;
                    case 0x2b: PairWord(index, Sub(PairWord(index), Const(1))); break;
                    case 0x2c: Low(index, Apply(Z80CompilationArithmetic.Increment(_b, FlagsAccess, Low(index), F(), false))); break;
                    case 0x2d: Low(index, Apply(Z80CompilationArithmetic.Increment(_b, FlagsAccess, Low(index), F(), true))); break;
                    case 0x2e: Low(index, Argument()); break;
                    case 0x34:
                    case 0x35:
                    {
                        IndexedAddress(index);
                        Dynarec.Value address = Load(Z80InstructionCompilationConstants.Word.EffectiveAddress);
                        Dynarec.Value value = Read(address);
                        Write(address, Apply(Z80CompilationArithmetic.Increment(_b, FlagsAccess, value, F(), opcode == 0x35)));
                        break;
                    }
                    case 0x36:
                        IndexedAddress(index);
                        Write(Load(Z80InstructionCompilationConstants.Word.EffectiveAddress), Argument());
                        break;
                    case 0xcb:
                        IndexedAddress(index);
                        Store(Z80InstructionCompilationConstants.Word.Continuation, Const((uint)Z80InstructionCompilationConstants.Stage.IndexedBits));
                        if (_instructionBlock) _captureIndexedBits = true;
                        return false;
                    case 0xdd: Acquire(Z80InstructionCompilationConstants.Page.Ix, false); return false;
                    case 0xe1: Pop(index); break;
                    case 0xe3: ExchangeStack(index); break;
                    case 0xe5: Push(index); break;
                    case 0xe9: PairWord(Z80InstructionCompilationConstants.Word.Pc, PairWord(index)); break;
                    case 0xf9: PairWord(Z80InstructionCompilationConstants.Word.Sp, PairWord(index)); break;
                    case 0xfd: Acquire(Z80InstructionCompilationConstants.Page.Iy, false); return false;
                    default: return EmitBase(opcode);
                }
                return true;
            }
        }
    }
}
