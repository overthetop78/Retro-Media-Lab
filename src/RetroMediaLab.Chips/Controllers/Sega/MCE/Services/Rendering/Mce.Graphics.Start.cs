using RetroMediaLab.Chips.Common.Memory;
using RetroMediaLab.Chips.Common.Registers;
using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Controllers.Sega.MCE;
public sealed partial class MceGraphics
{
    public void Start(uint address, int cycles) => gfx_start(address, cycles);
    private void gfx_start(uint @base, int cycles)
    {
        unchecked
        {
            uint mask = default;
            gfx.tracePtr = (new ArrayPointer<byte>(word_ram_2M) + unchecked((int)(((@base << 2) & unchecked((uint)(262136)))))).Cast<ushort>();
            switch (((unchecked((int)(scd_regs[(int)((88 >> 1))].Low)) >> 1) & 3))
            {
                case 0:
                    gfx.dotMask = unchecked((uint)(524287));
                    gfx.stampShift = unchecked((byte)((11 + 4)));
                    gfx.mapShift = unchecked((byte)(4));
                    mask = unchecked((uint)(261632));
                    break;
                case 1:
                    gfx.dotMask = unchecked((uint)(524287));
                    gfx.stampShift = unchecked((byte)((11 + 5)));
                    gfx.mapShift = unchecked((byte)(3));
                    mask = unchecked((uint)(262016));
                    break;
                case 2:
                    gfx.dotMask = unchecked((uint)(8388607));
                    gfx.stampShift = unchecked((byte)((11 + 4)));
                    gfx.mapShift = unchecked((byte)(8));
                    mask = unchecked((uint)(131072));
                    break;
                case 3:
                    gfx.dotMask = unchecked((uint)(8388607));
                    gfx.stampShift = unchecked((byte)((11 + 5)));
                    gfx.mapShift = unchecked((byte)(7));
                    mask = unchecked((uint)(229376));
                    break;
            }

            gfx.mapPtr = (new ArrayPointer<byte>(word_ram_2M) + unchecked((int)((unchecked((uint)((unchecked((int)(scd_regs[(int)((90 >> 1))].Word)) << 2))) & mask)))).Cast<ushort>();
            gfx.bufferOffset = unchecked((ushort)(((((unchecked((int)(scd_regs[(int)((92 >> 1))].Low)) & 31) + 1) << 6) - 7)));
            gfx.bufferStart = unchecked((uint)(((unchecked((int)(scd_regs[(int)((94 >> 1))].Word)) << 3) & 524224)));
            gfx.bufferStart += unchecked((uint)((unchecked((int)(scd_regs[(int)((96 >> 1))].Low)) & 63)));
            gfx.cycles = unchecked((uint)(cycles));
            gfx.cyclesPerLine = unchecked((uint)(((4 * 3) * ((4 + (2 * (unchecked((int)(scd_regs[(int)((98 >> 1))].Word)) & 511))) + ((((unchecked((int)(scd_regs[(int)((98 >> 1))].Word)) & 511) + (unchecked((int)(scd_regs[(int)((96 >> 1))].Low)) & 3)) + 3) >> 2)))));
            scd_regs[(int)((88 >> 1))].High = unchecked((byte)(128));
        }
    }
}
