namespace RetroMediaLab.Chips.Audio.Common.Resampling;

public sealed partial class BandLimitedBuffer
{
    private readonly int[] _left;
    private readonly int[] _right;
    private ulong _factor = DefaultRateFactor;
    private ulong _offset;
    private int _integratorLeft;
    private int _integratorRight;
}
