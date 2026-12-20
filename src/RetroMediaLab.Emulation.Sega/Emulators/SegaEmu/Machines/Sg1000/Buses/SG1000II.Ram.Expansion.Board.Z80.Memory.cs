namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Sg1000;
internal sealed partial class Sg1000IIRamExpansionMachine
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

    private void z80_sg_port_w(uint port, byte data)
    {
        unchecked
        {
            switch ((port & unchecked((uint)(193))))
            {
                case 64:
                case 65:
                {
                    psg_write(Z80Cycles, unchecked((uint)(data)));
                    Z80Cycles += unchecked((uint)((32 * 15)));
                    return;
                }

                case 128:
                {
                    vdp_z80_data_w(unchecked((uint)(data)));
                    return;
                }

                case 129:
                {
                    vdp_tms_ctrl_w(unchecked((uint)(data)));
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

    private byte z80_sg_port_r(uint port)
    {
        unchecked
        {
            switch ((port & unchecked((uint)(193))))
            {
                case 128:
                {
                    return unchecked((byte)(vdp_z80_data_r()));
                }

                case 129:
                {
                    return unchecked((byte)(vdp_z80_ctrl_r(Z80Cycles)));
                }

                case 192:
                case 193:
                {
                    return unchecked((byte)(io_z80_read((port & unchecked((uint)(1))))));
                }

                default:
                {
                    return z80_unused_port_r((port & unchecked((uint)(255))));
                }
            }
        }
    }
}
