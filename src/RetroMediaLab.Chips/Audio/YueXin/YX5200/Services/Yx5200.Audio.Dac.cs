namespace RetroMediaLab.Chips.Audio.YueXin.YX5200.Services;

public sealed partial class Yx5200
{
    private bool _dacEnabled;

    public bool DacHighImpedance => !_dacEnabled;
}
