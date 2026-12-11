using RetroMediaLab.Chips.Common.Memory;
using RetroMediaLab.Chips.Common.Registers;
using System.Buffers.Binary;
using RetroMediaLab.Chips.Common.Diagnostics;

namespace RetroMediaLab.Chips.Controllers.Sanyo.LC8951;
public sealed partial class Lc8951
{
    private readonly ILc8951Bus _bus;
    private readonly int _clockFrequency;
    private int sub_cycles => _bus.CurrentCycle;
    public ref Register16 DataAddress => ref cdc.dac;
    public Memory<byte> Ram => cdc.ram;
    public Span<int> CycleCounters => cdc.cycles;
    public Action<uint>? ActiveDma { get => cdc.dma_w; set => cdc.dma_w = value; }
    public Action<uint>? HaltedDma { get => cdc.halted_dma_w; set => cdc.halted_dma_w = value; }

    public Lc8951(ILc8951Bus bus, Lc8951Profile profile = Lc8951Profile.Lc8951)
    {
        if (bus is null) throw new ChipException(ChipError.InvalidConfiguration, Lc8951Diagnostics.Lc8951, nameof(bus));
        if (profile is not (Lc8951Profile.Lc8951 or Lc8951Profile.Lc89515))
            throw new ChipException(ChipError.InvalidConfiguration, Lc8951Diagnostics.Lc8951, nameof(profile), profile);
        _bus = bus;
        if (bus.ClockFrequency <= 0)
            throw new ChipException(ChipError.InvalidConfiguration, Lc8951Diagnostics.Lc8951, nameof(bus.ClockFrequency), bus.ClockFrequency);
        _clockFrequency = bus.ClockFrequency;
        Profile = profile;
    }

    public void Initialize() => cdc_init();
    public void Reset() => cdc_reset();
    public void InitializeDma() => cdc_dma_init();
    public void UpdateDma(uint cycles) => cdc_dma_update(cycles);
    public void UpdateDecoder(uint header)
    {
        if (_hostState is { BufferStopPending: true } host)
        {
            cdc.ctrl[Control0Index] &= Control0BufferWriteClear;
            host.BufferStopPending = false;
        }
        if ((cdc.ctrl[Control0Index] & Control0Decode) != 0)
            cdc_decoder_update(header, new BusSectorSource(_bus));
    }

    public void WriteRegister(byte address, byte data) => cdc_reg_w(address, data);
    public byte ReadRegister(byte address) => cdc_reg_r(address);
    private static void CopyMemory(ArrayPointer<byte> destination, ArrayPointer<byte> source, int length) => source.Bytes(length).CopyTo(destination.Bytes(length));
}
