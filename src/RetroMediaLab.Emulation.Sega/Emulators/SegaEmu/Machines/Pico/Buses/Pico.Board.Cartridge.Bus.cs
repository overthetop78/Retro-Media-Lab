using System.IO;

using RetroMediaLab.Chips.CPU.Motorola.M68000.Execution;

using RetroMediaLab.Chips.Audio.YueXin.YX5200.Services;
using RetroMediaLab.Chips.Audio.YueXin.YX5200.Interfaces;

using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Cartridge;

using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaCd.Hardware;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Media;
using Cdd = RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Media.CdDrive;
using Pcm = RetroMediaLab.Chips.Audio.Ricoh.RF5C164.Rf5c164;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Pico;

internal sealed partial class PicoMachine
{
    byte ISmsCartridgeBus.Hardware { get => system_hw; set => system_hw = value; }
    byte ISmsCartridgeBus.BootRomFlags { get => system_bios; set => system_bios = value; }
    byte ISmsCartridgeBus.Region { get => region_code; set => region_code = value; }
    byte ISmsCartridgeBus.LastZ80Fetch => throw new InvalidOperationException(PicoHardwareConstants.NoZ80);
    ReadOnlyMemory<byte> ISmsCartridgeBus.IoRegisters => _input.IoRegisters;
    int ISmsCartridgeBus.LoadBios(int hardware) => LoadBios(hardware);
    int IMdCartridgeBus.DiscLoaded => DiscLoaded;
    int IMdCartridgeBus.SampleRate => _sampleRate;
    bool IMdCartridgeBus.CdAudioAllocated => _cdAudioAttached;
    Memory<byte> IMdCartridgeBus.BootRom => boot_rom;
    uint IMdCartridgeBus.ReadOpenBus8(uint address) => m68k_read_bus_8(address);
    uint IMdCartridgeBus.ReadOpenBus16(uint address) => m68k_read_bus_16(address);
    void IMdCartridgeBus.WriteUnused8(uint address, uint data) => m68k_unused_8_w(address, data);
    void IMdCartridgeBus.WriteUnused16(uint address, uint data) => m68k_unused_16_w(address, data);
    uint IMdCartridgeBus.ReadUnusedZ80Bank(uint address) => zbank_unused_r(address);
    void IMdCartridgeBus.WriteUnusedZ80Bank(uint address, uint data) => zbank_unused_w(address, data);
    void IMdCartridgeBus.ResetMainCpu() => _mainCpu.Reset();
    void IMdCartridgeBus.WriteControlIoByte(uint address, uint data) => ctrl_io_write_byte(address, data);
    int IMdCartridgeBus.LoadLockOnRom(int kind, Span<byte> destination)
    {
        // Firmware identifiers 2/3/4 are the original lock-on selectors.
        byte[] bytes = new byte[destination.Length];
        int count = _loadFirmware(kind, bytes);
        if (count > 0) bytes.AsSpan(0, count).CopyTo(destination);
        return count;
    }
    void IMdCartridgeBus.EnsureCdAudio() => EnsureCdAudio();
    void IMdCartridgeBus.EnsureCartridgeAudio() => EnsureCartridgeAudio();
    void IMdCartridgeBus.InitializeYx5200(int sampleRate) => _yx5200.Initialize(sampleRate);
    private uint _yx5200UartCycle;
    private ulong _yx5200UartRemainder;

    private void AdvanceYx5200Transmit(uint cycles)
    {
        if (_yx5200Component is null || cycles <= _yx5200UartCycle) return;
        ulong ticks = _yx5200UartRemainder + (ulong)(cycles - _yx5200UartCycle) * (uint)_yx5200.UartBaudRate;
        ulong bits = ticks / system_clock;
        _yx5200UartRemainder = ticks % system_clock;
        _yx5200UartCycle = cycles;
        for (ulong bit = 0; bit < bits; bit++) _yx5200.ClockTransmitBit();
    }

