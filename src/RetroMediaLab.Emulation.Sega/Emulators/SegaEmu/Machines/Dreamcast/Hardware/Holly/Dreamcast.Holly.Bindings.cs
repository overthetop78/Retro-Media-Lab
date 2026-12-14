using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;
using System.Runtime.CompilerServices;
using RetroMediaLab.Chips.Audio.Yamaha.AICA;
using RetroMediaLab.Chips.Common.Memory;
using RetroMediaLab.Chips.Common.Timing;
using RetroMediaLab.Network.Interfaces;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Bba;
using RetroMediaLab.Chips.Controllers.Sega.Holly;
using RetroMediaLab.Chips.Video.NEC.PowerVr2;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Holly;

internal sealed unsafe class DreamcastHollyHost(Action requestReset) : IHollyHost
{
    private readonly Sh4FirmwareMemory _memory = Sh4Machine.MemoryAccess;
    public IHollyCpuDma Dma { get; } = new CpuDmaPort();
    public byte* Ram => (byte*)Unsafe.AsPointer(ref Sh4Machine.MainRamRegion[0]);
    public uint RamSize => Sh4Machine.Platform.RamSize;
    public uint RamMask => Sh4Machine.Platform.RamMask;
    public uint Frequency => Sh4Machine.MainClock;
    public int ServiceQuantum => Sh4Machine.PeripheralServiceQuantum;
    public bool HasSecondaryInterruptBank => Sh4Machine.Platform.System == Sh4PlatformSystem.Naomi2;
    public uint Read32WithoutMmu(uint address) => _memory.Read32WithoutMmu(address);
    public byte* GetMemoryPointer(uint address, uint size) => _memory.GetMemoryPointer(address, size);
    public void CopyBlockWithoutMmu(uint destination, uint source, uint size) =>
        _memory.CopyBlockWithoutMmu(destination, source, size);
    public void WriteBlockWithoutMmu(uint address, uint* source, uint size) =>
        _memory.WriteBlockWithoutMmu(address, source, size);
    public int Register(int tag, ChipSchedulerCallback callback) => Sh4Machine.RegisterPeripheralEvent(tag, callback);
    public void Request(int id, int cycles) => Sh4Machine.RequestPeripheralEvent(id, cycles);
    public void Unregister(int id) => Sh4Machine.UnregisterPeripheralEvent(id);
    public void SetPending(HollyInterruptLevel level, bool pending) => Sh4Machine.SetExternalInterrupt((int)level, pending);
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
    public void BindSoundInterrupt(Action<bool>? callback) => AicaInterface.MainInterruptChanged = callback;
    public void SynchronizeExternalInterrupts() => AicaInterface.SynchronizeMainInterrupt();

    private Action<HollyInterruptId, bool, bool>? _externalInterrupts;
    private Action? _inputLatch;
    private Action? _vblankOut;

    public void BindExternalInterrupts(
        Action<HollyInterruptId, bool, bool>? callback, Action? inputLatch, Action? vblankOut)
    {
        _externalInterrupts = callback;
        _inputLatch = inputLatch;
        _vblankOut = vblankOut;
        DreamcastNetwork.PciInterruptChanged = callback is null ? null : OnPciInterrupt;
        DreamcastNetwork.ExpansionInterruptChanged = callback is null ? null : OnExpansionInterrupt;
        PvrMachineLink.BindSignals(callback is null ? null : OnPvrInterrupt,
            callback is null ? null : OnInputLatch, callback is null ? null : OnVblankOut);
    }

    private void OnPciInterrupt(bool asserted) => _externalInterrupts?.Invoke(HollyInterruptId.ExpPci, asserted, false);
    private void OnExpansionInterrupt(bool asserted) => _externalInterrupts?.Invoke(HollyInterruptId.Exp8Bit, asserted, false);
    private void OnInputLatch() => _inputLatch?.Invoke();
    private void OnVblankOut()
    {
        _vblankOut?.Invoke();
        RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple.MapleMachine.NotifyVBlank();
    }

    private void OnPvrInterrupt(PvrInterrupt interrupt, bool secondary)
    {
        HollyInterruptId target = interrupt switch
        {
            PvrInterrupt.RenderDone => HollyInterruptId.RenderDone,
            PvrInterrupt.RenderDoneIsp => HollyInterruptId.RenderDoneIsp,
            PvrInterrupt.RenderDoneVd => HollyInterruptId.RenderDoneVd,
            PvrInterrupt.ScanInt1 => HollyInterruptId.ScanInt1,
            PvrInterrupt.ScanInt2 => HollyInterruptId.ScanInt2,
            PvrInterrupt.HBlank => HollyInterruptId.HBlank,
            PvrInterrupt.YuvDma => HollyInterruptId.YuvDma,
            PvrInterrupt.Opaque => HollyInterruptId.Opaque,
            PvrInterrupt.OpaqueMod => HollyInterruptId.OpaqueMod,
            PvrInterrupt.Trans => HollyInterruptId.Trans,
            PvrInterrupt.TransMod => HollyInterruptId.TransMod,
            PvrInterrupt.PunchThru => HollyInterruptId.PunchThru,
            PvrInterrupt.MatrNoMem => HollyInterruptId.MatrNoMem,
            _ => throw new ArgumentOutOfRangeException(nameof(interrupt))
        };
        _externalInterrupts?.Invoke(target, true, secondary);
    }

    private sealed class CpuDmaPort : IHollyCpuDma
    {
        private readonly Sh4DmaPort _port = Sh4Machine.DmaPort;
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

internal sealed unsafe class DreamcastHollyGpu : IHollyPvrDevice
{
    public void WriteTa(uint address, MemoryBurst32* data, uint count) => PvrMemory.TaWrite(address, data, count);
    public void SubmitSort(MemoryBurst32* data, uint count) => PowerVr2Ta.VertexData(data, count);
    public void WriteTexture32(uint address, uint value) => PvrMemory.Write32(address, value, internalWrite: false);
    public void BindTextureAccessModes(uint[] registers, int firstRegister) =>
        PvrMemory.BindTextureAccessModes(registers, firstRegister);
    public void UnbindTextureAccessModes(uint[] registers) => PvrMemory.UnbindTextureAccessModes(registers);
}
