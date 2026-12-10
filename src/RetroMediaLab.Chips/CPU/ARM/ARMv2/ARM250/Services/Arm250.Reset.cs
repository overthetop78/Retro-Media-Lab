using C = RetroMediaLab.Chips.CPU.ARM.ARMv2.ARM250.Constants.Arm250Constants;

namespace RetroMediaLab.Chips.CPU.ARM.ARMv2.ARM250.Services;

public sealed partial class Arm250
{
    /// <summary>Reset after the motherboard bus has been connected; CPU reset fetches its vectors.</summary>
    public void Reset(bool cold)
    {
        ResetPeripherals(cold);
        Cpu.Reset();
    }

    public void ResetPeripherals(bool cold)
    {
        Ioc.Reset(cold);
        Memory.Reset(cold);
        if (cold)
        {
            Video.Reset();
            _videoControl = 0;
            _videoPhase = 0;
            _videoClockHz = C.ReferenceClockHz;
        }
    }
}
