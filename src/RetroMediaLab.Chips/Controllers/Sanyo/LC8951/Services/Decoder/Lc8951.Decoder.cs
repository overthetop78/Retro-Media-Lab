using RetroMediaLab.Chips.Common.Memory;
using RetroMediaLab.Chips.Common.Registers;
using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Controllers.Sanyo.LC8951;
public sealed partial class Lc8951
{
    private void cdd_read_data(ArrayPointer<byte> destination, ArrayPointer<byte> subheader) => _bus.ReadCdData(destination.Bytes(2328), subheader.IsNull ? [] : subheader.Bytes(4));
    private void cdc_decoder_update(uint header)
    {
        unchecked
        {
            if (((unchecked((int)(cdc.ctrl[(int)(0)])) & 128) != 0))
            {
                new ArrayPointer<byte>(cdc.head, (int)(0) * 4).Cast<uint>()[0] = header;
                cdc.stat[(int)(3)] = unchecked((byte)(0));
                cdc.ifstat &= unchecked((byte)((~32)));
                cdc.cycles[(int)(1)] = (sub_cycles + 267000);
                if (((unchecked((int)(cdc.ifctrl)) & 32) != 0))
                {
                    if (((!((unchecked((int)(cdc.irq)) & 64) != 0)) && ((unchecked((int)(scd_regs[(int)((50 >> 1))].Low)) & 32) != 0)))
                    {
                        pending |= unchecked((byte)((1 << 5)));
                        s68k_update_irq(unchecked((uint)(((unchecked((int)(pending)) & unchecked((int)(scd_regs[(int)((50 >> 1))].Low))) >> 1))));
                    }

                    cdc.irq |= unchecked((byte)(32));
                }

                if (((unchecked((int)(cdc.ctrl[(int)(0)])) & 4) != 0))
                {
                    int offset = default;
                    cdc.pt.Word += unchecked((ushort)(2352));
                    cdc.wa.Word += unchecked((ushort)(2352));
                    offset = (unchecked((int)(cdc.pt.Word)) & 16383);
                    (new ArrayPointer<byte>(cdc.ram) + offset).Cast<uint>()[0] = header;
                    offset += 4;
                    if ((unchecked((int)(new ArrayPointer<byte>(cdc.head, (int)(0) * 4)[(int)(3)])) == 1))
                    {
                        cdd_read_data((new ArrayPointer<byte>(cdc.ram) + offset), default(ArrayPointer<byte>));
                        offset += 2048;
                    }
                    else
                    {
                        if (((unchecked((int)(cdc.ctrl[(int)(1)])) & 8) != 0))
                        {
                            cdd_read_data(((new ArrayPointer<byte>(cdc.ram) + offset) + 8), new ArrayPointer<byte>(cdc.head, (int)(1) * 4));
                            (new ArrayPointer<byte>(cdc.ram) + offset).Cast<uint>()[0] = new ArrayPointer<byte>(cdc.head, (int)(1) * 4).Cast<uint>()[0];
                            ((new ArrayPointer<byte>(cdc.ram) + offset) + 4).Cast<uint>()[0] = new ArrayPointer<byte>(cdc.head, (int)(1) * 4).Cast<uint>()[0];
                            offset += 2336;
                        }
                        else
                        {
                            cdd_read_data((new ArrayPointer<byte>(cdc.ram) + offset), new ArrayPointer<byte>(cdc.head, (int)(1) * 4));
                            offset += 2328;
                        }

                        if (((unchecked((int)(cdc.ctrl[(int)(0)])) & 16) != 0))
                        {
                            cdc.stat[(int)(2)] = unchecked((byte)(((unchecked((int)(cdc.ctrl[(int)(1)])) & 8) | ((unchecked((int)(new ArrayPointer<byte>(cdc.head, (int)(1) * 4)[(int)(2)])) & 32) >> 3))));
                        }
                    }

                    if ((offset > 16384))
                    {
                        CopyMemory(new ArrayPointer<byte>(cdc.ram), (new ArrayPointer<byte>(cdc.ram) + 16384), (offset - 16384));
                    }
                }
            }
        }
    }
}
