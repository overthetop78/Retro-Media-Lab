using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Enums;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private readonly Sh7095ClockMode _clockMode;
    public Sh7095ClockMode ClockMode => _clockMode;
    public bool PllEnabled => _clockMode != Sh7095ClockMode.ExternalDirect;
    public int ClockPhaseDegrees => _clockMode == Sh7095ClockMode.ExternalPhaseShifted ? 90 : 0;

    private static Sh7095ClockMode ValidateClockMode(Sh7095ClockMode mode) => mode is
        Sh7095ClockMode.ExternalSynchronized or Sh7095ClockMode.ExternalPhaseShifted or Sh7095ClockMode.ExternalDirect
            ? mode : throw new ArgumentOutOfRangeException(nameof(mode));
}
