using RetroMediaLab.Chips.Common.Memory;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MasterSystem;
internal sealed partial class MasterSystemIIMachine
{
    private void InitializeEightBitMapping(bool sg1000Console = false)
    {
        config.Sms.Sg1000Console = sg1000Console;
        z80_init(0, z80_irq_callback);
        sms_cart_init();
        ConfigureZ80Ports();
    }

    private bool _flatZ80Memory;
    private void UseMasterSystemPorts()
    {
        z80_writeport = z80_ms_port_w;
        z80_readport = z80_ms_port_r;
    }

    private void gen_reset(int hard_reset)
    {
        unchecked
        {
            if ((hard_reset != 0))
            {
                MainCycles = (((((unchecked((int)(lines_per_frame)) - 192) + 159) - (27 * unchecked((int)(vdp_pal)))) * 3420) + 1004);
                FillMemory(new ArrayPointer<byte>(work_ram), 0, 65536);
            }
            else
            {
                MainCycles = unchecked((int)(unchecked((uint)((unchecked((double)((3420 * unchecked((int)(lines_per_frame))))) * (unchecked((double)(rand())) / unchecked((double)(2147483647))))))));
                fm_reset(unchecked((uint)(0)));
            }

            MainCycles = ((MainCycles / 7) * 7);
            Z80Cycles = unchecked((uint)(((MainCycles / 15) * 15)));
            {
                if (((unchecked((int)(system_hw)) == 16) || (((unchecked((int)(system_hw)) & 32) != 0) && (unchecked((int)(region_code)) == 0))))
                {
                    FillMemory(new ArrayPointer<byte>(work_ram), 240, 65536);
                }

                sms_cart_reset();
            }

            z80_reset();
            if ((hard_reset != 0))
            {
                if (((unchecked((int)(system_hw)) & (32 | 64)) != 0))
                {
                    if (((!((unchecked((int)(config.bios)) & 1) != 0)) || (!((unchecked((int)(system_bios)) & (32 | 64)) != 0))))
                    {
                        Z80StackPointer = 57328;
                    }
                }
            }
        }
    }

    private int z80_irq_callback(int param)
    {
        unchecked
        {
            return (-1);
        }
    }
}
