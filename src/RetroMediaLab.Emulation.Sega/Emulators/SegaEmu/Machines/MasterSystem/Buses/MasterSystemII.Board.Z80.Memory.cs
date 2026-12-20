namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MasterSystem;
internal sealed partial class MasterSystemIIMachine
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

    private void z80_ms_port_w(uint port, byte data)
    {
        unchecked
        {
            switch ((port & unchecked((uint)(193))))
            {
                case 0:
                case 1:
                {
                    if (((unchecked((int)(region_code)) != 0) || ((port & unchecked((uint)(254))) == unchecked((uint)(62)))))
                    {
                        io_z80_write((port & unchecked((uint)(1))), unchecked((uint)(data)), (Z80Cycles + unchecked((uint)(530))));
                        return;
                    }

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
                    if (((unchecked((int)(ym2413)) & 1) != 0))
                    {
                        if ((unchecked((int)(region_code)) == 0))
                        {
                            port &= unchecked((uint)(255));
                            if (((port == unchecked((uint)(240))) || (port == unchecked((uint)(241)))))
                            {
                                fm_write(Z80Cycles, port, unchecked((uint)(data)));
                                return;
                            }

                            if ((port == unchecked((uint)(242))))
                            {
                                psg_config(Z80Cycles, psg_preamp, unchecked((uint)(((((unchecked((int)(data)) + 1) & 2) != 0) ? 0 : 255))));
                                fm_write(Z80Cycles, unchecked((uint)(2)), unchecked((uint)(data)));
                                io_reg[(int)(6)] = data;
                                return;
                            }
                        }
                        else if ((!((port & unchecked((uint)(4))) != 0)))
                        {
                            fm_write(Z80Cycles, port, unchecked((uint)(data)));
                            return;
                        }
                    }

                    z80_unused_port_w((port & unchecked((uint)(255))), data);
                    return;
                }
            }
        }
    }

    private byte z80_ms_port_r(uint port)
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
                    if ((unchecked((int)(region_code)) == 0))
                    {
                        port &= unchecked((uint)(255));
                        if ((port == unchecked((uint)(242))))
                        {
                            return unchecked((byte)((unchecked((int)(io_reg[(int)(6)])) & 3)));
                        }

                        if (((((port == unchecked((uint)(192))) || (port == unchecked((uint)(193)))) || (port == unchecked((uint)(220)))) || (port == unchecked((uint)(221)))))
                        {
                            if ((!((unchecked((int)(io_reg[(int)(14)])) & 4) != 0)))
                            {
                                return unchecked((byte)(io_z80_read((port & unchecked((uint)(1))))));
                            }
                        }

                        return z80_unused_port_r(port);
                    }
                    else
                    {
                        byte data = unchecked((byte)(255));
                        if (((!((port & unchecked((uint)(4))) != 0)) && ((unchecked((int)(ym2413)) & 1) != 0)))
                        {
                            data = unchecked((byte)(fm_read(Z80Cycles, port)));
                        }

                        if ((!((unchecked((int)(io_reg[(int)(14)])) & 4) != 0)))
                        {
                            data &= unchecked((byte)(io_z80_read((port & unchecked((uint)(1))))));
                        }

                        return data;
                    }
                }
            }
        }
    }
}
