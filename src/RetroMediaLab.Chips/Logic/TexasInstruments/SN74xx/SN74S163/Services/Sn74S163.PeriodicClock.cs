using Sn74S163Constants = RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74S163.Constants.Sn74S163Constants;

namespace RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74S163.Services;

public sealed partial class Sn74S163
{
    /// <summary>Capture a represented periodic input interval, ending at its last rising edge.</summary>
    /// <remarks>The caller bounds the interval before every unrepresented observation
    /// or input change. Every receiver captures before any resolves the shared edge;
    /// final pin notifications and the falling edge use the ordinary paths.
    /// As for CaptureRisingClock, the owner guarantees CLK low and no pending capture.</remarks>
    internal void CaptureClockPeriods(int periods, Sn74S163PeriodicInputs inputs, long originClock)
    {
        var capture = inputs.Capture(_count, _inputClockCount, originClock, periods);
        var total = checked(_inputClockCount + periods);
        _count = (byte)(capture & Sn74S163Constants.CounterMask);
        _capturedCount = (byte)((capture >> Sn74S163Constants.PeriodicCountShift) & Sn74S163Constants.CounterMask);
        _clearHigh = (capture & (Sn74S163Constants.ClearHigh << Sn74S163Constants.PeriodicInputShift)) != 0;
        _loadHigh = (capture & (Sn74S163Constants.LoadHigh << Sn74S163Constants.PeriodicInputShift)) != 0;
        _enableP = (capture & (Sn74S163Constants.EnableP << Sn74S163Constants.PeriodicInputShift)) != 0;
        _enableTMask = (capture & (Sn74S163Constants.EnableT << Sn74S163Constants.PeriodicInputShift)) != 0 ? Sn74S163Constants.CarryMask : (byte)0;
        _data = (byte)(capture >> (Sn74S163Constants.PeriodicInputShift + Sn74S163Constants.DataShift));
        _inputClockCount = total;
        _clockHigh = true;
        _clockPending = true;
    }
}
