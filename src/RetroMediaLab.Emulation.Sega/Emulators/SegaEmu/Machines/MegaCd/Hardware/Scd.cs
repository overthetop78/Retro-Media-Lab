using RetroMediaLab.Chips.Common.Registers;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Buses;
using System.IO;
using RetroMediaLab.Chips.Common.Memory;
using RetroMediaLab.Chips.CPU.Motorola.M68000.Execution;
using RetroMediaLab.Chips.Controllers.Sanyo.LC8951;
using RetroMediaLab.Chips.Controllers.Sega.MCE;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaCd.Hardware.CD;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Media;
using Pcm = RetroMediaLab.Chips.Audio.Ricoh.RF5C164.Rf5c164;
using BlipBuffer = RetroMediaLab.Chips.Audio.Common.Resampling.BandLimitedBuffer;

using System.Runtime.InteropServices;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Cartridge;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaCd.Hardware;

internal interface IScdHost
{
    ref Cpu68000State MainState { get; }
    double MasterClock { get; }
    void RunMain(uint cycles);
    uint ReadMainBus8(uint address);
    uint ReadMainBus16(uint address);
    void WriteMainUnused8(uint address, uint data);
    void WriteMainUnused16(uint address, uint data);
    uint ReadZ80Unused(uint address);
    void WriteZ80Unused(uint address, uint data);
    void InitializeCdCartridge();
    int MdCartridgeContextSize { get; }
    int SaveMdCartridgeContext(Span<byte> state);
    int LoadMdCartridgeContext(ReadOnlySpan<byte> state);
    bool MegaSdEnabled { get; }
    void UpdateMegaSdCdda(uint samples);
    void SynchronizeSubCpu();
    void DetectMainPolling(uint mask);
    void SynchronizeMainPolling(uint mask);
}

internal sealed partial class Scd : ILc8951Bus, ICddBus, IMceBus, IDisposable
{
    public const uint MasterClock = 50_000_000;
    private readonly IScdHost _host;
    private readonly Cpu68000<MegaCdCpuBus> _cpu;
    private readonly Lc8951 _cdc;
    private readonly Mce _mce;
    private readonly Pcm _pcm;
    private readonly CdDrive _cdd;
    private readonly byte[] bootrom = new byte[0x20000], bram = new byte[0x2000];
    private byte[] prg_ram => _mce.ProgramRam;
    private byte[] word_ram_2M => _mce.WordRam2M;
    private byte[] _wordRam1M => _mce.WordRam1M;
    private Memory<byte>[] _wordPages => _mce.WordRam;
    private readonly BytePageMap word_ram;
    private Register16[] scd_regs => _mce.Registers;
    private readonly CartridgeMemoryBank[] memory_map, sub_memory_map;
    private readonly CartridgeZ80Bank[] zbank_memory_map;
    private uint cycles_per_line;
    private uint cd_cycles { get => _mce.ElapsedCycles; set => _mce.ElapsedCycles = value; }
    private int stopwatch { get => _mce.Stopwatch; set => _mce.Stopwatch = value; }
    private int timer { get => _mce.Timer; set => _mce.Timer = value; }
    private byte hardware_type, cd_boot;
    private byte pending { get => _mce.PendingInterrupts; set => _mce.PendingInterrupts = value; }
    private byte dmna { get => _mce.PendingDmna; set => _mce.PendingDmna = value; }
    private ref Cpu68000State main => ref _host.MainState;
    private ref Cpu68000State sub => ref _cpu.State;
    private double system_clock => _host.MasterClock;
    private ArrayPointer<int> cdc_cycles => new(_cdc.CycleCounters);
    private Action<uint>? cdc_dma { get => _cdc.ActiveDma; set => _cdc.ActiveDma = value; }
    private Action<uint>? cdc_halted_dma { get => _cdc.HaltedDma; set => _cdc.HaltedDma = value; }
    private uint drive_cycles { get => _cdd.Cycles; set => _cdd.Cycles = value; }
    private ArrayPointer<ushort> drive_fader => new(_cdd.Fader);
    private uint gfx_cycles { get => _mce.Cycles; set => _mce.Cycles = value; }

    public Cpu68000<MegaCdCpuBus> Cpu => _cpu;
    public Lc8951 DataController => _cdc;
    public CdDrive Drive => _cdd;
    public Mce Controller => _mce;
    public Pcm PcmChip => _pcm;
    public Register16[] Registers => scd_regs;
    internal CartridgeMemoryBank[] SubMemoryMap => sub_memory_map;
    public Memory<byte> BootRom => bootrom;
    public Memory<byte> ProgramRam => prg_ram;
    public Memory<byte> BackupRam => bram;
    public Memory<byte>[] WordRam => _wordPages;
    public byte[] WordRam2M => word_ram_2M;
    public byte Boot { get => cd_boot; set => cd_boot = value; }
    public byte HardwareType { get => hardware_type; set => hardware_type = value; }
    public byte PendingInterrupts { get => pending; set => pending = value; }
    public byte PendingDmna { get => dmna; set => dmna = value; }
    public uint Cycles { get => cd_cycles; set => cd_cycles = value; }
    public uint CyclesPerLine => cycles_per_line;
    public int Stopwatch { get => stopwatch; set => stopwatch = value; }

