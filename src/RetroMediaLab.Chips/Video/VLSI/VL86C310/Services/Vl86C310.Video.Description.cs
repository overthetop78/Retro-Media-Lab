using RetroMediaLab.Chips.Video.VLSI.VL86C310.Constants;
using RetroMediaLab.Chips.Video.VLSI.VL86C310.Contracts;

namespace RetroMediaLab.Chips.Video.VLSI.VL86C310.Services;

public sealed partial class Vl86C310
{
    public static Vl86C310VideoDescription VideoDescription { get; } = new(
        Vl86C310Constants.DefaultWidth, Vl86C310Constants.DefaultHeight, Vl86C310Constants.PixelBytes);
}
