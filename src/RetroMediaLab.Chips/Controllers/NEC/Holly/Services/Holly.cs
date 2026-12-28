using RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2;
using System.IO;
using System.Runtime.ExceptionServices;

namespace RetroMediaLab.Chips.Controllers.NEC.Holly;

public sealed partial class Holly : IDisposable
{
    private readonly PvrGraphicsModule _graphicsModule;
#if RML_DYNAREC_COUNTERS
    internal Action<uint, uint>? ObserveResetWrite { get; set; }
#endif
    private bool _initializationStarted;
    private bool _terminated;
    internal HollyInterruptController Interrupts { get; }
    internal HollyG1Port G1 { get; }
    internal HollyG2Dma G2 { get; }
    internal HollyPvrDma PvrDma { get; }
    internal HollyMapleDma MapleDma { get; }

    public Holly(IHollyHost host, IHollyPvrDevice graphics, IHollyMapleBus maple)
    {
        ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(graphics);
        ArgumentNullException.ThrowIfNull(maple);
        Host = host;
        Graphics = graphics;
        _graphicsModule = graphics as PvrGraphicsModule ?? new PvrGraphicsModule();
        Maple = maple;
        Registers = new HollyRegisters(this);
        Interrupts = new HollyInterruptController(this);
        G1 = new HollyG1Port(this);
        G2 = new HollyG2Dma(this);
        PvrDma = new HollyPvrDma(this);
        MapleDma = new HollyMapleDma(this);
        bool connected = false;
        try
        {
            _graphicsModule.BindSignals(RaiseGraphicsInterrupt, ClearMapleStart, GraphicsVblankOutput);
            Host.BindExternalInterrupts(ExternalInterruptChanged);
            connected = true;
        }
        finally
        {
            if (!connected)
            {
                try { Host.BindExternalInterrupts(null); }
                finally { _graphicsModule.BindSignals(null, null, null); }
            }
        }
    }

    public void AttachG1Device(IHollyG1Device? device) => G1.Device = device;
    public uint ReadG1DeviceRegister(uint address, uint size)
        => G1.RequireDevice().ReadRegister(address, size);
    public void WriteG1DeviceRegister(uint address, uint data, uint size)
        => G1.RequireDevice().WriteRegister(address, data, size);
    public void ResetG1Device(bool hard) => G1.Reset(hard);
    public void SetGdRomCommandInterrupt(bool asserted)
    {
        if (asserted) Interrupts.RaiseInterrupt(HollyInterruptId.GdromCommand);
        else Interrupts.CancelInterrupt(HollyInterruptId.GdromCommand);
    }
    public void RaiseGdRomDmaInterrupt() => Interrupts.RaiseInterrupt(HollyInterruptId.GdromDma);
    public void ClearGdRomDmaInterrupt() => Interrupts.CancelInterrupt(HollyInterruptId.GdromDma);
    public void SetGdRomDmaStartAddress(uint address) => this.SB_GDSTARD = address;
    public void SetLevel2NormalInterruptMask(uint mask) => this.SB_IML2NRM = mask;
    public void CaptureMapleDma(BinaryWriter writer) => MapleDma.Serialize(writer);
    public void RestoreMapleDma(BinaryReader reader) => MapleDma.Deserialize(reader);
}
