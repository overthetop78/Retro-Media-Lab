using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using M68000Constants = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000CompilationConstants;
using C68kConstants = RetroMediaLab.Chips.CPU.Motorola.M68000.C68kCompilationConstants;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000;

internal sealed partial class C68k
{
    private sealed partial class PortableInstructionEmitter
    {
        private bool TryEmitMovep()
        {
            bool write;
            int bits;
            switch (_tag)
            {
                case C68kConstants.MovepReadWordTag: write = false; bits = M68000Constants.WordBits; break;
                case C68kConstants.MovepReadLongTag: write = false; bits = M68000Constants.LongBits; break;
                case C68kConstants.MovepWriteWordTag: write = true; bits = M68000Constants.WordBits; break;
                case C68kConstants.MovepWriteLongTag: write = true; bits = M68000Constants.LongBits; break;
                default: return false;
            }
            // Writes capture DX before the displacement word is fetched.
            Dynarec.Value source = write ? ReadRegister(address: false, RegisterX) : Dynarec.Value.None;
            OperandLocation memory = ResolveOperand(5, SourceRegister, bits);
            Dynarec.Value address = memory.Address;
            PreIo();
            if (write)
            {
                for (int octet = 0; octet < bits / M68000Constants.ByteBits; octet++)
                {
                    uint shift = (uint)(bits - (octet + 1) * M68000Constants.ByteBits);
                    // The original delegates receive the full shifted uint, not a byte cast.
                    WriteMemory(Add(address, U((uint)(octet * C68kConstants.MovepByteStride))),
                        Shr(source, shift), M68000Constants.ByteBits);
                }
            }
            else
            {
                Dynarec.Value result = U(0);
                for (int octet = 0; octet < bits / M68000Constants.ByteBits; octet++)
                {
                    Dynarec.Value value = ReadMemory(Add(address, U((uint)(octet * C68kConstants.MovepByteStride))), M68000Constants.ByteBits);
                    result = Or(result, Shl(value, (uint)(bits - (octet + 1) * M68000Constants.ByteBits)));
                }
                // The upper half is read after the two byte reads, as in Op0108.
                WriteRegisterSized(address: false, RegisterX, result, bits);
            }
            PostIo();
            Ret();
            return true;
        }
    }
}
