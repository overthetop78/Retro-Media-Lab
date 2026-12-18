using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using C = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000IrConstants;
using N = RetroMediaLab.Chips.CPU.Motorola.M68000.C68kJitConstants;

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
                case N.MovepReadWordTag: write = false; bits = C.WordBits; break;
                case N.MovepReadLongTag: write = false; bits = C.LongBits; break;
                case N.MovepWriteWordTag: write = true; bits = C.WordBits; break;
                case N.MovepWriteLongTag: write = true; bits = C.LongBits; break;
                default: return false;
            }
            // Writes capture DX before the displacement word is fetched.
            J.Value source = write ? ReadRegister(address: false, RegisterX) : J.Value.None;
            OperandLocation memory = ResolveOperand(5, SourceRegister, bits);
            J.Value address = memory.Address;
            PreIo();
            if (write)
            {
                for (int octet = 0; octet < bits / C.ByteBits; octet++)
                {
                    uint shift = (uint)(bits - (octet + 1) * C.ByteBits);
                    // The original delegates receive the full shifted uint, not a byte cast.
                    WriteMemory(Add(address, U((uint)(octet * N.MovepByteStride))),
                        Shr(source, shift), C.ByteBits);
                }
            }
            else
            {
                J.Value result = U(0);
                for (int octet = 0; octet < bits / C.ByteBits; octet++)
                {
                    J.Value value = ReadMemory(Add(address, U((uint)(octet * N.MovepByteStride))), C.ByteBits);
                    result = Or(result, Shl(value, (uint)(bits - (octet + 1) * C.ByteBits)));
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