    void IMdCartridgeBus.ResetYx5200()
    {
        _yx5200.Reset();
        _yx5200UartCycle = MachineCpuCycles;
        _yx5200UartRemainder = 0;
    }
    void IMdCartridgeBus.WriteYx5200(uint data)
    {
        AdvanceYx5200Transmit(MachineCpuCycles);
        _yx5200.Write(data);
    }
    int IMdCartridgeBus.Yx5200ContextSize => _yx5200.ContextSize;
    int IMdCartridgeBus.GetYx5200SavedContextSize(ReadOnlySpan<byte> header) => Yx5200.GetSavedContextSize(header);
    int IMdCartridgeBus.SaveYx5200Context(Span<byte> state) => _yx5200.SaveContext(state);
    int IMdCartridgeBus.LoadYx5200Context(Span<byte> state)
    {
        int read = _yx5200.LoadContext(state);
        _yx5200UartCycle = MachineCpuCycles;
        _yx5200UartRemainder = 0; // TX is physically unconnected on this cartridge.
        return read;
    }
    void IMdCartridgeBus.ResetMegaSd() => _megaSd.Reset();
    void IMdCartridgeBus.WriteMegaSdRomMapper(uint address, uint data) => _megaSd.WriteRomMapper(address, data);
    void IMdCartridgeBus.WriteMegaSdEnhancedMapper(uint address, uint data) => _megaSd.WriteEnhancedMapper(address, data);
    int IMdCartridgeBus.MegaSdContextSize => _megaSd.ContextSize;
    int IMdCartridgeBus.SaveMegaSdContext(Span<byte> state) => _megaSd.SaveContext(state);
    int IMdCartridgeBus.LoadMegaSdContext(Span<byte> state) => _megaSd.LoadContext(state);

    int IScdHost.MainCycles { get => MainCycles; set => MainCycles = value; }
    int IScdHost.MainRefreshDeadline { get => MainRefreshDeadline; set => MainRefreshDeadline = value; }
    uint IScdHost.MainRunDeadline { get => MainRunDeadline; set => MainRunDeadline = value; }
    uint IScdHost.MainSuspensionMask { get => MainSuspensionMask; set => MainSuspensionMask = value; }
    uint IScdHost.MainPollingProgramCounter { get => MainPollingProgramCounter; set => MainPollingProgramCounter = value; }
    uint IScdHost.MainPollingDeadline { get => MainPollingDeadline; set => MainPollingDeadline = value; }
    uint IScdHost.MainPollingFlags { get => MainPollingFlags; set => MainPollingFlags = value; }
    double IScdHost.MasterClock => system_clock;
    void IScdHost.RunMain(uint cycles) => m68k_run(cycles);
    uint IScdHost.ReadMainBus8(uint address) => m68k_read_bus_8(address);
    uint IScdHost.ReadMainBus16(uint address) => m68k_read_bus_16(address);
    void IScdHost.WriteMainUnused8(uint address, uint data) => m68k_unused_8_w(address, data);
    void IScdHost.WriteMainUnused16(uint address, uint data) => m68k_unused_16_w(address, data);
    uint IScdHost.ReadZ80Unused(uint address) => zbank_unused_r(address);
    void IScdHost.WriteZ80Unused(uint address, uint data) => zbank_unused_w(address, data);
    void IScdHost.InitializeCdCartridge()
    {
        _cdCartridge.Boot = cd_boot;
        _cdCartridge.Initialize();
        _cd.Boot = _cdCartridge.Boot;
    }
    int IScdHost.MdCartridgeContextSize => _md.ContextSize;
    int IScdHost.SaveMdCartridgeContext(Span<byte> state) => _md.SaveContext(state);
    int IScdHost.LoadMdCartridgeContext(ReadOnlySpan<byte> state) => _md.LoadContext(state.ToArray());
    bool IScdHost.MegaSdEnabled => (cart.special & 0x10) != 0;
    void IScdHost.UpdateMegaSdCdda(uint samples) => _megaSd.UpdateCdda(samples);
    void IScdHost.SynchronizeSubCpu() => s68k_sync();
    void IScdHost.DetectMainPolling(uint mask) => m68k_poll_detect(mask);
    void IScdHost.SynchronizeMainPolling(uint mask) => m68k_poll_sync(mask);

