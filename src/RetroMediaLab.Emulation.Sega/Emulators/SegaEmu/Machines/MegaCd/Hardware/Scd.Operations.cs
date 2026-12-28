using RetroMediaLab.Chips.Common.Memory;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaCd.Hardware;

internal sealed partial class Scd
{
    private uint s68k_read_bus_8(uint address)
    {
        unchecked
        {
            address = (SubProgramCounter | (address & unchecked((uint)(1))));
            return unchecked((uint)(sub_memory_map[(int)(((address >> 16) & unchecked((uint)(255))))].@base[(int)(((address & unchecked((uint)(65535))) ^ unchecked((uint)(1))))]));
        }
    }
    private uint s68k_read_bus_16(uint address)
    {
        unchecked
        {
            address = SubProgramCounter;
            return unchecked((uint)((sub_memory_map[(int)(((address >> 16) & unchecked((uint)(255))))].@base + unchecked((int)((address & unchecked((uint)(65534)))))).Cast<ushort>()[0]));
        }
    }
    private void s68k_unused_8_w(uint address, uint data)
    {
        unchecked
        {

        }
    }
    private void s68k_unused_16_w(uint address, uint data)
    {
        unchecked
        {

        }
    }
    private void s68k_lockup_w_8(uint address, uint data)
    {
        unchecked
        {
            s68k_pulse_wait(address, unchecked((uint)(1)));
        }
    }
    private void s68k_lockup_w_16(uint address, uint data)
    {
        unchecked
        {
            s68k_pulse_wait(address, unchecked((uint)(1)));
        }
    }
    private uint s68k_lockup_r_8(uint address)
    {
        unchecked
        {
            s68k_pulse_wait(address, unchecked((uint)(0)));
            return unchecked((uint)(255));
        }
    }
    private uint s68k_lockup_r_16(uint address)
    {
        unchecked
        {
            s68k_pulse_wait(address, unchecked((uint)(0)));
            return unchecked((uint)(65535));
        }
    }

