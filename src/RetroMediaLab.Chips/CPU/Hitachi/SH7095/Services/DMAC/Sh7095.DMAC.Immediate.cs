using Sh7095Constants = RetroMediaLab.Chips.CPU.Hitachi.SH7095.Constants.Sh7095Constants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    /// <summary>Selects the existing timed DMA execution model at construction.</summary>
    public bool UseDmaTiming { get; init; } = true;
    /// <summary>Reports the destination range after an immediate transfer, before TE is asserted.</summary>
    public Action<uint, uint>? DmaWriteCompleted { get; set; }

    private readonly struct ImmediateDmaChannel(Sh7095 owner, int offset)
    {
        internal uint Source { get => owner.Io32(offset); set => owner.SetIo32(offset, value); }
        internal uint Destination { get => owner.Io32(offset + Sh7095Constants.DmaDestinationRegisterOffset); set => owner.SetIo32(offset + Sh7095Constants.DmaDestinationRegisterOffset, value); }
        internal uint Count { get => owner.Io32(offset + Sh7095Constants.DmaCountRegisterOffset); set => owner.SetIo32(offset + Sh7095Constants.DmaCountRegisterOffset, value); }
        internal uint Control { get => owner.Io32(offset + Sh7095Constants.DmaControlRegisterOffset); set => owner.SetIo32(offset + Sh7095Constants.DmaControlRegisterOffset, value); }
    }

    private void CompleteImmediateDma()
    {
        if (UseDmaTiming || _inDma || (_io[Sh7095Constants.DmaOperationLowByteOffset] & 7) != 1) return;
        _inDma = true;
        try
        {
            var first = new ImmediateDmaChannel(this, Sh7095Constants.DmaChannelRegisterBase);
            var second = new ImmediateDmaChannel(this, Sh7095Constants.DmaChannelRegisterBase + Sh7095Constants.DmaChannelRegisterStride);
            if ((first.Control & 3) == 1) TransferImmediateDma(first);
            if ((second.Control & 3) == 1) TransferImmediateDma(second);
        }
        finally
        {
            _inDma = false;
            UpdateInterrupt();
            if (!_executingCpu && _cpuTransition != CpuTransition.None) CompleteCpuTransition();
        }
    }

    // Transfer widths, increment rules and notification order retain the existing immediate path.
    private void TransferImmediateDma(ImmediateDmaChannel channel)
    {
        if ((channel.Control & 2) == 0)
        {
            int sourceIncrement;
            switch (channel.Control & 0x3000)
            {
                case 0x0000: sourceIncrement = 0; break;
                case 0x1000: sourceIncrement = 1; break;
                case 0x2000: sourceIncrement = -1; break;
                default: sourceIncrement = 0; break;
            }

            int destinationIncrement;
            switch (channel.Control & 0xC000)
            {
                case 0x0000: destinationIncrement = 0; break;
                case 0x4000: destinationIncrement = 1; break;
                case 0x8000: destinationIncrement = -1; break;
                default: destinationIncrement = 0; break;
            }

            uint index;
            switch ((channel.Control & 0x0C00) >> 10)
            {
                case 0:
                    for (index = 0; index < channel.Count; index++)
                    {
                        _external.Write8(channel.Destination, _external.Read8(channel.Source));
                        channel.Source += unchecked((uint)sourceIncrement);
                        channel.Destination += unchecked((uint)destinationIncrement);
                    }
                    channel.Count = 0;
                    break;
                case 1:
                    destinationIncrement *= 2;
                    sourceIncrement *= 2;
                    for (index = 0; index < channel.Count; index++)
                    {
                        _external.Write16(channel.Destination, _external.Read16(channel.Source));
                        channel.Source += unchecked((uint)sourceIncrement);
                        channel.Destination += unchecked((uint)destinationIncrement);
                    }
                    channel.Count = 0;
                    break;
                case 2:
                    destinationIncrement *= 4;
                    sourceIncrement *= 4;
                    for (index = 0; index < channel.Count; index++)
                    {
                        _external.Write32(channel.Destination, _external.Read32(channel.Source));
                        channel.Destination = unchecked(channel.Destination + (uint)destinationIncrement);
                        channel.Source = unchecked(channel.Source + (uint)sourceIncrement);
                    }
                    channel.Count = 0;
                    break;
                case 3:
                    destinationIncrement *= 4;
                    sourceIncrement *= 4;
                    for (index = 0; index < channel.Count; index += 4)
                    {
                        for (int word = 0; word < 4; word++)
                        {
                            _external.Write32(channel.Destination, _external.Read32(channel.Source));
                            channel.Destination += unchecked((uint)destinationIncrement);
                            channel.Source += unchecked((uint)sourceIncrement);
                        }
                    }
                    channel.Count = 0;
                    break;
                default:
                    index = 0;
                    break;
            }
            uint start = destinationIncrement < 0 ? channel.Destination : channel.Destination - index * (uint)destinationIncrement;
            DmaWriteCompleted?.Invoke(start, index * (uint)Math.Abs(destinationIncrement));
        }


        channel.Control |= 2;
    }
}
