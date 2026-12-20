namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.GameGear;
internal sealed partial class GameGearMachine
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

    private void z80_gg_port_w(uint port, byte data)
    {
        unchecked
        {
            switch ((port & unchecked((uint)(193))))
            {
                case 0:
                case 1:
                {
                    port &= unchecked((uint)(255));
                    if ((port < unchecked((uint)(7))))
                    {
                        if ((unchecked((int)(system_hw)) == 64))
                        {
                            io_gg_write(port, unchecked((uint)(data)));
                            return;
                        }
                    }
                    else if (((port == unchecked((uint)(62))) || (port == unchecked((uint)(63)))))
                    {
                        io_z80_write((port & unchecked((uint)(1))), unchecked((uint)(data)), (Z80Cycles + unchecked((uint)(530))));
                        return;
                    }

                    z80_unused_port_w(port, data);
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
                    z80_unused_port_w((port & unchecked((uint)(255))), data);
                    return;
                }
            }
        }
    }

    private byte z80_gg_port_r(uint port)
    {
        unchecked
        {
            switch ((port & unchecked((uint)(193))))
            {
                case 0:
                case 1:
                {
                    port &= unchecked((uint)(255));
                    if ((port < unchecked((uint)(7))))
                    {
                        if ((unchecked((int)(system_hw)) == 64))
                        {
                            return unchecked((byte)(io_gg_read(port)));
                        }
                    }

                    return z80_unused_port_r(port);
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
                    port &= unchecked((uint)(255));
                    if (((((port == unchecked((uint)(192))) || (port == unchecked((uint)(193)))) || (port == unchecked((uint)(220)))) || (port == unchecked((uint)(221)))))
                    {
                        return unchecked((byte)(io_z80_read((port & unchecked((uint)(1))))));
                    }

                    return z80_unused_port_r(port);
                }
            }
        }
    }
}
