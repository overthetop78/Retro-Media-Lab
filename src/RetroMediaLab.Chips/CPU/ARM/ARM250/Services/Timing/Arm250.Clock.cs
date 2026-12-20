using Arm250Constants = RetroMediaLab.Chips.CPU.ARM.ARM250.Constants.Arm250Constants;

namespace RetroMediaLab.Chips.CPU.ARM.ARM250.Services;

public sealed partial class Arm250
{
    private byte _videoControl;
    private long _videoPhase;
    private int _videoClockHz = Arm250Constants.ReferenceClockHz;
    public byte VideoControl => _videoControl;
    public int VideoClockHz => _videoClockHz;
    public bool ReservedVideoClock => (_videoControl & 0x0c) == 0x0c;
    public bool VerticalSyncPositive => (_videoControl & 2) == 0;
    public bool HorizontalSyncPositive => (_videoControl & 1) == 0;

    /// <summary>VC[3:2] selects the clock; VC[1:0] controls sync polarity (Acorn TRM table 1.7).</summary>
    public void WriteVideoControl(byte value)
    {
        _videoControl = value;
        switch ((value >> 2) & 3)
        {
            case 0: _videoClockHz = Arm250Constants.ReferenceClockHz; break;
            case 1: _videoClockHz = Arm250Constants.VgaClockHz; break;
            case 2: _videoClockHz = Arm250Constants.HighVideoClockHz; break;
            // Reserved selection: retain the prior effective clock, without inventing a frequency.
        }
    }

    /// <summary>Advance from a 24 MHz motherboard reference, preserving the fractional clock phase.</summary>
    public void AdvanceVideo(int referenceTicks)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(referenceTicks);
        long clocks = _videoPhase + (long)referenceTicks * _videoClockHz;
        _videoPhase = clocks % Arm250Constants.ReferenceClockHz;
        long whole = clocks / Arm250Constants.ReferenceClockHz;
        while (whole > int.MaxValue / 4)
        {
            _video.AdvanceMasterClocks(int.MaxValue / 4);
            whole -= int.MaxValue / 4;
        }
        if (whole != 0) _video.AdvanceMasterClocks((int)whole);
    }
}
