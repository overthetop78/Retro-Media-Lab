using System.Diagnostics;
using static RetroMediaLab.Chips.Controllers.Sega.Holly.Holly;

namespace RetroMediaLab.Chips.Controllers.Sega.Holly;

public sealed unsafe partial class HollyG1Port
{
    internal bool FastLoad { get; set; }
    private uint TransferLength => _holly.SB_GDLEN == 0 ? MaximumDmaLength
        : (_holly.SB_GDLEN + DmaAlignmentMask) & ~DmaAlignmentMask;
    private uint TransferredBytes => _holly.SB_GDLEND
        + ((_holly.SB_GDSTARD - _holly.SB_GDSTAR) & DmaAlignmentMask);
    private int DmaTicks()
    {
        if ((_holly.SB_GDST & 1) == 0) return 0;
        if (FastLoad) return FastLoadCycles;
        uint length = TransferLength;
        uint completed = TransferredBytes;
        if (completed >= length) return 0;
        return length - completed > DmaBlockSize
            ? (int)_holly.CyclesForTransfer(DmaBlockSize, LegacyMediaBytesPerSecond)
            : (int)_holly.CyclesForTransfer(Math.Min(DmaBlockSize, length - completed), LegacyBufferBytesPerSecond);
    }

    private int ServiceDma()
    {
        var device = Device;
        if ((_holly.SB_GDST & 1) == 0 || (_holly.SB_GDEN & 1) == 0 || device is null
            || (!device.HasPendingSectors && device.BufferedDmaBytes == 0)) return 0;
        uint source = _holly.SB_GDSTARD;
        uint total = TransferLength;
        uint completed = TransferredBytes;
        if (_holly.SB_GDLEN > MaximumDmaLength)
        {
            Trace.TraceWarning(InvalidLength);
            return 0;
        }
        if (completed >= total) return 0;
        if (_holly.SB_GDDIR != 1)
        {
            Trace.TraceWarning(string.Format(ReverseTransfer, source));
            return 0;
        }
        uint length = total - completed;
        if (!device.HasPendingSectors) length = Math.Min(length, device.BufferedDmaBytes);
        length = Math.Min(length, DmaBlockSize);
        uint dmaOperation = _holly.Host.Read32WithoutMmu(DmaOperationAddress);
        if ((dmaOperation & DmaOperationMask) != DmaOperationValue)
            Trace.TraceInformation(string.Format(InvalidOperation, dmaOperation));
        if (length == 0) Trace.TraceInformation(string.Format(EmptyTransfer, length));
        uint transferred = 0;
        IHollyHost host = _holly.Host;
        bool invalidResponse = false;
        while (length != 0)
        {
            ReadOnlySpan<byte> data = device.ReadDma(length);
            if (data.IsEmpty) break;
            uint size = (uint)data.Length;
            if (size > length)
            {
                Trace.TraceWarning(string.Format(InvalidResponseLength, size, length));
                invalidResponse = true;
                break;
            }
            fixed (byte* buffer = data)
                host.WriteBlockWithoutMmu(source, (uint*)buffer, size);
            source += size;
            length -= size;
            transferred += size;
        }
        if (!invalidResponse && !device.HasPendingSectors && device.BufferedDmaBytes == 0)
        {
            uint padding = (0u - completed - transferred) & DmaAlignmentMask;
            if (padding != 0)
            {
                byte* zeros = stackalloc byte[DmaBurstBytes];
                new Span<byte>(zeros, DmaBurstBytes).Clear();
                host.WriteBlockWithoutMmu(source, (uint*)zeros, padding);
                transferred += padding;
            }
        }
        completed += transferred;
        _holly.SB_GDLEND = completed & DmaCounterMask;
        _holly.SB_GDSTARD += transferred;
        if (completed == total)
        {
            _holly.SB_GDST = 0;
            _holly.Interrupts.RaiseInterrupt(HollyInterruptId.GdromDma);
        }
        if (!invalidResponse && !device.HasPendingSectors && device.BufferedDmaBytes == 0) device.CompleteDma();
        return invalidResponse ? 0 : DmaTicks();
    }

    private void StartDma(uint address, uint data)
    {
        if ((data & 1u) == 0 || (_holly.SB_GDEN & 1u) == 0 || (_holly.SB_GDST & 1u) != 0)
            return;
        _holly.SB_GDST = 1;
        _holly.SB_GDSTARD = _holly.SB_GDSTAR;
        _holly.SB_GDLEND = 0;
#if HOLLY_DMA_TRACE
        Debug.WriteLine(string.Format(StartTransfer, _holly.SB_GDSTAR, _holly.SB_GDLEN, Device?.CurrentReadFad));
#endif
        int ticks = DmaTicks();
        if (ticks < _holly.Host.ServiceQuantum) ticks = ServiceDma();
        if (ticks != 0) _holly.Host.Request(_schedulerId, ticks);
    }

    private void EnableDma(uint address, uint data)
    {
        _holly.SB_GDEN = data & 1;
        if (_holly.SB_GDEN == 0 && _holly.SB_GDST == 1)
        {
#if HOLLY_DMA_TRACE
            Debug.WriteLine(AbortedTransfer);
#endif
            _holly.SB_GDST = 0;
            _holly.Host.Request(_schedulerId, -1);
        }
    }
}
