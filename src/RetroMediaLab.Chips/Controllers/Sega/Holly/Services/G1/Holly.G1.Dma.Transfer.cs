using System.Diagnostics;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using static RetroMediaLab.Chips.Dreamcast.Holly.HollySystemBus;

namespace RetroMediaLab.Chips.Dreamcast.Holly;

internal static unsafe partial class HollyG1Port
{
    internal static bool FastLoad { get; set; }
    private static int DmaTicks()
    {
        if ((SB_GDST & 1) == 0) return 0;
        if (FastLoad) return FastLoadCycles;
        uint length = SB_GDLEN == 0 ? MaximumDmaLength : SB_GDLEN;
        return length - SB_GDLEND > DmaBlockSize
            ? (int)Sh4Scheduler.CyclesForTransfer(DmaBlockSize, LegacyMediaBytesPerSecond)
            : (int)Sh4Scheduler.CyclesForTransfer(Math.Min(DmaBlockSize, length - SB_GDLEND), LegacyBufferBytesPerSecond);
    }

    private static int ServiceDma()
    {
        var device = Device;
        if ((SB_GDST & 1) == 0 || (SB_GDEN & 1) == 0 || device is null
            || (!device.HasPendingSectors && device.BufferedDmaBytes == 0)) return 0;
        uint source = SB_GDSTARD;
        uint length = (SB_GDLEN == 0 ? MaximumDmaLength : SB_GDLEN) - SB_GDLEND;
        if ((SB_GDLEN & DmaAlignmentMask) != 0)
        {
            Sh4HostRuntime.Die(InvalidLength);
            return 0;
        }
        if (!device.HasPendingSectors) length = Math.Min(length, device.BufferedDmaBytes);
        length = Math.Min(length, DmaBlockSize);
        uint dmaOperation = Sh4DreamcastRuntime.AddressSpace.Read32WithoutMmu(DmaOperationAddress);
        if ((dmaOperation & DmaOperationMask) != DmaOperationValue)
            Trace.TraceInformation(string.Format(InvalidOperation, dmaOperation));
        if (length == 0) Trace.TraceInformation(string.Format(EmptyTransfer, length));
        uint transferred = length;
        if (SB_GDDIR == 1)
        {
            while (length != 0)
            {
                ReadOnlySpan<byte> data = device.ReadDma(length);
                uint size = (uint)data.Length;
                fixed (byte* buffer = data)
                    Sh4DreamcastRuntime.AddressSpace.WriteBlockWithoutMmu(source, (uint*)buffer, size);
                source += size;
                length -= size;
            }
        }
        else Trace.TraceWarning(string.Format(ReverseTransfer, source));
        SB_GDLEND = (SB_GDLEND + transferred) & DmaCounterMask;
        SB_GDSTARD += transferred;
        if (SB_GDLEND == SB_GDLEN)
        {
            SB_GDST = 0;
            HollyInterruptController.RaiseInterrupt(HollyInterruptId.GdromDma);
        }
        if (!device.HasPendingSectors && device.BufferedDmaBytes == 0) device.CompleteDma();
        return DmaTicks();
    }

    private static void StartDma(uint address, uint data)
    {
        if ((data & 1u) == 0 || (SB_GDEN & 1u) == 0 || (SB_GDST & 1u) != 0)
            return;
        SB_GDST = 1;
        SB_GDSTARD = SB_GDSTAR;
        SB_GDLEND = 0;
        Debug.WriteLine(string.Format(StartTransfer, SB_GDSTAR, SB_GDLEN, Device?.CurrentReadFad));
        int ticks = DmaTicks();
        if (ticks < Sh4Scheduler.TimeSlice) ticks = ServiceDma();
        if (ticks != 0) Sh4DreamcastRuntime.Scheduler.Request(_schedulerId, ticks);
    }

    private static void EnableDma(uint address, uint data)
    {
        SB_GDEN = data & 1;
        if (SB_GDEN == 0 && SB_GDST == 1)
        {
            Debug.WriteLine(AbortedTransfer);
            SB_GDST = 0;
            Sh4DreamcastRuntime.Scheduler.Request(_schedulerId, -1);
        }
    }
}
