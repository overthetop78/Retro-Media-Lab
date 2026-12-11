using RetroMediaLab.Chips.Common.Memory;
using RetroMediaLab.Chips.Common.Registers;
using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Controllers.Sanyo.LC8951;
public sealed partial class Lc8951
{
    private readonly ILc8951Bus _bus;
    private readonly Action<uint> pcm_ram_dma_w, prg_ram_dma_w, word_ram_0_dma_w, word_ram_1_dma_w, word_ram_2M_dma_w;
    private Register16[] scd_regs => _bus.Registers;
    private byte hardware_type => _bus.HardwareType;
    private byte pending { get => _bus.PendingInterrupts; set => _bus.PendingInterrupts = value; }
    private int sub_cycles { get => _bus.SubCycles; set => _bus.SubCycles = value; }
    private uint sub_stopped { get => _bus.SubStopped; set => _bus.SubStopped = value; }
    public ref Register16 DataAddress => ref cdc.dac;
    public byte AddressMask => cdc.ar_mask;
    public Memory<byte> Ram => cdc.ram;
    public Span<int> CycleCounters => cdc.cycles;
    public Action<uint>? ActiveDma { get => cdc.dma_w; set => cdc.dma_w = value; }
    public Action<uint>? HaltedDma { get => cdc.halted_dma_w; set => cdc.halted_dma_w = value; }
    public Action<uint> ProgramDmaCallback => prg_ram_dma_w;
    public Action<uint> WordRam2MDmaCallback => word_ram_2M_dma_w;

    public Lc8951(ILc8951Bus bus)
    {
        _bus = bus;
        pcm_ram_dma_w = bus.DmaPcm;
        prg_ram_dma_w = bus.DmaProgramRam;
        word_ram_0_dma_w = bus.DmaWordRam0;
        word_ram_1_dma_w = bus.DmaWordRam1;
        word_ram_2M_dma_w = bus.DmaWordRam2M;
    }

    public void Initialize() => cdc_init();
    public void Reset() => cdc_reset();
    public void InitializeDma() => cdc_dma_init();
    public void UpdateDma(uint cycles) => cdc_dma_update(cycles);
    public void UpdateDecoder(uint header) => cdc_decoder_update(header);
    public void WriteRegister(byte data) => cdc_reg_w(data);
    public byte ReadRegister() => cdc_reg_r();
    public ushort ReadHost(byte cpuAccess) => cdc_host_r(cpuAccess);
    private void s68k_update_irq(uint mask) => _bus.UpdateSubIrq(mask);
    private static void CopyMemory(ArrayPointer<byte> destination, ArrayPointer<byte> source, int length) => source.Bytes(length).CopyTo(destination.Bytes(length));
}
