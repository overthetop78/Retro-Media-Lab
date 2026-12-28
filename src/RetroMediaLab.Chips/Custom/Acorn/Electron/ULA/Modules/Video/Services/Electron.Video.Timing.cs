using ElectronVideoTimingConstants = RetroMediaLab.Chips.Custom.Acorn.Electron.ULA.Constants.ElectronVideoTimingConstants;

namespace RetroMediaLab.Chips.Custom.Acorn.Electron.ULA.Services;

/// <summary>
/// Electron field counters and nominal digital sync. A picture contains two unequal fields;
/// the 20 ms RTC and vertical sync retain their phase across the field boundary.
/// </summary>
internal sealed partial class ElectronVideoTiming
{
    private int _line;
    private int _dot;

    private int _pictureClock;
    internal int PictureClock => _pictureClock;
    internal bool LongField => _pictureClock >= ElectronVideoTimingConstants.ShortFieldClocks;
    internal int FieldClock => _line * ElectronVideoTimingConstants.ClocksPerLine + _dot;
    internal int Line => _line;
    internal int Dot => _dot;
    private long _fields;
    internal long Fields => _fields;
    private bool _fieldEnded;
    internal bool FieldEnded => _fieldEnded;
    private bool _rtcEdge;
    internal bool RtcEdge => _rtcEdge;
    private bool _displayEndEdge;
    internal bool DisplayEndEdge => _displayEndEdge;
    internal bool HorizontalSync => _dot >= ElectronVideoTimingConstants.HorizontalSyncStart && _dot < ElectronVideoTimingConstants.HorizontalSyncEnd;
    internal bool CompositeSync
    {
        get
        {
            var phase = _pictureClock % ElectronVideoTimingConstants.RtcPeriod;
            return HorizontalSync || (phase >= ElectronVideoTimingConstants.VerticalSyncFirstEdge
                && phase < ElectronVideoTimingConstants.VerticalSyncFirstEdge + ElectronVideoTimingConstants.VerticalSyncLength);
        }
    }

    internal void Reset()
    {
        _line = _dot = _pictureClock = 0;
        _fields = 0;
        _fieldEnded = _rtcEdge = _displayEndEdge = false;
    }

    internal void Tick(bool spaced) => Advance(1, spaced);

    // All IRQ and field edges are divisible by eight. Batching the CPU reference period
    // preserves those edges without executing eight equivalent counter updates.
    internal void TickCpuClock(bool spaced) => Advance(ElectronVideoTimingConstants.MasterClocksPerCpuClock, spaced);

    private void Advance(int clocks, bool spaced)
    {
        var previous = _pictureClock;
        var next = previous + clocks;
        var displayEnd = spaced ? ElectronVideoTimingConstants.TextDisplayEnd : ElectronVideoTimingConstants.GraphicsDisplayEnd;
        _rtcEdge = (previous < ElectronVideoTimingConstants.RtcFirstEdge && next >= ElectronVideoTimingConstants.RtcFirstEdge)
            || (previous < ElectronVideoTimingConstants.RtcFirstEdge + ElectronVideoTimingConstants.RtcPeriod && next >= ElectronVideoTimingConstants.RtcFirstEdge + ElectronVideoTimingConstants.RtcPeriod);
        _displayEndEdge = (previous < displayEnd && next >= displayEnd)
            || (previous < displayEnd + ElectronVideoTimingConstants.ShortFieldClocks && next >= displayEnd + ElectronVideoTimingConstants.ShortFieldClocks);
        _fieldEnded = (previous < ElectronVideoTimingConstants.ShortFieldClocks && next >= ElectronVideoTimingConstants.ShortFieldClocks) || next >= ElectronVideoTimingConstants.PictureClocks;
        _dot += clocks;
        if (_dot >= ElectronVideoTimingConstants.ClocksPerLine)
        {
            _dot -= ElectronVideoTimingConstants.ClocksPerLine;
            _line++;
        }
        if (_fieldEnded)
        {
            _line = 0;
            _fields++;
        }
        _pictureClock = next >= ElectronVideoTimingConstants.PictureClocks ? next - ElectronVideoTimingConstants.PictureClocks : next;
    }

}