    uint IMegaSdBus.MainCycles => unchecked((uint)MainCycles);
    uint IMegaSdBus.CdCyclesPerLine => cd_cycles_per_line;
    byte IMegaSdBus.CdAudioControl { get => scd_regs[0x36 >> 1].High; set => scd_regs[0x36 >> 1].High = value; }
    int IMegaSdBus.DiscLoaded => DiscLoaded;
    int IMegaSdBus.CdIndex { get => _cd.Drive.Index; set => _cd.Drive.Index = value; }
    int IMegaSdBus.CdLba { get => _cd.Drive.Lba; set => _cd.Drive.Lba = value; }
    byte IMegaSdBus.CdStatus { get => _cd.Drive.Status; set => _cd.Drive.Status = value; }
    Memory<ushort> IMegaSdBus.CdFader => _cd.Drive.Fader;
    int IMegaSdBus.TrackCount => _cd.Drive.TrackCount;
    int IMegaSdBus.TrackStart(int track) => _cd.Drive.TrackStart(track);
    int IMegaSdBus.TrackEnd(int track) => _cd.Drive.TrackEnd(track);
    int IMegaSdBus.TrackType(int track) => _cd.Drive.TrackType(track);
    int IMegaSdBus.TrackLoopEnabled(int track) => _cd.Drive.TrackLoopEnabled(track);
    int IMegaSdBus.TrackLoopOffset(int track) => _cd.Drive.TrackLoopOffset(track);
    void IMegaSdBus.ResetPcm() => _cd.PcmChip.Reset();
    void IMegaSdBus.ResetCdDrive() => _cd.Drive.Reset();
    void IMegaSdBus.ReadCdAudio(uint samples) => _cd.Drive.ReadAudio(samples);
    void IMegaSdBus.SeekCdAudio(int track, int sector) => _cd.Drive.SeekAudio(track, sector);
    void IMegaSdBus.ReadCdData(Span<byte> destination, Span<byte> subheader) => _cd.Drive.ReadData(destination, subheader);
    byte IMegaSdBus.ReadPcm(uint address, uint cycles) => _cd.PcmChip.Read(address, cycles);
    void IMegaSdBus.WritePcm(uint address, byte data, uint cycles) => _cd.PcmChip.Write(address, data, cycles);
    void IMegaSdBus.WriteUnused8(uint address, uint data) => m68k_unused_8_w(address, data);
    void IMegaSdBus.WriteUnused16(uint address, uint data) => m68k_unused_16_w(address, data);
    void IMegaSdBus.WriteUnusedZ80Bank(uint address, uint data) => zbank_unused_w(address, data);
    int IMegaSdBus.CdContextSize => Cdd.ContextSize;
    int IMegaSdBus.PcmContextSize => Pcm.ContextSize;
    int IMegaSdBus.SaveCdContext(Span<byte> state) => _cd.Drive.SaveContext(state);
    bool IMegaSdBus.CanLoadCdContext(ReadOnlySpan<byte> state) => _cd.Drive.CanLoadContext(state);
    int IMegaSdBus.LoadCdContext(Span<byte> state) => _cd.Drive.LoadContext(state);
    int IMegaSdBus.SavePcmContext(Span<byte> state) => _cd.PcmChip.SaveContext(state);
    bool IMegaSdBus.CanLoadPcmContext(ReadOnlySpan<byte> state) => _cd.PcmChip.CanLoadContext(state);
    int IMegaSdBus.LoadPcmContext(Span<byte> state) => _cd.PcmChip.LoadContext(state);

}
