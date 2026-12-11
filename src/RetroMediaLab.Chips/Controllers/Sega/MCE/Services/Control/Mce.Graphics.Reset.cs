using RetroMediaLab.Chips.Common.Memory;
using RetroMediaLab.Chips.Common.Registers;
using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Controllers.Sega.MCE;
public sealed partial class MceGraphics
{
    private void ClearState()
    {
        gfx.cycles = default;
        gfx.cyclesPerLine = default;
        gfx.dotMask = default;
        gfx.tracePtrOffset = 0;
        gfx.mapPtrOffset = 0;
        gfx.stampShift = default;
        gfx.mapShift = default;
        gfx.bufferOffset = default;
        gfx.bufferStart = default;
        gfx.lut_offset.AsSpan().Clear();
        gfx.lut_prio.AsSpan().Clear();
        gfx.lut_pixel.AsSpan().Clear();
        gfx.lut_cell.AsSpan().Clear();
    }

    public void Reset() => gfx_reset();
    private void gfx_reset()
    {
        unchecked
        {
            gfx.cycles = unchecked((uint)(0));
        }
    }
}
