using System.IO;
using System.Runtime.ExceptionServices;
using RetroMediaLab.Chips.Controllers.Sega.Maple;

namespace RetroMediaLab.Chips.Controllers.Sega.Holly;

public sealed partial class Holly : IDisposable
{
    private bool _initializationStarted;
    private bool _terminated;
    internal HollyInterruptController Interrupts { get; }
    public HollyG1Port G1 { get; }
    internal HollyG2Dma G2 { get; }
    internal HollyPvrDma PvrDma { get; }
    internal HollyMapleDma MapleDma { get; }

    public Holly(IHollyHost host, IHollyPvrDevice graphics, IMapleBus maple)
    {
        ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(graphics);
        ArgumentNullException.ThrowIfNull(maple);
        Host = host;
        Graphics = graphics;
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
            graphics.BindTextureAccessModes(Registers.Registers, (int)((SB_LMMODE0_addr - SB_BASE) / sizeof(uint)));
            Host.BindExternalInterrupts(ExternalInterruptChanged, ClearMapleStart, MapleDma.VBlank);
            connected = true;
        }
        finally
        {
            if (!connected)
            {
                try { Host.BindExternalInterrupts(null, null, null); }
                finally { Graphics.UnbindTextureAccessModes(Registers.Registers); }
            }
        }
    }

    public void AttachG1Device(IHollyG1Device? device) => G1.Device = device;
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
    public void RestoreMapleDma(BinaryReader reader, int version) => MapleDma.Deserialize(reader, version);
}
