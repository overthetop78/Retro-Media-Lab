using RetroMediaLab.Chips.Common.Memory;
using RetroMediaLab.Chips.Common.Registers;
using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Controllers.Sega.MCE;
public sealed partial class MceGraphics
{
    public void WriteDot0Byte(uint address, uint data) => dot_ram_0_write8(address, data);
    public void WriteDot0Word(uint address, uint data) => dot_ram_0_write16(address, data);
    public void WriteDot1Byte(uint address, uint data) => dot_ram_1_write8(address, data);
    public void WriteDot1Word(uint address, uint data) => dot_ram_1_write16(address, data);
    private void dot_ram_0_write16(uint address, uint data)
    {
        unchecked
        {
            byte prev = default;
            address = ((address >> 1) & unchecked((uint)(131071)));
            prev = word_ram[(int)(0)][(int)((address ^ unchecked((uint)(1))))];
            data = ((data & unchecked((uint)(15))) | ((data >> 4) & unchecked((uint)(240))));
            data = unchecked((uint)(gfx.lut_prio[(int)((unchecked((uint)(((((unchecked((int)(scd_regs[(int)((2 >> 1))].Word)) >> 3) & 3) * 65536) + (unchecked((int)(prev)) * 256)))) + data))]));
            word_ram[(int)(0)][(int)((address ^ unchecked((uint)(1))))] = unchecked((byte)((data & unchecked((uint)(255)))));
        }
    }

    private void dot_ram_1_write16(uint address, uint data)
    {
        unchecked
        {
            byte prev = default;
            address = ((address >> 1) & unchecked((uint)(131071)));
            prev = word_ram[(int)(1)][(int)((address ^ unchecked((uint)(1))))];
            data = ((data & unchecked((uint)(15))) | ((data >> 4) & unchecked((uint)(240))));
            data = unchecked((uint)(gfx.lut_prio[(int)((unchecked((uint)(((((unchecked((int)(scd_regs[(int)((2 >> 1))].Word)) >> 3) & 3) * 65536) + (unchecked((int)(prev)) * 256)))) + data))]));
            word_ram[(int)(1)][(int)((address ^ unchecked((uint)(1))))] = unchecked((byte)((data & unchecked((uint)(255)))));
        }
    }

    private void dot_ram_0_write8(uint address, uint data)
    {
        unchecked
        {
            byte prev = word_ram[(int)(0)][(int)((((address >> 1) & unchecked((uint)(131071))) ^ unchecked((uint)(1))))];
            if (((address & unchecked((uint)(1))) != 0))
            {
                data = (unchecked((uint)((unchecked((int)(prev)) & 240))) | (data & unchecked((uint)(15))));
            }
            else
            {
                data = (unchecked((uint)((unchecked((int)(prev)) & 15))) | (data << 4));
            }

            data = unchecked((uint)(gfx.lut_prio[(int)((unchecked((uint)(((((unchecked((int)(scd_regs[(int)((2 >> 1))].Word)) >> 3) & 3) * 65536) + (unchecked((int)(prev)) * 256)))) + data))]));
            word_ram[(int)(0)][(int)((((address >> 1) & unchecked((uint)(131071))) ^ unchecked((uint)(1))))] = unchecked((byte)((data & unchecked((uint)(255)))));
        }
    }

    private void dot_ram_1_write8(uint address, uint data)
    {
        unchecked
        {
            byte prev = word_ram[(int)(1)][(int)((((address >> 1) & unchecked((uint)(131071))) ^ unchecked((uint)(1))))];
            if (((address & unchecked((uint)(1))) != 0))
            {
                data = (unchecked((uint)((unchecked((int)(prev)) & 240))) | (data & unchecked((uint)(15))));
            }
            else
            {
                data = (unchecked((uint)((unchecked((int)(prev)) & 15))) | (data << 4));
            }

            data = unchecked((uint)(gfx.lut_prio[(int)((unchecked((uint)(((((unchecked((int)(scd_regs[(int)((2 >> 1))].Word)) >> 3) & 3) * 65536) + (unchecked((int)(prev)) * 256)))) + data))]));
            word_ram[(int)(1)][(int)((((address >> 1) & unchecked((uint)(131071))) ^ unchecked((uint)(1))))] = unchecked((byte)((data & unchecked((uint)(255)))));
        }
    }
}