    public Scd(IScdHost host, CartridgeAddressSpace addressSpace, BlipBuffer pcmOutput, BlipBuffer cdOutput,
        Func<string, Stream?> openFile, CancellationToken cancellation, Lc8951Profile dataControllerProfile = Lc8951Profile.Lc8951)
    {
        _host = host; memory_map = addressSpace.Main; zbank_memory_map = addressSpace.Z80;
        sub_memory_map = new CartridgeMemoryBank[256];
        for (int i = 0; i < sub_memory_map.Length; i++) sub_memory_map[i] = new();
        _mce = new(this);
        word_ram = new(_wordPages);
        InitializeNativeMemoryDelegates();
        _cpu = Functions.CpuConfigurationFunctions.CreateSecondary(new(sub_memory_map, _host, level => _mce.AcknowledgeInterrupt((int)level), this));
        _pcm = new(pcmOutput, MachineClockRatios.Pcm); _cdc = new(this, dataControllerProfile);
        _cdd = new(this, cdOutput, cancellation);
        _cdcTransfers = [null, DmaPcm, DmaProgramRam, DmaWordRam0, DmaWordRam1, DmaWordRam2M];
    }
    public void Initialize() => scd_init();
    public void Reset(bool hard) => scd_reset(hard ? 1 : 0);
    public void Update(uint mainCycles) => scd_update(mainCycles);
    public void EndFrame(uint cycles) => scd_end_frame(cycles);
    public void SwitchWordRam(byte mode) => word_ram_switch(mode);

    private void m68k_run(uint cycles) => _host.RunMain(cycles);
    internal bool UseNative68000Blocks { get; set; }
    private void s68k_run(uint cycles) { if (UseNative68000Blocks) _cpu.RunNative(cycles); else if (_cpu.UseDynamicBlocks) _cpu.RunDynamic(cycles); else _cpu.Run(cycles); }
    private void s68k_pulse_wait(uint address, uint write) => _cpu.PulseWait(address, write != 0);
    private void s68k_pulse_reset() => _cpu.Reset();
    private void s68k_pulse_halt() => _cpu.Halt();
    private void s68k_update_irq(uint mask) => _cpu.SetIrq(mask == 0 ? 0u : (uint)(32 - System.Numerics.BitOperations.LeadingZeroCount(mask & 63)));
    private uint m68k_read_bus_8(uint address) => _host.ReadMainBus8(address);
    private uint m68k_read_bus_16(uint address) => _host.ReadMainBus16(address);
    private void m68k_unused_8_w(uint address, uint data) => _host.WriteMainUnused8(address, data);
    private void m68k_unused_16_w(uint address, uint data) => _host.WriteMainUnused16(address, data);
    private uint zbank_unused_r(uint address) => _host.ReadZ80Unused(address);
    private void zbank_unused_w(uint address, uint data) => _host.WriteZ80Unused(address, data);
    private void cd_cart_init() => _host.InitializeCdCartridge();
    private void cdc_reset() => _cdc.Reset();
    private void cdc_dma_init() => _cdc.InitializeDma();
    private void cdc_dma_update(uint cycles) => _cdc.UpdateDma(cycles);
    private void gfx_init() => _mce.Initialize();
    private void gfx_reset() => _mce.Reset();
    private void gfx_update(int cycles) => _mce.Update(cycles);
    private void cdd_reset() => _cdd.Reset();
    private void cdd_update() => _cdd.Update();
    private void cdd_process() => _cdd.ProcessCommand();
    private void pcm_reset() => _pcm.Reset();
    private byte pcm_read(uint address, uint cycles) => _pcm.Read(address, cycles);
    private void pcm_write(uint address, byte data, uint cycles) => _pcm.Write(address, data, cycles);
    private uint cell_ram_0_read8(uint address) => _mce.ReadCell0Byte(address);
    private uint cell_ram_0_read16(uint address) => _mce.ReadCell0Word(address);
    private uint cell_ram_1_read8(uint address) => _mce.ReadCell1Byte(address);
    private uint cell_ram_1_read16(uint address) => _mce.ReadCell1Word(address);
    private uint dot_ram_0_read8(uint address) => _mce.ReadDot0Byte(address);
    private uint dot_ram_0_read16(uint address) => _mce.ReadDot0Word(address);
    private uint dot_ram_1_read8(uint address) => _mce.ReadDot1Byte(address);
    private uint dot_ram_1_read16(uint address) => _mce.ReadDot1Word(address);
    private void cell_ram_0_write8(uint address, uint data) => _mce.WriteCell0Byte(address, data);
    private void cell_ram_0_write16(uint address, uint data) => _mce.WriteCell0Word(address, data);
    private void cell_ram_1_write8(uint address, uint data) => _mce.WriteCell1Byte(address, data);
    private void cell_ram_1_write16(uint address, uint data) => _mce.WriteCell1Word(address, data);
    private void dot_ram_0_write8(uint address, uint data) => _mce.WriteDot0Byte(address, data);
    private void dot_ram_0_write16(uint address, uint data) => _mce.WriteDot0Word(address, data);
    private void dot_ram_1_write8(uint address, uint data) => _mce.WriteDot1Byte(address, data);
    private void dot_ram_1_write16(uint address, uint data) => _mce.WriteDot1Word(address, data);
    private void ClearBackupRam() => Array.Clear(bram);
    private void ClearMainPolling() { main.poll_pc = main.poll_cycle = main.poll_detected = 0; }
    private void ClearSubPolling() { sub.poll_pc = sub.poll_cycle = sub.poll_detected = 0; }

