using RetroMediaLab.Chips.IO.VLSI.VL86C410.Constants;
using RetroMediaLab.Chips.IO.VLSI.VL86C410.Contracts;

namespace RetroMediaLab.Chips.IO.VLSI.VL86C410.Services;

public sealed partial class Vl86C410
{
    public static Vl86C410PinDescription PinDescription { get; } = new(Vl86C410Constants.ControlPins);
}
