using System.Diagnostics;
using static RetroMediaLab.Chips.Controllers.Sega.Holly.Holly;

namespace RetroMediaLab.Chips.Controllers.Sega.Holly;

public sealed unsafe partial class HollyG1Port
{
    internal bool FastLoad { get; set; }
    private int DmaTicks()
    {
        if ((_holly.SB_GDST & 1) == 0) return 0;
        if (FastLoad) return FastLoadCycles;
        uint length = _holly.SB_GDLEN == 0 ? MaximumDmaLength : _holly.SB_GDLEN;
        return length - _holly.SB_GDLEND > DmaBlockSize
            ? (int)_holly.CyclesForTransfer(DmaBlockSize, LegacyMediaBytesPerSecond)
            : (int)_holly.CyclesForTransfer(Math.Min(DmaBlockSize, length - _holly.SB_GDLEND), LegacyBufferBytesPerSecond);
    }

    private int ServiceDma()
    {
        var device = Device;
        if ((_holly.SB_GDST & 1) == 0 || (_holly.SB_GDEN & 1) == 0 || device is null
            || (!device.HasPendingSectors && device.BufferedDmaBytes == 0)) return 0;
        uint source = _holly.SB_GDSTARD;
        uint length = (_holly.SB_GDLEN == 0 ? MaximumDmaLength : _holly.SB_GDLEN) - _holly.SB_GDLEND;
        if ((_holly.SB_GDLEN & DmaAlignmentMask) != 0)
        {
            _holly.Host.Fail(InvalidLength);
            return 0;
        }
        if (!device.HasPendingSectors) length = Math.Min(length, device.BufferedDmaBytes);
        length = Math.Min(length, DmaBlockSize);
        uint dmaOperation = _holly.Host.Read32WithoutMmu(DmaOperationAddress);
        if ((dmaOperation & DmaOperationMask) != DmaOperationValue)
            Trace.TraceInformation(string.Format(InvalidOperation, dmaOperation));
        if (length == 0) Trace.TraceInformation(string.Format(EmptyTransfer, length));
        uint transferred = length;
        if (_holly.SB_GDDIR == 1)
        {
            while (length != 0)
            {
                ReadOnlySpan<byte> data = device.ReadDma(length);
                uint size = (uint)data.Length;
                fixed (byte* buffer = data)
                    _holly.Host.WriteBlockWithoutMmu(source, (uint*)buffer, size);
                source += size;
                length -= size;
            }
        }
        else Trace.TraceWarning(string.Format(ReverseTransfer, source));
        _holly.SB_GDLEND = (_holly.SB_GDLEND + transferred) & DmaCounterMask;
        _holly.SB_GDSTARD += transferred;
        if (_holly.SB_GDLEND == _holly.SB_GDLEN)
        {
            _holly.SB_GDST = 0;
            _holly.Interrupts.RaiseInterrupt(HollyInterruptId.GdromDma);
        }
        if (!device.HasPendingSectors && device.BufferedDmaBytes == 0) device.CompleteDma();
        return DmaTicks();
    }

    private void StartDma(uint address, uint data)
    {
        if ((data & 1u) == 0 || (_holly.SB_GDEN & 1u) == 0 || (_holly.SB_GDST & 1u) != 0)
            return;
        _holly.SB_GDST = 1;
        _holly.SB_GDSTARD = _holly.SB_GDSTAR;
        _holly.SB_GDLEND = 0;
        Debug.WriteLine(string.Format(StartTransfer, _holly.SB_GDSTAR, _holly.SB_GDLEN, Device?.CurrentReadFad));
        int ticks = DmaTicks();
        if (ticks < _holly.Host.ServiceQuantum) ticks = ServiceDma();
        if (ticks != 0) _holly.Host.Request(_schedulerId, ticks);
    }

    private void EnableDma(uint address, uint data)
    {
        _holly.SB_GDEN = data & 1;
        if (_holly.SB_GDEN == 0 && _holly.SB_GDST == 1)
        {
            Debug.WriteLine(AbortedTransfer);
            _holly.SB_GDST = 0;
            _holly.Host.Request(_schedulerId, -1);
        }
    }
}