    public int SubCycles { get => sub.cycles; set => sub.cycles = value; }
    public uint SubStopped { get => sub.stopped; set => sub.stopped = value; }
    public void UpdateSubIrq(uint mask) => _cpu.SetIrq(mask == 0 ? 0u : (uint)(32 - System.Numerics.BitOperations.LeadingZeroCount(mask & 63)));
    public void DmaPcm(uint length)
    {
        int source = _cdc.DataAddress.Word & 0x3fff;
        int destination = (scd_regs[0x0a >> 1].Word << 2) & 0xfff;
        scd_regs[0x0a >> 1].Word = unchecked((ushort)(scd_regs[0x0a >> 1].Word + (length >> 2)));
        _cdc.DataAddress.Word = unchecked((ushort)(_cdc.DataAddress.Word + length));
        while (length != 0)
        {
            int count = (int)Math.Min(length, (uint)(0x4000 - source));
            _pcm.WriteWaveRam(destination, _cdc.Ram.Span.Slice(source, count));
            destination = (destination + count) & 0xfff;
            source = 0;
            length -= (uint)count;
        }
    }
    public void DmaProgramRam(uint length) => _mce.DmaProgramRam(length);
    public void DmaWordRam0(uint length) => _mce.DmaWordRam0(length);
    public void DmaWordRam1(uint length) => _mce.DmaWordRam1(length);
    public void DmaWordRam2M(uint length) => _mce.DmaWordRam2M(length);
    public Memory<byte> CdcRam => _cdc.Ram;
    public ref Register16 CdcDataAddress => ref _cdc.DataAddress;
    public void ReadCdData(Span<byte> destination, Span<byte> subheader) => _cdd.ReadData(destination, subheader);
    public void UpdateDecoder(uint header) => _cdc.UpdateDecoder(header);
    public bool MegaSdEnabled => _host.MegaSdEnabled;
    public void UpdateMegaSdCdda(uint samples) => _host.UpdateMegaSdCdda(samples);
    public void Dispose()
    {
        try { _cdd.Dispose(); }
        finally
        {
            _cpu.Halt(); sub.cycle_end = 0;
            try { _cpu.Dispose(); }
            finally
            {
            foreach (CartridgeMemoryBank bank in sub_memory_map)
            { bank.Data = default; bank.read8 = bank.read16 = null; bank.write8 = bank.write16 = null; }
            foreach (CartridgeMemoryBank bank in memory_map)
            {
                if (MemoryMarshal.TryGetArray((ReadOnlyMemory<byte>)bank.Data, out ArraySegment<byte> segment) &&
                    (ReferenceEquals(segment.Array, bootrom) || ReferenceEquals(segment.Array, prg_ram) ||
                    ReferenceEquals(segment.Array, _wordRam1M) || ReferenceEquals(segment.Array, word_ram_2M))) bank.Data = default;
                if ((ReferenceEquals(bank.read8?.Target, this) || ReferenceEquals(bank.read8?.Target, _mce))) bank.read8 = null;
                if ((ReferenceEquals(bank.read16?.Target, this) || ReferenceEquals(bank.read16?.Target, _mce))) bank.read16 = null;
                if ((ReferenceEquals(bank.write8?.Target, this) || ReferenceEquals(bank.write8?.Target, _mce))) bank.write8 = null;
                if ((ReferenceEquals(bank.write16?.Target, this) || ReferenceEquals(bank.write16?.Target, _mce))) bank.write16 = null;
            }
            foreach (CartridgeZ80Bank bank in zbank_memory_map)
            {
                if (ReferenceEquals(bank.read?.Target, this)) bank.read = null;
                if (ReferenceEquals(bank.write?.Target, this)) bank.write = null;
            }
            }
        }
    }
}