    private uint prg_ram_z80_read_byte(uint address)
    {
        unchecked
        {
            int offset = unchecked((int)(((address >> 16) & unchecked((uint)(3)))));
            if (zbank_memory_map[(int)(offset)].read is { } handler) {
            return handler(address);
            }
            return unchecked((uint)(memory_map[(int)(offset)].@base[(int)(((address & unchecked((uint)(65535))) ^ unchecked((uint)(1))))]));
        }
    }
    private void prg_ram_z80_write_byte(uint address, uint data)
    {
        unchecked
        {
            int offset = unchecked((int)(((address >> 16) & unchecked((uint)(3)))));
            if (zbank_memory_map[(int)(offset)].write is { } handler) {
            handler(address, data);
            } else {
            memory_map[(int)(offset)].@base[(int)(((address & unchecked((uint)(65535))) ^ unchecked((uint)(1))))] = unchecked((byte)((data & unchecked((uint)(255)))));
            }
        }
    }
    private uint prg_ram_m68k_read_byte(uint address)
    {
        unchecked
        {
            int offset = unchecked((int)(((address >> 16) & unchecked((uint)(3)))));
            if (memory_map[(int)(offset)].read8 is { } handler) {
            return handler(address);
            }
            return unchecked((uint)(memory_map[(int)(offset)].@base[(int)(((address & unchecked((uint)(65535))) ^ unchecked((uint)(1))))]));
        }
    }
    private uint prg_ram_m68k_read_word(uint address)
    {
        unchecked
        {
            int offset = unchecked((int)(((address >> 16) & unchecked((uint)(3)))));
            if (memory_map[(int)(offset)].read16 is { } handler) {
            return handler(address);
            }
            return unchecked((uint)((memory_map[(int)(offset)].@base + unchecked((int)((address & unchecked((uint)(65534)))))).Cast<ushort>()[0]));
        }
    }
    private void prg_ram_m68k_write_byte(uint address, uint data)
    {
        unchecked
        {
            int offset = unchecked((int)(((address >> 16) & unchecked((uint)(3)))));
            if (memory_map[(int)(offset)].write8 is { } handler) {
            handler(address, data);
            } else {
            memory_map[(int)(offset)].@base[(int)(((address & unchecked((uint)(65535))) ^ unchecked((uint)(1))))] = unchecked((byte)((data & unchecked((uint)(255)))));
            }
        }
    }
    private void prg_ram_m68k_write_word(uint address, uint data)
    {
        unchecked
        {
            int offset = unchecked((int)(((address >> 16) & unchecked((uint)(3)))));
            if (memory_map[(int)(offset)].write16 is { } handler) {
            handler(address, data);
            } else {
            (memory_map[(int)(offset)].@base + unchecked((int)((address & unchecked((uint)(65534)))))).Cast<ushort>()[0] = unchecked((ushort)(data));
            }
        }
    }
    private uint word_ram_z80_read_byte(uint address)
    {
        unchecked
        {
            int offset = unchecked((int)(((address >> 16) & unchecked((uint)(35)))));
            if (zbank_memory_map[(int)(offset)].read is { } handler) {
            return handler(address);
            }
            return unchecked((uint)(memory_map[(int)(offset)].@base[(int)(((address & unchecked((uint)(65535))) ^ unchecked((uint)(1))))]));
        }
    }
    private void word_ram_z80_write_byte(uint address, uint data)
    {
        unchecked
        {
            int offset = unchecked((int)(((address >> 16) & unchecked((uint)(35)))));
            if (zbank_memory_map[(int)(offset)].write is { } handler) {
            handler(address, data);
            } else {
            memory_map[(int)(offset)].@base[(int)(((address & unchecked((uint)(65535))) ^ unchecked((uint)(1))))] = unchecked((byte)((data & unchecked((uint)(255)))));
            }
        }
    }
    private uint word_ram_m68k_read_byte(uint address)
    {
        unchecked
        {
            int offset = unchecked((int)(((address >> 16) & unchecked((uint)(35)))));
            if (memory_map[(int)(offset)].read8 is { } handler) {
            return handler(address);
            }
            return unchecked((uint)(memory_map[(int)(offset)].@base[(int)(((address & unchecked((uint)(65535))) ^ unchecked((uint)(1))))]));
        }
    }
    private uint word_ram_m68k_read_word(uint address)
    {
        unchecked
        {
            int offset = unchecked((int)(((address >> 16) & unchecked((uint)(35)))));
            if (memory_map[(int)(offset)].read16 is { } handler) {
            return handler(address);
            }
            return unchecked((uint)((memory_map[(int)(offset)].@base + unchecked((int)((address & unchecked((uint)(65534)))))).Cast<ushort>()[0]));
        }
    }
    private void word_ram_m68k_write_byte(uint address, uint data)
    {
        unchecked
        {
            int offset = unchecked((int)(((address >> 16) & unchecked((uint)(35)))));
            if (memory_map[(int)(offset)].write8 is { } handler) {
            handler(address, data);
            } else {
            memory_map[(int)(offset)].@base[(int)(((address & unchecked((uint)(65535))) ^ unchecked((uint)(1))))] = unchecked((byte)((data & unchecked((uint)(255)))));
            }
        }
    }
    private void word_ram_m68k_write_word(uint address, uint data)
    {
        unchecked
        {
            int offset = unchecked((int)(((address >> 16) & unchecked((uint)(35)))));
            if (memory_map[(int)(offset)].write16 is { } handler) {
            handler(address, data);
            } else {
            (memory_map[(int)(offset)].@base + unchecked((int)((address & unchecked((uint)(65534)))))).Cast<ushort>()[0] = unchecked((ushort)(data));
            }
        }
    }
    private uint word_ram_s68k_read_byte(uint address)
    {
        unchecked
        {
            int offset = unchecked((int)(((address >> 16) & unchecked((uint)(15)))));
            if (sub_memory_map[(int)(offset)].read8 is { } handler) {
            return handler(address);
            }
            return unchecked((uint)(sub_memory_map[(int)(offset)].@base[(int)(((address & unchecked((uint)(65535))) ^ unchecked((uint)(1))))]));
        }
    }
    private uint word_ram_s68k_read_word(uint address)
    {
        unchecked
        {
            int offset = unchecked((int)(((address >> 16) & unchecked((uint)(15)))));
            if (sub_memory_map[(int)(offset)].read16 is { } handler) {
            return handler(address);
            }
            return unchecked((uint)((sub_memory_map[(int)(offset)].@base + unchecked((int)((address & unchecked((uint)(65534)))))).Cast<ushort>()[0]));
        }
    }
    private void word_ram_s68k_write_byte(uint address, uint data)
    {
        unchecked
        {
            int offset = unchecked((int)(((address >> 16) & unchecked((uint)(15)))));
            if (sub_memory_map[(int)(offset)].write8 is { } handler) {
            handler(address, data);
            } else {
            sub_memory_map[(int)(offset)].@base[(int)(((address & unchecked((uint)(65535))) ^ unchecked((uint)(1))))] = unchecked((byte)((data & unchecked((uint)(255)))));
            }
        }
    }
    private void word_ram_s68k_write_word(uint address, uint data)
    {
        unchecked
        {
            int offset = unchecked((int)(((address >> 16) & unchecked((uint)(15)))));
            if (sub_memory_map[(int)(offset)].write16 is { } handler) {
            handler(address, data);
            } else {
            (sub_memory_map[(int)(offset)].@base + unchecked((int)((address & unchecked((uint)(65534)))))).Cast<ushort>()[0] = unchecked((ushort)(data));
            }
        }
    }
    private uint bram_read_byte(uint address)
    {
        unchecked
        {
            if (((address & unchecked((uint)(1))) != 0)) {
            return unchecked((uint)(bram[(int)(((address >> 1) & unchecked((uint)(8191))))]));
            }
            return unchecked((uint)(255));
        }
    }
    private uint bram_read_word(uint address)
    {
        unchecked
        {
            return unchecked((uint)((unchecked((int)(bram[(int)(((address >> 1) & unchecked((uint)(8191))))])) | 65280)));
        }
    }
    private void bram_write_byte(uint address, uint data)
    {
        unchecked
        {
            if (((address & unchecked((uint)(1))) != 0)) {
            bram[(int)(((address >> 1) & unchecked((uint)(8191))))] = unchecked((byte)(data));
            }
        }
    }
    private void bram_write_word(uint address, uint data)
    {
        unchecked
        {
            bram[(int)(((address >> 1) & unchecked((uint)(8191))))] = unchecked((byte)((data & unchecked((uint)(255)))));
        }
    }
    private void s68k_poll_detect(uint reg_mask)
    {
        unchecked
        {
            if (((SubPollingFlags & reg_mask) != 0)) {
            if ((unchecked((uint)(SubCycles)) <= SubPollingDeadline)) {
            if ((SubProgramCounter == SubPollingProgramCounter)) {
            if (((SubPollingFlags & unchecked((uint)(1))) != 0)) {
            SubCycles = unchecked((int)(SubRunDeadline));
            SubSuspensionMask = reg_mask;
            } else {
            SubPollingFlags |= unchecked((uint)(1));
            SubPollingDeadline = unchecked((uint)((SubCycles + 392)));
            }
            }
            return;
            }
            } else {
            SubPollingFlags = reg_mask;
            }
            SubPollingDeadline = unchecked((uint)((SubCycles + 392)));
            SubPollingProgramCounter = SubProgramCounter;
        }
    }
    private void SynchronizeMain(uint pollingMask)
    {
        int subClock = SubCycles;
        if (NeedsHostCpuDispatch)
            ExecuteHostCpuOperation((subClock, pollingMask), static (board, request) =>
                board.SynchronizeMainOnOwner(request.subClock, request.pollingMask));
        else SynchronizeMainOnOwner(subClock, pollingMask);

        if (pollingMask != 0) SubPollingFlags &= ~pollingMask;
    }

