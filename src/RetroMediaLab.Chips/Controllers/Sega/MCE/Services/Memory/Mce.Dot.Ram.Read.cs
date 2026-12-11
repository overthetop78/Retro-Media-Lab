using RetroMediaLab.Chips.Common.Memory;
using RetroMediaLab.Chips.Common.Registers;
using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Controllers.Sega.MCE;
public sealed partial class MceGraphics
{
    public uint ReadDot0Byte(uint address) => dot_ram_0_read8(address);
    public uint ReadDot0Word(uint address) => dot_ram_0_read16(address);
    public uint ReadDot1Byte(uint address) => dot_ram_1_read8(address);
    public uint ReadDot1Word(uint address) => dot_ram_1_read16(address);
    private uint dot_ram_0_read16(uint address)
    {
        unchecked
        {
            byte data = word_ram[(int)(0)][(int)((((address >> 1) & unchecked((uint)(131071))) ^ unchecked((uint)(1))))];
            return unchecked((uint)(((unchecked((int)(data)) & 15) | ((unchecked((int)(data)) << 4) & 3840))));
        }
    }

    private uint dot_ram_1_read16(uint address)
    {
        unchecked
        {
            byte data = word_ram[(int)(1)][(int)((((address >> 1) & unchecked((uint)(131071))) ^ unchecked((uint)(1))))];
            return unchecked((uint)(((unchecked((int)(data)) & 15) | ((unchecked((int)(data)) << 4) & 3840))));
        }
    }

    private uint dot_ram_0_read8(uint address)
    {
        unchecked
        {
            byte data = word_ram[(int)(0)][(int)((((address >> 1) & unchecked((uint)(131071))) ^ unchecked((uint)(1))))];
            if (((address & unchecked((uint)(1))) != 0))
            {
                return unchecked((uint)((unchecked((int)(data)) & 15)));
            }

            return unchecked((uint)((unchecked((int)(data)) >> 4)));
        }
    }

    private uint dot_ram_1_read8(uint address)
    {
        unchecked
        {
            byte data = word_ram[(int)(1)][(int)((((address >> 1) & unchecked((uint)(131071))) ^ unchecked((uint)(1))))];
            if (((address & unchecked((uint)(1))) != 0))
            {
                return unchecked((uint)((unchecked((int)(data)) & 15)));
            }

            return unchecked((uint)((unchecked((int)(data)) >> 4)));
        }
    }
}
