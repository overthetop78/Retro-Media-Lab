namespace RetroMediaLab.Chips.Audio.YueXin.YX5200.Services;

public sealed partial class Yx5200
{
    private readonly CancellationToken _cancellation;
    private int _sampleRate;
    private readonly bool _requireChecksum;
}
