using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Cartridge;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaCd.Hardware;

internal sealed partial class Scd
{
    private Func<uint, uint> _nativeWordRead8 = null!, _nativeWordRead16 = null!;
    private Action<uint, uint> _nativeWordWrite8 = null!, _nativeWordWrite16 = null!, _nativeProgramWrite8 = null!, _nativeProgramWrite16 = null!;
    private Func<uint, uint> _mappedCellRam0Read16 = null!;
    private Func<uint, uint> _mappedCellRam0Read8 = null!;
    private Action<uint, uint> _mappedCellRam0Write16 = null!;
    private Action<uint, uint> _mappedCellRam0Write8 = null!;
    private Func<uint, uint> _mappedCellRam1Read16 = null!;
    private Func<uint, uint> _mappedCellRam1Read8 = null!;
    private Action<uint, uint> _mappedCellRam1Write16 = null!;
    private Action<uint, uint> _mappedCellRam1Write8 = null!;
    private Func<uint, uint> _mappedDotRam0Read16 = null!;
    private Func<uint, uint> _mappedDotRam0Read8 = null!;
    private Action<uint, uint> _mappedDotRam0Write16 = null!;
    private Action<uint, uint> _mappedDotRam0Write8 = null!;
    private Func<uint, uint> _mappedDotRam1Read16 = null!;
    private Func<uint, uint> _mappedDotRam1Read8 = null!;
    private Action<uint, uint> _mappedDotRam1Write16 = null!;
    private Action<uint, uint> _mappedDotRam1Write8 = null!;
    private Func<uint, uint> _mappedM68kReadBus16 = null!;
    private Func<uint, uint> _mappedM68kReadBus8 = null!;
    private Action<uint, uint> _mappedM68kUnused16W = null!;
    private Action<uint, uint> _mappedM68kUnused8W = null!;
    private Func<uint, uint> _mappedS68kLockupR16 = null!;
    private Func<uint, uint> _mappedS68kLockupR8 = null!;
    private Action<uint, uint> _mappedS68kLockupW16 = null!;
    private Action<uint, uint> _mappedS68kLockupW8 = null!;
    private Func<uint, uint> _mappedS68kReadBus16 = null!;
    private Func<uint, uint> _mappedS68kReadBus8 = null!;
    private Action<uint, uint> _mappedS68kUnused16W = null!;
    private Action<uint, uint> _mappedS68kUnused8W = null!;
    private Func<uint, uint> _mappedZbankUnusedR = null!;
    private Action<uint, uint> _mappedZbankUnusedW = null!;
    private void InitializeNativeMemoryDelegates()
    {
        _mappedCellRam0Read16 = cell_ram_0_read16;
        _mappedCellRam0Read8 = cell_ram_0_read8;
        _mappedCellRam0Write16 = cell_ram_0_write16;
        _mappedCellRam0Write8 = cell_ram_0_write8;
        _mappedCellRam1Read16 = cell_ram_1_read16;
        _mappedCellRam1Read8 = cell_ram_1_read8;
        _mappedCellRam1Write16 = cell_ram_1_write16;
        _mappedCellRam1Write8 = cell_ram_1_write8;
        _mappedDotRam0Read16 = dot_ram_0_read16;
        _mappedDotRam0Read8 = dot_ram_0_read8;
        _mappedDotRam0Write16 = dot_ram_0_write16;
        _mappedDotRam0Write8 = dot_ram_0_write8;
        _mappedDotRam1Read16 = dot_ram_1_read16;
        _mappedDotRam1Read8 = dot_ram_1_read8;
        _mappedDotRam1Write16 = dot_ram_1_write16;
        _mappedDotRam1Write8 = dot_ram_1_write8;
        _mappedM68kReadBus16 = m68k_read_bus_16;
        _mappedM68kReadBus8 = m68k_read_bus_8;
        _mappedM68kUnused16W = m68k_unused_16_w;
        _mappedM68kUnused8W = m68k_unused_8_w;
        _mappedS68kLockupR16 = s68k_lockup_r_16;
        _mappedS68kLockupR8 = s68k_lockup_r_8;
        _mappedS68kLockupW16 = s68k_lockup_w_16;
        _mappedS68kLockupW8 = s68k_lockup_w_8;
        _mappedS68kReadBus16 = s68k_read_bus_16;
        _mappedS68kReadBus8 = s68k_read_bus_8;
        _mappedS68kUnused16W = s68k_unused_16_w;
        _mappedS68kUnused8W = s68k_unused_8_w;
        _mappedZbankUnusedR = zbank_unused_r;
        _mappedZbankUnusedW = zbank_unused_w;
        // Compare delegate target/method identities without constructing a new
        // method-group delegate for every bank at every mapping refresh.
        _nativeWordRead8 = word_ram_s68k_read_byte; _nativeWordRead16 = word_ram_s68k_read_word;
        _nativeWordWrite8 = word_ram_s68k_write_byte; _nativeWordWrite16 = word_ram_s68k_write_word;
        _nativeProgramWrite8 = _mce.WriteProgramByte; _nativeProgramWrite16 = _mce.WriteProgramWord;
    }
    internal int NativeWriteProtection => scd_regs[1].High << 9;
    private CartridgeMemoryBank NativeReadBank(int page)
    {
        var bank = sub_memory_map[page];
        return bank.read8 == _nativeWordRead8 && bank.read16 == _nativeWordRead16 ? sub_memory_map[page & 15] : bank;
    }
    private CartridgeMemoryBank NativeWriteBank(int page)
    {
        var bank = sub_memory_map[page];
        return bank.write8 == _nativeWordWrite8 && bank.write16 == _nativeWordWrite16 ? sub_memory_map[page & 15] : bank;
    }
    internal void GetNativeMemory(int page, out ReadOnlyMemory<byte> read, out Memory<byte> write)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(page); ArgumentOutOfRangeException.ThrowIfGreaterThan(page, 255);
        var readBank = NativeReadBank(page); var writeBank = NativeWriteBank(page);
        read = readBank.read8 is null && readBank.read16 is null && readBank.Data.Length >= 65536 ? readBank.Data[..65536] : default;
        write = writeBank.write8 is null && writeBank.write16 is null && writeBank.Data.Length >= 65536 ? writeBank.Data[..65536] : default;
    }
    internal void GetNativeProtectedMemory(int page, out Memory<byte> memory, out int minimumOffset)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(page); ArgumentOutOfRangeException.ThrowIfGreaterThan(page, 255);
        var bank = NativeWriteBank(page);
        if (bank.write8 != _nativeProgramWrite8 || bank.write16 != _nativeProgramWrite16)
        { memory = default; minimumOffset = 0; return; }
        int physicalBase = (page & 7) << 16;
        memory = prg_ram.AsMemory(physicalBase, 65536);
        minimumOffset = Math.Clamp(NativeWriteProtection - physicalBase, 0, 65536);
    }
}