    private void SynchronizeMainOnOwner(int subClock, uint pollingMask)
    {
        // A main CPU access can already be waiting for this sub CPU request.
        // Never start a second slice on that stack.
        uint cycles = unchecked((uint)subClock * MainCyclesPerLine) / cycles_per_line;
        if (_host.MainSuspensionMask == 0 && _host.MainRunDeadline == 0)
            _host.RunMain(cycles);
        if (pollingMask == 0) return;

        if ((_host.MainSuspensionMask & pollingMask) != 0)
        {
            _host.MainCycles = unchecked((int)cycles);
            _host.MainSuspensionMask = 0;
        }
        _host.MainPollingFlags &= ~pollingMask;
    }

    private void word_ram_switch(byte mode) => _mce.SwitchWordRam(mode);

    private void scd_init()
    {
        unchecked
        {
            int i = default;
            int @base = unchecked((int)(cd_boot));
            cd_cart_init();
            for (i = (@base + 0); (i < (@base + 32)); i++) {
            switch ((i & 2)) {
            case 0:
            {
            memory_map[(int)(i)].@base = (new ArrayPointer<byte>(bootrom) + ((i & 1) << 16));
            memory_map[(int)(i)].read8 = null;
            memory_map[(int)(i)].read16 = null;
            memory_map[(int)(i)].write8 = _mappedM68kUnused8W;
            memory_map[(int)(i)].write16 = _mappedM68kUnused16W;
            zbank_memory_map[(int)(i)].read = null;
            zbank_memory_map[(int)(i)].write = _mappedZbankUnusedW;
            break;
            }
            case 2:
            {
            memory_map[(int)(i)].@base = (new ArrayPointer<byte>(prg_ram) + ((i & 1) << 16));
            if ((i > (@base + 3))) {
            memory_map[(int)(i)].read8 = prg_ram_m68k_read_byte;
            memory_map[(int)(i)].read16 = prg_ram_m68k_read_word;
            memory_map[(int)(i)].write8 = prg_ram_m68k_write_byte;
            memory_map[(int)(i)].write16 = prg_ram_m68k_write_word;
            zbank_memory_map[(int)(i)].read = prg_ram_z80_read_byte;
            zbank_memory_map[(int)(i)].write = prg_ram_z80_write_byte;
            } else {
            memory_map[(int)(i)].read8 = null;
            memory_map[(int)(i)].read16 = null;
            memory_map[(int)(i)].write8 = null;
            memory_map[(int)(i)].write16 = null;
            zbank_memory_map[(int)(i)].read = null;
            zbank_memory_map[(int)(i)].write = null;
            }
            break;
            }
            }
            }
            for (i = (@base + 32); (i < (@base + 64)); i++) {
            memory_map[(int)(i)].@base = (new ArrayPointer<byte>(word_ram_2M) + ((i & 3) << 16));
            if ((i > (@base + 35))) {
            memory_map[(int)(i)].read8 = word_ram_m68k_read_byte;
            memory_map[(int)(i)].read16 = word_ram_m68k_read_word;
            memory_map[(int)(i)].write8 = word_ram_m68k_write_byte;
            memory_map[(int)(i)].write16 = word_ram_m68k_write_word;
            zbank_memory_map[(int)(i)].read = word_ram_z80_read_byte;
            zbank_memory_map[(int)(i)].write = word_ram_z80_write_byte;
            } else {
            memory_map[(int)(i)].read8 = null;
            memory_map[(int)(i)].read16 = null;
            memory_map[(int)(i)].write8 = null;
            memory_map[(int)(i)].write16 = null;
            zbank_memory_map[(int)(i)].read = null;
            zbank_memory_map[(int)(i)].write = null;
            }
            }
            for (i = 0; (i < 256); i++) {
            switch ((i & 15)) {
            case 0:
            case 1:
            case 2:
            case 3:
            case 4:
            case 5:
            case 6:
            case 7:
            {
            sub_memory_map[(int)(i)].@base = (new ArrayPointer<byte>(prg_ram) + ((i & 7) << 16));
            sub_memory_map[(int)(i)].read8 = null;
            sub_memory_map[(int)(i)].read16 = null;
            sub_memory_map[(int)(i)].write8 = (((i & 14) != 0) ? null : _mce.WriteProgramByte);
            sub_memory_map[(int)(i)].write16 = (((i & 14) != 0) ? null : _mce.WriteProgramWord);
            break;
            }
            case 8:
            case 9:
            case 10:
            case 11:
            {
            sub_memory_map[(int)(i)].@base = (new ArrayPointer<byte>(word_ram_2M) + ((i & 3) << 16));
            if ((i > 15)) {
            sub_memory_map[(int)(i)].read8 = word_ram_s68k_read_byte;
            sub_memory_map[(int)(i)].read16 = word_ram_s68k_read_word;
            sub_memory_map[(int)(i)].write8 = word_ram_s68k_write_byte;
            sub_memory_map[(int)(i)].write16 = word_ram_s68k_write_word;
            } else {
            sub_memory_map[(int)(i)].read8 = _mappedS68kLockupR8;
            sub_memory_map[(int)(i)].read16 = _mappedS68kLockupR16;
            sub_memory_map[(int)(i)].write8 = _mappedS68kLockupW8;
            sub_memory_map[(int)(i)].write16 = _mappedS68kLockupW16;
            }
            break;
            }
            case 12:
            case 13:
            {
            sub_memory_map[(int)(i)].@base = (new ArrayPointer<byte>(word_ram_2M) + ((i & 3) << 16));
            if ((i > 15)) {
            sub_memory_map[(int)(i)].read8 = word_ram_s68k_read_byte;
            sub_memory_map[(int)(i)].read16 = word_ram_s68k_read_word;
            sub_memory_map[(int)(i)].write8 = word_ram_s68k_write_byte;
            sub_memory_map[(int)(i)].write16 = word_ram_s68k_write_word;
            } else {
            sub_memory_map[(int)(i)].read8 = _mappedS68kReadBus8;
            sub_memory_map[(int)(i)].read16 = _mappedS68kReadBus16;
            sub_memory_map[(int)(i)].write8 = _mappedS68kUnused8W;
            sub_memory_map[(int)(i)].write16 = _mappedS68kUnused16W;
            }
            break;
            }
            case 14:
            {
            sub_memory_map[(int)(i)].@base = default(ArrayPointer<byte>);
            sub_memory_map[(int)(i)].read8 = bram_read_byte;
            sub_memory_map[(int)(i)].read16 = bram_read_word;
            sub_memory_map[(int)(i)].write8 = bram_write_byte;
            sub_memory_map[(int)(i)].write16 = bram_write_word;
            break;
            }
            case 15:
            {
            sub_memory_map[(int)(i)].@base = default(ArrayPointer<byte>);
            sub_memory_map[(int)(i)].read8 = _mce.ReadSubByte;
            sub_memory_map[(int)(i)].read16 = _mce.ReadSubWord;
            sub_memory_map[(int)(i)].write8 = _mce.WriteSubByte;
            sub_memory_map[(int)(i)].write16 = _mce.WriteSubWord;
            break;
            }
            }
            }
            cdc_init();
            _mce.Initialize();
            cycles_per_line = unchecked((uint)((unchecked((float)(3420)) * (unchecked((float)(50000000)) / unchecked((float)(system_clock))))));
            _mce.InitializeMemory();
            ClearBackupRam();
        }
    }
    private void scd_reset(int hard)
    {
        unchecked
        {
            if ((hard != 0)) {
            int i = default;
            _mce.ClearHardwareRegisters();
            (memory_map[(int)(cd_boot)].@base + 112).Cast<ushort>()[0] = unchecked((ushort)(65535));
            (memory_map[(int)(cd_boot)].@base + 114).Cast<ushort>()[0] = unchecked((ushort)(65535));
            _mce.ResetMemoryControl();
            word_ram_switch(unchecked((byte)(0)));
            for (i = (unchecked((int)(cd_boot)) + 32); (i < (unchecked((int)(cd_boot)) + 36)); i++) {
            memory_map[(int)(i)].read8 = null;
            memory_map[(int)(i)].read16 = null;
            memory_map[(int)(i)].write8 = null;
            memory_map[(int)(i)].write16 = null;
            zbank_memory_map[(int)(i)].read = null;
            zbank_memory_map[(int)(i)].write = null;
            }
            for (i = 8; (i < 12); i++) {
            sub_memory_map[(int)(i)].read8 = _mappedS68kLockupR8;
            sub_memory_map[(int)(i)].read16 = _mappedS68kLockupR16;
            sub_memory_map[(int)(i)].write8 = _mappedS68kLockupW8;
            sub_memory_map[(int)(i)].write16 = _mappedS68kLockupW16;
            }
            memory_map[(int)((unchecked((int)(cd_boot)) + 2))].@base = new ArrayPointer<byte>(prg_ram);
            memory_map[(int)((unchecked((int)(cd_boot)) + 3))].@base = (new ArrayPointer<byte>(prg_ram) + 65536);
            memory_map[(int)((unchecked((int)(cd_boot)) + 2))].read8 = null;
            memory_map[(int)((unchecked((int)(cd_boot)) + 3))].read8 = null;
            memory_map[(int)((unchecked((int)(cd_boot)) + 2))].read16 = null;
            memory_map[(int)((unchecked((int)(cd_boot)) + 3))].read16 = null;
            memory_map[(int)((unchecked((int)(cd_boot)) + 2))].write8 = null;
            memory_map[(int)((unchecked((int)(cd_boot)) + 3))].write8 = null;
            memory_map[(int)((unchecked((int)(cd_boot)) + 2))].write16 = null;
            memory_map[(int)((unchecked((int)(cd_boot)) + 3))].write16 = null;
            zbank_memory_map[(int)((unchecked((int)(cd_boot)) + 2))].read = null;
            zbank_memory_map[(int)((unchecked((int)(cd_boot)) + 3))].read = null;
            zbank_memory_map[(int)((unchecked((int)(cd_boot)) + 2))].write = null;
            zbank_memory_map[(int)((unchecked((int)(cd_boot)) + 3))].write = null;
            SubCycles = 0;
            s68k_pulse_reset();
            s68k_pulse_halt();
            cd_cycles = unchecked((uint)(0));
            } else {
            _mce.ResetSubRegisters();
            }
            _mce.ResetPeripheralRegisters(SubCycles);
            ClearMainPolling();
            ClearSubPolling();
            drive_cycles = ((cd_cycles - unchecked((uint)(SubCycles))) * unchecked((uint)(3)));
            cdd_reset();
            cdc_reset();
            _mce.Reset();
            pcm_reset();
        }
    }
    private void scd_update(uint cycles)
    {
        unchecked
        {
            int m68k_end_cycles = default;
            int s68k_run_cycles = default;
            int s68k_end_cycles = unchecked((int)((cd_cycles + cycles_per_line)));
            do {
            s68k_run_cycles = unchecked((int)((unchecked((uint)(s68k_end_cycles)) - cd_cycles)));
            _cdc.AdvanceDecoder(unchecked((int)cd_cycles));
            if (_mce.Timer > 0 && _mce.Timer < s68k_run_cycles) s68k_run_cycles = _mce.Timer;
            s68k_run_cycles = _cdc.CyclesUntilDecoderEvent(unchecked((int)cd_cycles), s68k_run_cycles);
            if (s68k_run_cycles < unchecked((int)(unchecked((uint)s68k_end_cycles) - cd_cycles))) {
            m68k_end_cycles = unchecked((int)((((cd_cycles + unchecked((uint)(s68k_run_cycles))) * unchecked((uint)(3420))) / cycles_per_line)));
            } else {
            m68k_end_cycles = unchecked((int)(cycles));
            }
            m68k_run(unchecked((uint)(m68k_end_cycles)));
            s68k_run((cd_cycles + unchecked((uint)(s68k_run_cycles))));
            cd_cycles += unchecked((uint)(s68k_run_cycles));
            drive_cycles += unchecked((uint)((s68k_run_cycles * 3)));
            if ((drive_cycles >= unchecked((uint)((500000 * 4))))) {
            drive_cycles -= unchecked((uint)((500000 * 4)));
            cdd_update();
            if (((unchecked((int)(_mce.Registers[(int)((55 >> 1))].Low)) & 4) != 0)) {
            _mce.PendingInterrupts |= unchecked((byte)((1 << 4)));
            if (((unchecked((int)(_mce.Registers[(int)((50 >> 1))].Low)) & 16) != 0)) {
            s68k_update_irq(unchecked((uint)(((unchecked((int)(_mce.PendingInterrupts)) & unchecked((int)(_mce.Registers[(int)((50 >> 1))].Low))) >> 1))));
            }
            }
            }
            _cdc.AdvanceDecoder(unchecked((int)cd_cycles));
            _mce.AdvanceTimer(s68k_run_cycles);
            } while (((unchecked((uint)(MainCycles)) < cycles) || (SubCycles < s68k_end_cycles)));
            if ((cdc_dma != null)) {
            cdc_dma_update(cd_cycles);
            }
            if (((unchecked((int)(_mce.Registers[(int)((88 >> 1))].High)) & 128) != 0)) {
            _mce.Update(unchecked((int)(cd_cycles)));
            }
        }
    }
    private void scd_end_frame(uint cycles)
    {
        unchecked
        {
            _mce.RebaseStopwatch(cycles);

            if (NeedsSubCpuDispatch)
                ExecuteSubCpuOperation(cycles, static (board, ticks) => board.RebaseSubClock(ticks));
            else RebaseSubClock(cycles);
            _mce.Cycles -= cycles;
            _cdc.RebaseCycles((int)cycles);
            MainPollingDeadline = 0;
        }
    }

