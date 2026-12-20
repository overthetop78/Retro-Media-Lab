namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MarkIII;
internal sealed partial class MarkIIIMachine
{
    private byte z80_unused_port_r(uint port)
    {
        unchecked
        {
            if ((unchecked((int)(system_hw)) == 32))
            {
                uint address = unchecked((uint)(((Z80ProgramCounter - 1) & 65535)));
                return z80_readmap[(int)((address >> 10))][(int)((address & unchecked((uint)(1023))))];
            }

            return unchecked((byte)(255));
        }
    }

    private void z80_unused_port_w(uint port, byte data)
    {
        unchecked
        {
        }
    }

    private void z80_m3_port_w(uint port, byte data)
    {
        unchecked
        {
            switch ((port & unchecked((uint)(193))))
            {
                case 0:
                case 1:
                {
                    z80_unused_port_w((port & unchecked((uint)(255))), data);
                    return;
                }

                case 64:
                case 65:
                {
                    psg_write(Z80Cycles, unchecked((uint)(data)));
                    return;
                }

                case 128:
                {
                    vdp_z80_data_w(unchecked((uint)(data)));
                    return;
                }

                case 129:
                {
                    vdp_sms_ctrl_w(unchecked((uint)(data)));
                    return;
                }

                default:
                {
                    if (((!((port & unchecked((uint)(4))) != 0)) && ((unchecked((int)(ym2413)) & 1) != 0)))
                    {
                        fm_write(Z80Cycles, port, unchecked((uint)(data)));
                        if (((port & unchecked((uint)(2))) != 0))
                        {
                            psg_config(Z80Cycles, psg_preamp, unchecked((uint)((((unchecked((int)(data)) & 1) != 0) ? 0 : 255))));
                        }

                        return;
                    }

                    z80_unused_port_w((port & unchecked((uint)(255))), data);
                    return;
                }
            }
        }
    }

    private byte z80_m3_port_r(uint port)
    {
        unchecked
        {
            switch ((port & unchecked((uint)(193))))
            {
                case 0:
                case 1:
                {
                    return z80_unused_port_r((port & unchecked((uint)(255))));
                }

                case 64:
                {
                    return unchecked((byte)(((vdp_hvc_r(Z80Cycles) >> 8) & unchecked((uint)(255)))));
                }

                case 65:
                {
                    return unchecked((byte)((vdp_hvc_r(Z80Cycles) & unchecked((uint)(255)))));
                }

                case 128:
                {
                    return unchecked((byte)(vdp_z80_data_r()));
                }

                case 129:
                {
                    return unchecked((byte)(vdp_z80_ctrl_r(Z80Cycles)));
                }

                default:
                {
                    if (((!((port & unchecked((uint)(4))) != 0)) && ((unchecked((int)(ym2413)) & 1) != 0)))
                    {
                        return unchecked((byte)(fm_read(Z80Cycles, port)));
                    }

                    return unchecked((byte)(io_z80_read((port & unchecked((uint)(1))))));
                }
            }
        }
    }
}
