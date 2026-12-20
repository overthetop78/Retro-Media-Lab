using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaCd;

internal sealed partial class MegaCdThirtyTwoXMachine
{
    private uint m68k_read_bus_8(uint address)
    {
        unchecked
        {
            address = (MainProgramCounter | (address & unchecked((uint)(1))));
            return unchecked((uint)(memory_map[(int)(((address >> 16) & unchecked((uint)(255))))].@base[(int)(((address & unchecked((uint)(65535))) ^ unchecked((uint)(1))))]));
        }
    }
    private uint m68k_read_bus_16(uint address)
    {
        unchecked
        {
            address = MainProgramCounter;
            return unchecked((uint)((memory_map[(int)(((address >> 16) & unchecked((uint)(255))))].@base + unchecked((int)((address & unchecked((uint)(65534)))))).Cast<ushort>()[0]));
        }
    }
    private void m68k_unused_8_w(uint address, uint data)
    {
        unchecked
        {

        }
    }
    private void m68k_unused_16_w(uint address, uint data)
    {
        unchecked
        {

        }
    }
    private void m68k_lockup_w_8(uint address, uint data)
    {
        unchecked
        {
            if ((!(config.force_dtack != 0))) {
            m68k_pulse_halt();
            MainCycles = unchecked((int)(MainRunDeadline));
            }
        }
    }
    private void m68k_lockup_w_16(uint address, uint data)
    {
        unchecked
        {
            if ((!(config.force_dtack != 0))) {
            m68k_pulse_halt();
            MainCycles = unchecked((int)(MainRunDeadline));
            }
        }
    }
    private uint m68k_lockup_r_8(uint address)
    {
        unchecked
        {
            if ((!(config.force_dtack != 0))) {
            m68k_pulse_halt();
            MainCycles = unchecked((int)(MainRunDeadline));
            }
            address = (MainProgramCounter | (address & unchecked((uint)(1))));
            return unchecked((uint)(memory_map[(int)(((address >> 16) & unchecked((uint)(255))))].@base[(int)(((address & unchecked((uint)(65535))) ^ unchecked((uint)(1))))]));
        }
    }
    private uint m68k_lockup_r_16(uint address)
    {
        unchecked
        {
            if ((!(config.force_dtack != 0))) {
            m68k_pulse_halt();
            MainCycles = unchecked((int)(MainRunDeadline));
            }
            address = MainProgramCounter;
            return unchecked((uint)((memory_map[(int)(((address >> 16) & unchecked((uint)(255))))].@base + unchecked((int)((address & unchecked((uint)(65534)))))).Cast<ushort>()[0]));
        }
    }
    private uint z80_read_byte(uint address)
    {
        unchecked
        {
            MainCycles += (1 * 7);
            switch (((address >> 13) & unchecked((uint)(3)))) {
            case 2:
            {
            return fm_read(unchecked((uint)(MainCycles)), (address & unchecked((uint)(3))));
            }
            case 3:
            {
            if (((address & unchecked((uint)(65280))) == unchecked((uint)(32512)))) {
            return m68k_lockup_r_8(address);
            }
            return (m68k_read_bus_8(address) | unchecked((uint)(255)));
            }
            default:
            {
            return unchecked((uint)(zram[(int)((address & unchecked((uint)(8191))))]));
            }
            }
        }
    }
    private uint z80_read_word(uint address)
    {
        unchecked
        {
            uint data = z80_read_byte(address);
            return (data | (data << 8));
        }
    }
    private void z80_write_byte(uint address, uint data)
    {
        unchecked
        {
            MainCycles += (1 * 7);
            switch (((address >> 13) & unchecked((uint)(3)))) {
            case 2:
            {
            fm_write(unchecked((uint)(MainCycles)), (address & unchecked((uint)(3))), data);
            return;
            }
            case 3:
            {
            switch (((address >> 8) & unchecked((uint)(127)))) {
            case 96:
            {
            gen_zbank_w((data & unchecked((uint)(1))));
            return;
            }
            case 127:
            {
            m68k_lockup_w_8(address, data);
            return;
            }
            default:
            {
            m68k_unused_8_w(address, data);
            return;
            }
            }
            }
            default:
            {
            zram[(int)((address & unchecked((uint)(8191))))] = unchecked((byte)(data));
            return;
            }
            }
        }
    }
    private void z80_write_word(uint address, uint data)
    {
        unchecked
        {
            z80_write_byte(address, (data >> 8));
        }
    }
    private void m68k_poll_detect(uint reg_mask)
    {
        unchecked
        {
            if (((MainPollingFlags & reg_mask) != 0)) {
            if ((unchecked((uint)(MainCycles)) <= MainPollingDeadline)) {
            if ((MainProgramCounter == MainPollingProgramCounter)) {
            if (((MainPollingFlags & unchecked((uint)(1))) != 0)) {
            MainCycles = unchecked((int)(MainRunDeadline));
            MainSuspensionMask = reg_mask;
            } else {
            MainPollingFlags |= unchecked((uint)(1));
            MainPollingDeadline = unchecked((uint)((MainCycles + 840)));
            }
            }
            return;
            }
            } else {
            MainPollingFlags = reg_mask;
            }
            MainPollingDeadline = unchecked((uint)((MainCycles + 840)));
            MainPollingProgramCounter = MainProgramCounter;
        }
    }
    private void m68k_poll_sync(uint reg_mask)
    {
        unchecked
        {
            uint cycles = ((unchecked((uint)(MainCycles)) * cd_cycles_per_line) / unchecked((uint)(3420)));
            if ((!(SubSuspensionMask != 0))) {
            if ((!(SubRunDeadline != 0))) {
            s68k_run(cycles);
            }
            }
            if (((SubSuspensionMask & reg_mask) != 0)) {
            SubCycles = unchecked((int)((cycles + ((m68k_cycles() * cd_cycles_per_line) / unchecked((uint)(3420))))));
            SubSuspensionMask = unchecked((uint)(0));
            }
            SubPollingFlags &= (~reg_mask);
            MainPollingFlags &= (~reg_mask);
        }
    }
    private void s68k_sync()
    {
        unchecked
        {
            if ((!(SubSuspensionMask != 0))) {
            if ((!(SubRunDeadline != 0))) {
            uint cycles = ((unchecked((uint)(MainCycles)) * cd_cycles_per_line) / unchecked((uint)(3420)));
            s68k_run(cycles);
            }
            }
        }
    }
    private uint ctrl_io_read_byte(uint address)
    {
        unchecked
        {
            switch (((address >> 8) & unchecked((uint)(255)))) {
            case 0:
            {
            if ((!((address & unchecked((uint)(224))) != 0))) {
            return io_68k_read(((address >> 1) & unchecked((uint)(15))));
            }
            return m68k_read_bus_8(address);
            }
            case 17:
            {
            if ((!((address & unchecked((uint)(1))) != 0))) {
            address = MainProgramCounter;
            if ((unchecked((int)(zstate)) == 3)) {
            return unchecked((uint)((unchecked((int)(memory_map[(int)(((address >> 16) & unchecked((uint)(255))))].@base[(int)(((address & unchecked((uint)(65535))) ^ unchecked((uint)(1))))])) & 254)));
            }
            return unchecked((uint)((unchecked((int)(memory_map[(int)(((address >> 16) & unchecked((uint)(255))))].@base[(int)(((address & unchecked((uint)(65535))) ^ unchecked((uint)(1))))])) | 1)));
            }
            return m68k_read_bus_8(address);
            }
            case 32:
            {
            if ((unchecked((int)(system_hw)) == 132)) { return _cd.Controller.ReadMainByte(address); }
            return m68k_read_bus_8(address);
            }
            case 48:
            {
            if ((cart.hw.time_r != null)) {
            uint data = cart.hw.time_r(address);
            if (((address & unchecked((uint)(1))) != 0)) {
            return (data & unchecked((uint)(255)));
            }
            return (data >> 8);
            }
            return m68k_read_bus_8(address);
            }
            case 65:
            {
            if ((((unchecked((int)(config.bios)) & 1) != 0) && ((address & unchecked((uint)(1))) != 0))) {
            uint data = (gen_bankswitch_r() & unchecked((uint)(1)));
            address = MainProgramCounter;
            data |= unchecked((uint)((unchecked((int)(memory_map[(int)(((address >> 16) & unchecked((uint)(255))))].@base[(int)(((address & unchecked((uint)(65535))) ^ unchecked((uint)(1))))])) & 254)));
            return data;
            }
            return m68k_read_bus_8(address);
            }
            case 80:
            {
            if (((address & unchecked((uint)(252))) == unchecked((uint)(0)))) {
            uint data = ReadSvpExchange();
            return (((address & unchecked((uint)(1))) != 0) ? (data & unchecked((uint)(255))) : (data >> 8));
            }
            if (((address & unchecked((uint)(254))) == unchecked((uint)(4)))) {
            uint data = ReadSvpStatus();
            return (((address & unchecked((uint)(1))) != 0) ? (data & unchecked((uint)(255))) : (data >> 8));
            }
            return m68k_read_bus_8(address);
            }
            case 16:
            case 18:
            case 19:
            case 64:
            case 68:
            {
            return m68k_read_bus_8(address);
            }
            default:
            {
            return m68k_lockup_r_8(address);
            }
            }
        }
    }
    private uint ctrl_io_read_word(uint address)
    {
        unchecked
        {
            switch (((address >> 8) & unchecked((uint)(255)))) {
            case 0:
            {
            if ((!((address & unchecked((uint)(224))) != 0))) {
            uint data = io_68k_read(((address >> 1) & unchecked((uint)(15))));
            return ((data << 8) | data);
            }
            return m68k_read_bus_16(address);
            }
            case 17:
            {
            address = MainProgramCounter;
            if ((unchecked((int)(zstate)) == 3)) {
            return unchecked((uint)((unchecked((int)((memory_map[(int)(((address >> 16) & unchecked((uint)(255))))].@base + unchecked((int)((address & unchecked((uint)(65534)))))).Cast<ushort>()[0])) & 65279)));
            }
            return unchecked((uint)((unchecked((int)((memory_map[(int)(((address >> 16) & unchecked((uint)(255))))].@base + unchecked((int)((address & unchecked((uint)(65534)))))).Cast<ushort>()[0])) | 256)));
            }
            case 32:
            {
            if ((unchecked((int)(system_hw)) == 132)) { return _cd.Controller.ReadMainWord(address); }
            return m68k_read_bus_16(address);
            }
            case 48:
            {
            if ((cart.hw.time_r != null)) {
            return cart.hw.time_r(address);
            }
            return m68k_read_bus_16(address);
            }
            case 80:
            {
            if (((address & unchecked((uint)(252))) == unchecked((uint)(0)))) {
            return ReadSvpExchange();
            }
            if (((address & unchecked((uint)(254))) == unchecked((uint)(4)))) {
            uint data = ReadSvpStatus();
            return data;
            }
            return m68k_read_bus_16(address);
            }
            case 16:
            case 18:
            case 19:
            case 64:
            case 65:
            case 68:
            {
            return m68k_read_bus_16(address);
            }
            default:
            {
            return m68k_lockup_r_16(address);
            }
            }
        }
    }
    private void ctrl_io_write_byte(uint address, uint data)
    {
        unchecked
        {
            switch (((address >> 8) & unchecked((uint)(255)))) {
            case 0:
            {
            if (((address & unchecked((uint)(225))) == unchecked((uint)(1)))) {
            io_68k_write(((address >> 1) & unchecked((uint)(15))), data);
            return;
            }
            m68k_unused_8_w(address, data);
            return;
            }
            case 17:
            {
            if ((!((address & unchecked((uint)(1))) != 0))) {
            gen_zbusreq_w((data & unchecked((uint)(1))), unchecked((uint)(MainCycles)));
            return;
            }
            m68k_unused_8_w(address, data);
            return;
            }
            case 18:
            {
            if ((!((address & unchecked((uint)(1))) != 0))) {
            gen_zreset_w((data & unchecked((uint)(1))), unchecked((uint)(MainCycles)));
            return;
            }
            m68k_unused_8_w(address, data);
            return;
            }
            case 32:
            {
            if ((unchecked((int)(system_hw)) == 132)) { _cd.Controller.WriteMainByte(address, data); return; }
            m68k_unused_8_w(address, data);
            return;
            }
            case 48:
            {
            cart.hw.time_w?.Invoke(address, data);
            return;
            }
            case 65:
            {
            if ((((unchecked((int)(config.bios)) & 1) != 0) && ((address & unchecked((uint)(1))) != 0))) {
            gen_bankswitch_w((data & unchecked((uint)(1))));
            return;
            }
            m68k_unused_8_w(address, data);
            return;
            }
            case 16:
            case 19:
            case 64:
            case 68:
            case 80:
            {
            m68k_unused_8_w(address, data);
            return;
            }
            default:
            {
            m68k_lockup_w_8(address, data);
            return;
            }
            }
        }
    }
    private void ctrl_io_write_word(uint address, uint data)
    {
        unchecked
        {
            switch (((address >> 8) & unchecked((uint)(255)))) {
            case 0:
            {
            if ((!((address & unchecked((uint)(224))) != 0))) {
            io_68k_write(((address >> 1) & unchecked((uint)(15))), (data & unchecked((uint)(255))));
            return;
            }
            m68k_unused_16_w(address, data);
            return;
            }
            case 17:
            {
            gen_zbusreq_w(((data >> 8) & unchecked((uint)(1))), unchecked((uint)(MainCycles)));
            return;
            }
            case 18:
            {
            gen_zreset_w(((data >> 8) & unchecked((uint)(1))), unchecked((uint)(MainCycles)));
            return;
            }
            case 32:
            {
            if ((unchecked((int)(system_hw)) == 132)) { _cd.Controller.WriteMainWord(address, data); return; }
            m68k_unused_16_w(address, data);
            return;
            }
            case 48:
            {
            cart.hw.time_w?.Invoke(address, data);
            return;
            }
            case 64:
            {
            if (((unchecked((int)(config.bios)) & 1) != 0)) {
            gen_tmss_w((address & unchecked((uint)(3))), data);
            return;
            }
            m68k_unused_16_w(address, data);
            return;
            }
            case 80:
            {
            if ((!((address & unchecked((uint)(253))) != 0))) {
            WriteSvpExchange(data);
            return;
            }
            m68k_unused_16_w(address, data);
            return;
            }
            case 16:
            case 19:
            case 65:
            case 68:
            {
            m68k_unused_16_w(address, data);
            return;
            }
            default:
            {
            m68k_lockup_w_16(address, data);
            return;
            }
            }
        }
    }
    private uint vdp_read_byte(uint address)
    {
        unchecked
        {
            switch ((address & unchecked((uint)(253)))) {
            case 0:
            {
            return (vdp_68k_data_r() >> 8);
            }
            case 1:
            {
            return (vdp_68k_data_r() & unchecked((uint)(255)));
            }
            case 4:
            {
            uint data = ((vdp_68k_ctrl_r(unchecked((uint)(MainCycles))) >> 8) & unchecked((uint)(3)));
            address = MainProgramCounter;
            data |= unchecked((uint)((unchecked((int)(memory_map[(int)(((address >> 16) & unchecked((uint)(255))))].@base[(int)(((address & unchecked((uint)(65535))) ^ unchecked((uint)(1))))])) & 252)));
            return data;
            }
            case 5:
            {
            return (vdp_68k_ctrl_r(unchecked((uint)(MainCycles))) & unchecked((uint)(255)));
            }
            case 8:
            case 12:
            {
            return (vdp_hvc_r(unchecked((uint)(MainCycles))) >> 8);
            }
            case 9:
            case 13:
            {
            return (vdp_hvc_r(unchecked((uint)(MainCycles))) & unchecked((uint)(255)));
            }
            case 24:
            case 25:
            case 28:
            case 29:
            {
            return m68k_read_bus_8(address);
            }
            default:
            {
            return m68k_lockup_r_8(address);
            }
            }
        }
    }
    private uint vdp_read_word(uint address)
    {
        unchecked
        {
            switch ((address & unchecked((uint)(252)))) {
            case 0:
            {
            return vdp_68k_data_r();
            }
            case 4:
            {
            uint data = (vdp_68k_ctrl_r(unchecked((uint)(MainCycles))) & unchecked((uint)(1023)));
            address = MainProgramCounter;
            data |= unchecked((uint)((unchecked((int)((memory_map[(int)(((address >> 16) & unchecked((uint)(255))))].@base + unchecked((int)((address & unchecked((uint)(65535)))))).Cast<ushort>()[0])) & 64512)));
            return data;
            }
            case 8:
            case 12:
            {
            return vdp_hvc_r(unchecked((uint)(MainCycles)));
            }
            case 24:
            case 28:
            {
            return m68k_read_bus_16(address);
            }
            default:
            {
            return m68k_lockup_r_16(address);
            }
            }
        }
    }
    private void vdp_write_byte(uint address, uint data)
    {
        unchecked
        {
            switch ((address & unchecked((uint)(252)))) {
            case 0:
            {
            vdp_68k_data_w(((data << 8) | data));
            return;
            }
            case 4:
            {
            vdp_68k_ctrl_w(((data << 8) | data));
            return;
            }
            case 16:
            case 20:
            {
            if (((address & unchecked((uint)(1))) != 0)) {
            psg_write(unchecked((uint)(MainCycles)), data);
            return;
            }
            m68k_unused_8_w(address, data);
            return;
            }
            case 24:
            {
            m68k_unused_8_w(address, data);
            return;
            }
            case 28:
            {
            vdp_test_w(((data << 8) | data));
            return;
            }
            default:
            {
            m68k_lockup_w_8(address, data);
            return;
            }
            }
        }
    }
    private void vdp_write_word(uint address, uint data)
    {
        unchecked
        {
            switch ((address & unchecked((uint)(252)))) {
            case 0:
            {
            vdp_68k_data_w(data);
            return;
            }
            case 4:
            {
            vdp_68k_ctrl_w(data);
            return;
            }
            case 16:
            case 20:
            {
            psg_write(unchecked((uint)(MainCycles)), (data & unchecked((uint)(255))));
            return;
            }
            case 24:
            {
            m68k_unused_16_w(address, data);
            return;
            }
            case 28:
            {
            vdp_test_w(data);
            return;
            }
            default:
            {
            m68k_lockup_w_16(address, data);
            return;
            }
            }
        }
    }
}
