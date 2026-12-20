using DreamcastBoard = RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.DreamcastEmulator;
using HollyChip = RetroMediaLab.Chips.Controllers.NEC.Holly.Holly;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;
using System.Runtime.CompilerServices;
using RetroMediaLab.Chips.Audio.Yamaha.AICA;
using RetroMediaLab.Chips.Common.Memory;
using RetroMediaLab.Chips.Common.Timing;
using RetroMediaLab.Network.Interfaces;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Bba;
using RetroMediaLab.Chips.Controllers.NEC.Holly;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Holly;

internal sealed unsafe class DreamcastHollyHost(Sh4Machine sh4, AicaMachine aica, Action requestReset) : IHollyHost
{
    private readonly Sh4FirmwareMemory _memory = sh4.MemoryAccess;
    public IHollyCpuDma Dma { get; } = new CpuDmaPort(sh4.DmaPort);
    public byte* Ram => (byte*)Unsafe.AsPointer(ref sh4.MainRamRegion[0]);
    public uint RamSize => sh4.Platform.RamSize;
    public uint RamMask => sh4.Platform.RamMask;
    public uint Frequency => Sh4Machine.MainClock;
    public int ServiceQuantum => Sh4Machine.PeripheralServiceQuantum;
    public bool HasSecondaryInterruptBank => sh4.Platform.System == Sh4PlatformSystem.Naomi2;
    public uint Read32WithoutMmu(uint address) => _memory.Read32WithoutMmu(address);
    public byte* GetMemoryPointer(uint address, uint size) => _memory.GetMemoryPointer(address, size);
    public void CopyBlockWithoutMmu(uint destination, uint source, uint size) =>
        _memory.CopyBlockWithoutMmu(destination, source, size);
    public void WriteBlockWithoutMmu(uint address, uint* source, uint size) =>
        _memory.WriteBlockWithoutMmu(address, source, size);
    public int Register(int tag, ChipSchedulerCallback callback) => sh4.RegisterPeripheralEvent(tag, callback);
    public void Request(int id, int cycles) => sh4.RequestPeripheralEvent(id, cycles);
    public void Unregister(int id) => sh4.UnregisterPeripheralEvent(id);
    public void SetPending(HollyInterruptLevel level, bool pending) => sh4.SetExternalInterrupt((int)level, pending);
    public void RequestReset() => requestReset();
    public void Verify(bool condition) => Sh4Machine.Verify(condition);
    public void Fail(string message) => Sh4Machine.Die(message);
    public void InitializeSystemPorts() => DreamcastNetwork.Modem.Initialize();
    public void ResetSystemPorts(bool hard)
    {
        DreamcastNetwork.ResetBroadbandAdapter(hard);
        DreamcastNetwork.Modem.Reset();
    }
    public void TerminateSystemPorts()
    {
        DreamcastNetwork.TerminateBroadbandAdapter();
        DreamcastNetwork.Modem.Terminate();
    }
    public void BindSoundInterrupt(Action<bool>? callback) => aica.MainInterruptChanged = callback;
    public void SynchronizeExternalInterrupts() => aica.SynchronizeMainInterrupt();

    private Action<HollyInterruptId, bool, bool>? _externalInterrupts;

    public void BindExternalInterrupts(Action<HollyInterruptId, bool, bool>? callback)
    {
        _externalInterrupts = callback;
        DreamcastNetwork.PciInterruptChanged = callback is null ? null : OnPciInterrupt;
        DreamcastNetwork.ExpansionInterruptChanged = callback is null ? null : OnExpansionInterrupt;
    }

    public void NotifyGraphicsVblank() =>
        RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple.MapleMachine.NotifyVBlank();

    private void OnPciInterrupt(bool asserted) => _externalInterrupts?.Invoke(HollyInterruptId.ExpPci, asserted, false);
    private void OnExpansionInterrupt(bool asserted) => _externalInterrupts?.Invoke(HollyInterruptId.Exp8Bit, asserted, false);

    private sealed class CpuDmaPort(Sh4DmaPort port) : IHollyCpuDma
    {
        private readonly Sh4DmaPort _port = port;
        public uint[] Registers => _port.Registers;
        public int Channel2ScheduleId => _port.Channel2ScheduleId;
        public bool Channel2StopRequested
        {
            get => _port.Channel2StopRequested;
            set => _port.Channel2StopRequested = value;
        }
        public void BindChannel2Service(ChipSchedulerCallback? service) => _port.BindChannel2Service(service);
    }
}
