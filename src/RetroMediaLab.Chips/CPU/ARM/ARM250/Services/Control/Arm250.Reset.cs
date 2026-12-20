using Arm250Constants = RetroMediaLab.Chips.CPU.ARM.ARM250.Constants.Arm250Constants;

namespace RetroMediaLab.Chips.CPU.ARM.ARM250.Services;

public sealed partial class Arm250
{
    /// <summary>Reset after the motherboard bus has been connected; CPU reset fetches its vectors.</summary>
    public void Reset(bool cold)
    {
        ResetPeripherals(cold);
        _cpu.Reset();
    }

    public void ResetPeripherals(bool cold)
    {
        _ioc.Reset(cold);
        _memory.Reset(cold);
        if (cold)
        {
            _video.Reset();
            _videoControl = 0;
            _videoPhase = 0;
            _videoClockHz = Arm250Constants.ReferenceClockHz;
        }
    }
}
