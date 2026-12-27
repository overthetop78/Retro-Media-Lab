namespace RetroMediaLab.Chips.Controllers.Fujitsu.MCE;
public sealed partial class Mce
{
    public void Reset() => _graphicsState.Cycles = 0;
}
