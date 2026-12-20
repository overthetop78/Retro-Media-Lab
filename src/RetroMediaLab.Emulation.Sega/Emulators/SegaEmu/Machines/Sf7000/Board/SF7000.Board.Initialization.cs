using RetroMediaLab.Chips.Common.Memory;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Sf7000.Services;
internal sealed partial class Sf7000Machine
{
    private void InitializeEightBitMapping(bool sg1000Console = false)
    {
        config.Sms.Sg1000Console = sg1000Console;
        z80_init(0, z80_irq_callback);
        sms_cart_init();
        ConfigureZ80Ports();
    }

    private void SetZ80Ports(Func<uint, byte> read, Action<uint, byte> write)
    {
        z80_readport = read;
        z80_writeport = write;
    }

    private byte ReadSg1000Port(uint port) => z80_sg_port_r(port);
    private void WriteSg1000Port(uint port, byte value) => z80_sg_port_w(port, value);
    private uint MachineZ80Cycles => Z80Cycles;
    private Span<byte> MachineWorkRam => work_ram;

    private bool _flatZ80Memory;
    private void MapFlatZ80Memory(byte[]? lowRom, int romWindow = 0x4000, int ramStart = 0)
    {
        _flatZ80Memory = true;
        for (int page = 0; page < _readMap.Length; page++)
        {
            int offset = page * 1024;
            _writeMap[page] = offset >= ramStart ? work_ram.AsMemory(offset, 1024) : default;
            z80_readmap[page] = lowRom is not null && offset < romWindow ? new ArrayPointer<byte>(lowRom, offset % lowRom.Length) : new ArrayPointer<byte>(work_ram, offset);
        }

        z80_readmem = ReadFlatZ80Memory;
        z80_writemem = WriteFlatZ80Memory;
    }

    private byte ReadFlatZ80Memory(uint address) => _readMap[(address & 0xffff) >> 10].Span[(int)(address & 1023)];
    private void WriteFlatZ80Memory(uint address, byte value)
    {
        Span<byte> page = _writeMap[(address & 0xffff) >> 10].Span;
        if (!page.IsEmpty)
            page[(int)(address & 1023)] = value;
    }

    private byte[]? ReadBasicCartridge()
    {
        if (cart.romsize != 0x8000)
            return null;
        var rom = cart.rom.AsSpan(0, 0x8000);
        return Cartridge.Checksums.Crc32(0, rom)is 0xf691f9c7 or 0x5d9f11ca or 0xa46e3c73 or 0x78a37cbc ? cart.rom : null;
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
