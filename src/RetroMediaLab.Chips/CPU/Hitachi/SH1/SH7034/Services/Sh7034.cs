using RetroMediaLab.Chips.CPU.Hitachi.SH1.Interfaces;
using RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Interfaces;
using RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Modules.Peripherals;
using RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Services;

public sealed partial class Sh7034<TBus> : ISh7034 where TBus : struct, ISh2Bus
{
    private readonly Sh7034Peripherals<TBus> _peripherals;

    public Sh7034(TBus externalBus, Func<bool> dmaRequest, Action clearExternalMemory)
    {
        _peripherals = new(externalBus, dmaRequest, clearExternalMemory, _cpu.SendInterrupt);
    }

    public ushort Iprb => _peripherals.Iprb;
    public bool DmaChannel0TransferActive => _peripherals.DmaChannel0TransferActive;
    public uint DmaChannel0Destination => _peripherals.DmaChannel0Destination;
    public ushort DmaChannel0WordCount => _peripherals.DmaChannel0WordCount;
    public void CompleteDmaChannel0Transfer() => _peripherals.CompleteDmaChannel0Transfer();
    public void Initialize() => _peripherals.Initialize();
    public void ExecuteDma(int cycles) => _peripherals.ExecuteDma(cycles);
    public void RunOnchipCycles(int cycles, ISerialDevice device) => _peripherals.RunOnchipCycles(cycles, device);
    public void SetOutputEnableFallingEdge() => _peripherals.SetOutputEnableFallingEdge();
    public void SetStart(bool state) => _peripherals.SetStart(state);
    public void AssertTioca(int channel) => _peripherals.AssertTioca(channel);
    public void AssertTiocb(int channel) => _peripherals.AssertTiocb(channel);
    public byte Read8(uint address) => _peripherals.Read8(address);
    public ushort Read16(uint address) => _peripherals.Read16(address);
    public uint Read32(uint address) => _peripherals.Read32(address);
    public void Write8(uint address, byte value) => _peripherals.Write8(address, value);
    public void Write16(uint address, ushort value) => _peripherals.Write16(address, value);
    public void Write32(uint address, uint value) => _peripherals.Write32(address, value);
}
