using RetroMediaLab.Chips.Audio.YueXin.YX5200.Contracts;

namespace RetroMediaLab.Chips.Audio.YueXin.YX5200.Services;

public sealed partial class Yx5200
{
    private static class Yx5200InputKeysTables
    {
        internal static readonly Yx5200MediaDevice[] DeviceOrder =
            [Yx5200MediaDevice.Usb, Yx5200MediaDevice.Sd, Yx5200MediaDevice.Flash];

        // Exact contact resistances from the V1.6 schematic, not ADC thresholds.
        internal static readonly int[] Resistances = [220000, 100000, 51000, 33000, 24000, 15000, 9100, 6200, 3000, 0];
    }
}