    private void RebaseSubClock(uint cycles)
    {
        _cpu.Cycles = unchecked(_cpu.Cycles - (int)cycles);
        _cpu.PollingDeadline = 0;
    }

    private void RestoreMemoryMap()
    {
        unchecked
        {
            int i = default;
            memory_map[(int)((unchecked((int)(cd_boot)) + 2))].@base = (new ArrayPointer<byte>(prg_ram) + ((unchecked((int)(_mce.Registers[(int)((3 >> 1))].Low)) & 192) << 11));
            memory_map[(int)((unchecked((int)(cd_boot)) + 3))].@base = (memory_map[(int)((unchecked((int)(cd_boot)) + 2))].@base + 65536);
            if (((unchecked((int)(_mce.Registers[(int)(0)].Low)) & 3) != 1)) {
            memory_map[(int)((unchecked((int)(cd_boot)) + 2))].read8 = (memory_map[(int)((unchecked((int)(cd_boot)) + 3))].read8 = null);
            memory_map[(int)((unchecked((int)(cd_boot)) + 2))].read16 = (memory_map[(int)((unchecked((int)(cd_boot)) + 3))].read16 = null);
            memory_map[(int)((unchecked((int)(cd_boot)) + 2))].write8 = (memory_map[(int)((unchecked((int)(cd_boot)) + 3))].write8 = null);
            memory_map[(int)((unchecked((int)(cd_boot)) + 2))].write16 = (memory_map[(int)((unchecked((int)(cd_boot)) + 3))].write16 = null);
            zbank_memory_map[(int)((unchecked((int)(cd_boot)) + 2))].read = (zbank_memory_map[(int)((unchecked((int)(cd_boot)) + 3))].read = null);
            zbank_memory_map[(int)((unchecked((int)(cd_boot)) + 2))].write = (zbank_memory_map[(int)((unchecked((int)(cd_boot)) + 3))].write = null);
            } else {
            memory_map[(int)((unchecked((int)(cd_boot)) + 2))].read8 = (memory_map[(int)((unchecked((int)(cd_boot)) + 3))].read8 = _mappedM68kReadBus8);
            memory_map[(int)((unchecked((int)(cd_boot)) + 2))].read16 = (memory_map[(int)((unchecked((int)(cd_boot)) + 3))].read16 = _mappedM68kReadBus16);
            memory_map[(int)((unchecked((int)(cd_boot)) + 2))].write8 = (memory_map[(int)((unchecked((int)(cd_boot)) + 3))].write8 = _mappedM68kUnused8W);
            memory_map[(int)((unchecked((int)(cd_boot)) + 2))].write16 = (memory_map[(int)((unchecked((int)(cd_boot)) + 3))].write16 = _mappedM68kUnused16W);
            zbank_memory_map[(int)((unchecked((int)(cd_boot)) + 2))].read = (zbank_memory_map[(int)((unchecked((int)(cd_boot)) + 3))].read = _mappedZbankUnusedR);
            zbank_memory_map[(int)((unchecked((int)(cd_boot)) + 2))].write = (zbank_memory_map[(int)((unchecked((int)(cd_boot)) + 3))].write = _mappedZbankUnusedW);
            }
            if (((unchecked((int)(_mce.Registers[(int)((3 >> 1))].Low)) & 4) != 0)) {
            if (((unchecked((int)(_mce.Registers[(int)((3 >> 1))].Low)) & 1) != 0)) {
            for (i = (unchecked((int)(cd_boot)) + 32); (i < (unchecked((int)(cd_boot)) + 34)); i++) {
            memory_map[(int)(i)].@base = (word_ram[(int)(1)] + ((i & 1) << 16));
            memory_map[(int)(i)].read8 = null;
            memory_map[(int)(i)].read16 = null;
            memory_map[(int)(i)].write8 = null;
            memory_map[(int)(i)].write16 = null;
            zbank_memory_map[(int)(i)].read = null;
            zbank_memory_map[(int)(i)].write = null;
            }
            for (i = (unchecked((int)(cd_boot)) + 34); (i < (unchecked((int)(cd_boot)) + 36)); i++) {
            memory_map[(int)(i)].read8 = _mappedCellRam1Read8;
            memory_map[(int)(i)].read16 = _mappedCellRam1Read16;
            memory_map[(int)(i)].write8 = _mappedCellRam1Write8;
            memory_map[(int)(i)].write16 = _mappedCellRam1Write16;
            zbank_memory_map[(int)(i)].read = _mappedCellRam1Read8;
            zbank_memory_map[(int)(i)].write = _mappedCellRam1Write8;
            }
            for (i = 8; (i < 12); i++) {
            sub_memory_map[(int)(i)].read8 = _mappedDotRam0Read8;
            sub_memory_map[(int)(i)].read16 = _mappedDotRam0Read16;
            sub_memory_map[(int)(i)].write8 = _mappedDotRam0Write8;
            sub_memory_map[(int)(i)].write16 = _mappedDotRam0Write16;
            }
            for (i = 12; (i < 14); i++) {
            sub_memory_map[(int)(i)].@base = (word_ram[(int)(0)] + ((i & 1) << 16));
            sub_memory_map[(int)(i)].read8 = null;
            sub_memory_map[(int)(i)].read16 = null;
            sub_memory_map[(int)(i)].write8 = null;
            sub_memory_map[(int)(i)].write16 = null;
            }
            } else {
            for (i = (unchecked((int)(cd_boot)) + 32); (i < (unchecked((int)(cd_boot)) + 34)); i++) {
            memory_map[(int)(i)].@base = (word_ram[(int)(0)] + ((i & 1) << 16));
            memory_map[(int)(i)].read8 = null;
            memory_map[(int)(i)].read16 = null;
            memory_map[(int)(i)].write8 = null;
            memory_map[(int)(i)].write16 = null;
            zbank_memory_map[(int)(i)].read = null;
            zbank_memory_map[(int)(i)].write = null;
            }
            for (i = (unchecked((int)(cd_boot)) + 34); (i < (unchecked((int)(cd_boot)) + 36)); i++) {
            memory_map[(int)(i)].read8 = _mappedCellRam0Read8;
            memory_map[(int)(i)].read16 = _mappedCellRam0Read16;
            memory_map[(int)(i)].write8 = _mappedCellRam0Write8;
            memory_map[(int)(i)].write16 = _mappedCellRam0Write16;
            zbank_memory_map[(int)(i)].read = _mappedCellRam0Read8;
            zbank_memory_map[(int)(i)].write = _mappedCellRam0Write8;
            }
            for (i = 8; (i < 12); i++) {
            sub_memory_map[(int)(i)].read8 = _mappedDotRam1Read8;
            sub_memory_map[(int)(i)].read16 = _mappedDotRam1Read16;
            sub_memory_map[(int)(i)].write8 = _mappedDotRam1Write8;
            sub_memory_map[(int)(i)].write16 = _mappedDotRam1Write16;
            }
            for (i = 12; (i < 14); i++) {
            sub_memory_map[(int)(i)].@base = (word_ram[(int)(1)] + ((i & 1) << 16));
            sub_memory_map[(int)(i)].read8 = null;
            sub_memory_map[(int)(i)].read16 = null;
            sub_memory_map[(int)(i)].write8 = null;
            sub_memory_map[(int)(i)].write16 = null;
            }
            }
            } else {
            if (((unchecked((int)(_mce.Registers[(int)((3 >> 1))].Low)) & 1) != 0)) {
            for (i = (unchecked((int)(cd_boot)) + 32); (i < (unchecked((int)(cd_boot)) + 36)); i++) {
            memory_map[(int)(i)].@base = (new ArrayPointer<byte>(word_ram_2M) + ((i & 3) << 16));
            memory_map[(int)(i)].read8 = null;
            memory_map[(int)(i)].read16 = null;
            memory_map[(int)(i)].write8 = null;
            memory_map[(int)(i)].write16 = null;
            zbank_memory_map[(int)(i)].read = null;
            zbank_memory_map[(int)(i)].write = null;
            }
            for (i = 8; (i < 12); i++) {
            sub_memory_map[(int)(i)].read8 = _mappedS68kLockupR8;
            sub_memory_map[(int)(i)].read16 = _mappedS68kLockupR16;
            sub_memory_map[(int)(i)].write8 = _mappedS68kLockupW8;
            sub_memory_map[(int)(i)].write16 = _mappedS68kLockupW16;
            }
            } else {
            for (i = (unchecked((int)(cd_boot)) + 32); (i < (unchecked((int)(cd_boot)) + 36)); i++) {
            memory_map[(int)(i)].@base = (new ArrayPointer<byte>(word_ram_2M) + ((i & 3) << 16));
            memory_map[(int)(i)].read8 = _mappedM68kReadBus8;
            memory_map[(int)(i)].read16 = _mappedM68kReadBus16;
            memory_map[(int)(i)].write8 = _mappedM68kUnused8W;
            memory_map[(int)(i)].write16 = _mappedM68kUnused16W;
            zbank_memory_map[(int)(i)].read = _mappedZbankUnusedR;
            zbank_memory_map[(int)(i)].write = _mappedZbankUnusedW;
            }
            for (i = 8; (i < 12); i++) {
            sub_memory_map[(int)(i)].read8 = null;
            sub_memory_map[(int)(i)].read16 = null;
            sub_memory_map[(int)(i)].write8 = null;
            sub_memory_map[(int)(i)].write16 = null;
            }
            }
            for (i = 12; (i < 14); i++) {
            sub_memory_map[(int)(i)].read8 = _mappedS68kReadBus8;
            sub_memory_map[(int)(i)].read16 = _mappedS68kReadBus16;
            sub_memory_map[(int)(i)].write8 = _mappedS68kUnused8W;
            sub_memory_map[(int)(i)].write16 = _mappedS68kUnused16W;
            }
            }
        }
    }
}
