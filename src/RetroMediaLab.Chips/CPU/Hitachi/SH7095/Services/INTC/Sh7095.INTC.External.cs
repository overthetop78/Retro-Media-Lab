namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private int _externalLevel;

    private int _externalVector;

    public void SetExternalInterrupt(int level, int vector)
    {
        if (_externalLevel == level && _externalVector == vector) return;
        _externalLevel = level; _externalVector = vector; UpdateInterrupt();
    }
}
