using RetroMediaLab.Chips.Common.Memory;
using RetroMediaLab.Chips.Common.Registers;
using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Controllers.Sega.MCE;
public sealed partial class MceGraphics
{
    private readonly IMceGraphicsBus _bus;
    private readonly MceGraphicsState gfx;
    private readonly BytePageMap word_ram;
    private readonly byte[] word_ram_2M;
    private Register16[] scd_regs => _bus.Registers;
    private ref Register16 cdc_dac => ref _bus.CdcDataAddress;
    private ArrayPointer<byte> cdc_ram => new(_bus.CdcRam);
    private int sub_cycles { get => _bus.SubCycles; set => _bus.SubCycles = value; }
    private uint sub_stopped { get => _bus.SubStopped; set => _bus.SubStopped = value; }
    private byte pending { get => _bus.PendingInterrupts; set => _bus.PendingInterrupts = value; }
    public uint Cycles { get => gfx.cycles; set => gfx.cycles = value; }

    public MceGraphics(IMceGraphicsBus bus)
    {
        _bus = bus;
        word_ram = new(bus.WordRam);
        word_ram_2M = bus.WordRam2M;
        gfx = new(word_ram_2M);
    }

    private void s68k_update_irq(uint mask) => _bus.UpdateSubIrq(mask);
}
