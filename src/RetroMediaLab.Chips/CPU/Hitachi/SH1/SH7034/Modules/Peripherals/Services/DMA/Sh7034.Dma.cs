using RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Contracts;
using static RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Contracts.Sh7034State;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Modules.Peripherals;
internal sealed partial class Sh7034Peripherals<TBus>
{
    private readonly DmaChannel[] _dmac = new DmaChannel[4];
    private ushort _dmaor;
    internal ref DmaChannel DmaChannel0 => ref _dmac[0];

    internal void SendDmaChannel0Interrupt() => sendInterrupt(72, (Iprc >> 12) & 0xF);
    public bool DmaChannel0TransferActive => (_dmac[0].Chcr & 3) == 1;
    public uint DmaChannel0Destination => _dmac[0].Dar;
    public ushort DmaChannel0WordCount => _dmac[0].Tcr;

    public void CompleteDmaChannel0Transfer()
    {
        ref DmaChannel channel = ref _dmac[0];
        channel.Chcr |= 2;
        if ((channel.Chcr & 4) != 0)
            SendDmaChannel0Interrupt();
    }

    private void InitializeDma(int channelIndex)
    {
        ref DmaChannel channel = ref _dmac[channelIndex];
        if ((_dmaor & 1) != 0 && (channel.Chcr & 1) != 0)
        {
            channel.IsActive = true;
            channel.Chcr &= 0xFFFD;
        }
    }
}
