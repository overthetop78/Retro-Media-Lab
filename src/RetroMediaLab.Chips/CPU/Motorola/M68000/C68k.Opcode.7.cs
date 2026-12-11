namespace RetroMediaLab.Chips.CPU.Motorola.M68000;

internal sealed partial class C68k
{
    // MOVEQ
    private static OpcodeExit Op7000(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                res = (uint)(int)(sbyte)opcode;
                cpu._carry = cpu._overflow = 0;
                cpu._negative = cpu._notZero = res;
                cpu._data[(opcode >> 9) & 7] = res;
            }
            return Ret(ref cycles, 4) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }
}
