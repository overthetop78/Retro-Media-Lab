using RetroMediaLab.Chips.Audio.Common.Resampling;
using RetroMediaLab.Chips.Common.Memory;
using RetroMediaLab.Chips.Common.Registers;
using System.Buffers.Binary;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaCd.Hardware.CD;
public sealed partial class Cdd : IDisposable
{
    private void cdd_update()
    {
        unchecked
        {
            if ((cdd.latency > unchecked((uint)(0))))
            {
                cdd.latency--;
                cdc_decoder_update(unchecked((uint)(0)));
            }
            else
            {
                if ((unchecked((int)(cdd.status)) == 1))
                {
                    if ((cdd.index >= cdd.toc.last))
                    {
                        cdd.status = unchecked((byte)(12));
                        return;
                    }

                    if (has_subcode)
                    {
                        cdd_read_subcode();
                    }

                    if ((cdd.toc.tracks[(int)(cdd.index)].type != 0))
                    {
                        Span<byte> header = stackalloc byte[(int)(4)];
                        uint msf = unchecked((uint)((cdd.lba + 150)));
                        header[(int)(0)] = lut_BCD_8[(int)(((msf / unchecked((uint)(75))) / unchecked((uint)(60))))];
                        header[(int)(1)] = lut_BCD_8[(int)(((msf / unchecked((uint)(75))) % unchecked((uint)(60))))];
                        header[(int)(2)] = lut_BCD_8[(int)((msf % unchecked((uint)(75))))];
                        header[(int)(3)] = unchecked((byte)(cdd.toc.tracks[(int)(cdd.index)].type));
                        cdc_decoder_update(new ArrayPointer<byte>(header).Cast<uint>()[0]);
                    }
                    else
                    {
                        if ((cdd.lba >= cdd.toc.tracks[(int)(cdd.index)].start))
                        {
                            scd_regs[(int)((54 >> 1))].High = unchecked((byte)(0));
                        }

                        cdc_decoder_update(unchecked((uint)(0)));
                    }

                    cdd.lba++;
                    if ((cdd.lba >= cdd.toc.tracks[(int)(cdd.index)].end))
                    {
                        cdd_seek_audio((cdd.index + 1), cdd.toc.tracks[(int)((cdd.index + 1))].start);
                        cdd.index++;
                        scd_regs[(int)((54 >> 1))].High = unchecked((byte)(1));
                    }
                }
                else
                {
                    cdc_decoder_update(unchecked((uint)(0)));
                    if ((unchecked((int)(cdd.status)) == 3))
                    {
                        int index = cdd.index;
                        cdd.lba += cdd.scanOffset;
                        if ((cdd.lba >= cdd.toc.tracks[(int)(index)].end))
                        {
                            index++;
                            if ((index < cdd.toc.last))
                            {
                                cdd.lba = cdd.toc.tracks[(int)(index)].start;
                            }
                            else
                            {
                                cdd.lba = cdd.toc.end;
                                cdd.index = cdd.toc.last;
                                cdd.status = unchecked((byte)(12));
                                scd_regs[(int)((54 >> 1))].High = unchecked((byte)(1));
                                return;
                            }
                        }
                        else if ((cdd.lba < cdd.toc.tracks[(int)(index)].start))
                        {
                            if ((index > 0))
                            {
                                index--;
                                cdd.lba = cdd.toc.tracks[(int)(index)].end;
                            }
                            else
                            {
                                cdd.lba = 0;
                            }
                        }

                        if (has_subcode)
                        {
                            SeekSubcode((cdd.lba * 96));
                        }

                        if ((cdd.toc.tracks[(int)(index)].type == 0))
                        {
                            cdd_seek_audio(index, cdd.lba);
                            scd_regs[(int)((54 >> 1))].High = unchecked((byte)(0));
                        }
                        else
                        {
                            scd_regs[(int)((54 >> 1))].High = unchecked((byte)(1));
                        }

                        cdd.index = index;
                    }
                }
            }

            if ((cdd.pending != 0))
            {
                int index = 0;
                int lba = (((((((unchecked((int)(scd_regs[(int)((68 >> 1))].High)) * 10) + unchecked((int)(scd_regs[(int)((68 >> 1))].Low))) * 60) + ((unchecked((int)(scd_regs[(int)((70 >> 1))].High)) * 10) + unchecked((int)(scd_regs[(int)((70 >> 1))].Low)))) * 75) + ((unchecked((int)(scd_regs[(int)((72 >> 1))].High)) * 10) + unchecked((int)(scd_regs[(int)((72 >> 1))].Low)))) - 150);
                if ((lba > cdd.toc.end))
                {
                    lba = cdd.toc.end;
                }

                if ((!(cdd.latency != 0)))
                {
                    cdd.latency = unchecked((uint)((2 + (10 * drive_latency))));
                }

                if ((lba > cdd.lba))
                {
                    cdd.latency += unchecked((uint)(((((lba - cdd.lba) * 120) * drive_latency) / 270000)));
                }
                else
                {
                    cdd.latency += unchecked((uint)(((((cdd.lba - lba) * 120) * drive_latency) / 270000)));
                }

                cdd.lba = lba;
                while (((cdd.toc.tracks[(int)(index)].end <= lba) && (index < cdd.toc.last)))
                    index++;
                if ((cdd.toc.tracks[(int)(index)].type == 0))
                {
                    if ((lba < cdd.toc.tracks[(int)(index)].start))
                    {
                        lba = cdd.toc.tracks[(int)(index)].start;
                    }

                    cdd_seek_audio(index, lba);
                }

                cdd.index = index;
                if (has_subcode)
                {
                    SeekSubcode((lba * 96));
                }

                scd_regs[(int)((54 >> 1))].High = unchecked((byte)(1));
                cdd.status = cdd.pending;
                cdd.pending = unchecked((byte)(0));
            }
        }
    }

    public void Update() => cdd_update();
}
