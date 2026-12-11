using RetroMediaLab.Chips.Common.Memory;
using RetroMediaLab.Chips.Common.Registers;
using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Controllers.Sega.MCE;
public sealed partial class MceGraphics
{
    public uint ReadCell0Byte(uint address) => cell_ram_0_read8(address);
    public uint ReadCell0Word(uint address) => cell_ram_0_read16(address);
    public uint ReadCell1Byte(uint address) => cell_ram_1_read8(address);
    public uint ReadCell1Word(uint address) => cell_ram_1_read16(address);
    private uint cell_ram_0_read16(uint address)
    {
        unchecked
        {
            address = (unchecked((uint)(gfx.lut_offset[(int)(((address >> 2) & unchecked((uint)(32767))))])) | (address & unchecked((uint)(65538))));
            return unchecked((uint)((word_ram[(int)(0)] + unchecked((int)(address))).Cast<ushort>()[0]));
        }
    }

    private uint cell_ram_1_read16(uint address)
    {
        unchecked
        {
            address = (unchecked((uint)(gfx.lut_offset[(int)(((address >> 2) & unchecked((uint)(32767))))])) | (address & unchecked((uint)(65538))));
            return unchecked((uint)((word_ram[(int)(1)] + unchecked((int)(address))).Cast<ushort>()[0]));
        }
    }

    private uint cell_ram_0_read8(uint address)
    {
        unchecked
        {
            address = (unchecked((uint)(gfx.lut_offset[(int)(((address >> 2) & unchecked((uint)(32767))))])) | (address & unchecked((uint)(65539))));
            return unchecked((uint)(word_ram[(int)(0)][(int)((address ^ unchecked((uint)(1))))]));
        }
    }

    private uint cell_ram_1_read8(uint address)
    {
        unchecked
        {
            address = (unchecked((uint)(gfx.lut_offset[(int)(((address >> 2) & unchecked((uint)(32767))))])) | (address & unchecked((uint)(65539))));
            return unchecked((uint)(word_ram[(int)(1)][(int)((address ^ unchecked((uint)(1))))]));
        }
    }
}
