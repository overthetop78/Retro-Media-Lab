using RetroMediaLab.Chips.Common.Memory;
using RetroMediaLab.Chips.Common.Registers;
using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Controllers.Sega.MCE;
public sealed partial class MceGraphics
{
    public void Update(int cycles) => gfx_update(cycles);
    private void gfx_update(int cycles)
    {
        unchecked
        {
            if (((unchecked((int)(scd_regs[(int)((2 >> 1))].Low)) & 5) != 1))
            {
                cycles -= unchecked((int)(gfx.cycles));
                if ((cycles > 0))
                {
                    uint lines = (((unchecked((uint)(cycles)) + gfx.cyclesPerLine) - unchecked((uint)(1))) / gfx.cyclesPerLine);
                    if ((lines < unchecked((uint)(scd_regs[(int)((100 >> 1))].Low))))
                    {
                        scd_regs[(int)((100 >> 1))].Low -= unchecked((byte)(lines));
                        gfx.cycles += (lines * gfx.cyclesPerLine);
                    }
                    else
                    {
                        lines = unchecked((uint)(scd_regs[(int)((100 >> 1))].Low));
                        scd_regs[(int)((100 >> 1))].Low = unchecked((byte)(0));
                        gfx.cycles += (lines * gfx.cyclesPerLine);
                        scd_regs[(int)((88 >> 1))].High = unchecked((byte)(0));
                        if (((sub_stopped & unchecked((uint)((1 << 8)))) != 0))
                        {
                            if ((unchecked((uint)(sub_cycles)) < gfx.cycles))
                            {
                                sub_cycles = unchecked((int)(gfx.cycles));
                            }

                            sub_stopped = unchecked((uint)(0));
                        }

                        if (((unchecked((int)(scd_regs[(int)((50 >> 1))].Low)) & 2) != 0))
                        {
                            pending |= unchecked((byte)((1 << 1)));
                            s68k_update_irq(unchecked((uint)(((unchecked((int)(pending)) & unchecked((int)(scd_regs[(int)((50 >> 1))].Low))) >> 1))));
                        }
                    }

                    while (((lines--) != 0))
                    {
                        gfx_render(gfx.bufferStart, unchecked((uint)((unchecked((int)(scd_regs[(int)((98 >> 1))].Word)) & 511))));
                        gfx.bufferStart += unchecked((uint)(8));
                    }
                }
            }
            else
            {
                gfx.cycles = unchecked((uint)(cycles));
            }
        }
    }
}
