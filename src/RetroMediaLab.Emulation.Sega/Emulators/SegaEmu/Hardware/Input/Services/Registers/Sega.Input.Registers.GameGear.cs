using RetroMediaLab.Chips.Common.Memory;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;
internal sealed partial class SegaInput
{
    public void io_gg_write(uint offset, uint data)
    {
        unchecked
        {
            switch (offset) {
            case 1:
            io_reg[(int)(1)] = unchecked((byte)(data));
            return;
            case 2:
            io_reg[(int)(2)] = unchecked((byte)(data));
            return;
            case 3:
            io_reg[(int)(3)] = unchecked((byte)(data));
            return;
            case 5:
            io_reg[(int)(5)] = unchecked((byte)((data & unchecked((uint)(248)))));
            return;
            case 6:
            io_reg[(int)(6)] = unchecked((byte)(data));
            _bus.SetPsgPanning(z80Cycles, data);
            return;
            default:
            return;
            }
        }
    }
    public uint io_gg_read(uint offset)
    {
        unchecked
        {
            switch (offset) {
            case 0:
            return unchecked((uint)((unchecked((int)(io_reg[(int)(0)])) & (~(unchecked((int)(input.pad[(int)(0)])) & 128)))));
            case 1:
            return unchecked((uint)(((unchecked((int)(io_reg[(int)(1)])) & (~(unchecked((int)(io_reg[(int)(2)])) & 127))) | (unchecked((int)(io_reg[(int)(2)])) & 127))));
            case 2:
            return unchecked((uint)(io_reg[(int)(2)]));
            case 3:
            return unchecked((uint)(io_reg[(int)(3)]));
            case 4:
            return unchecked((uint)(io_reg[(int)(4)]));
            case 5:
            return unchecked((uint)(io_reg[(int)(5)]));
            default:
            return unchecked((uint)(255));
            }
        }
    }
}
