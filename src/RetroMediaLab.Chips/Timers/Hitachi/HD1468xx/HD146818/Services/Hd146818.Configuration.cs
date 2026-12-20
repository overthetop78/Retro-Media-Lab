using RetroMediaLab.Chips.Timers.Hitachi.HD1468xx.HD146818.Constants;

namespace RetroMediaLab.Chips.Timers.Hitachi.HD1468xx.HD146818.Services;

public sealed partial class Hd146818
{
    public static int NonvolatileRamStart => Hd146818Constants.ConfigurationStart;

    public void ConfigureOscillator(byte dividerControl)
        => WriteRegister(Hd146818Constants.StatusA,
            (byte)((ReadRegister(Hd146818Constants.StatusA) & Hd146818Constants.LowNibble) | dividerControl));

    public bool TwentyFourHourClock
    {
        get => (ReadRegister(Hd146818Constants.StatusB) & Hd146818Constants.TwentyFourHour) != 0;
        set
        {
            var control = ReadRegister(Hd146818Constants.StatusB);
            WriteRegister(Hd146818Constants.StatusB, value
                ? (byte)(control | Hd146818Constants.TwentyFourHour)
                : (byte)(control & ~Hd146818Constants.TwentyFourHour));
        }
    }
}
