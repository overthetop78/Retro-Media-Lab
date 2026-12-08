namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private int _externalLevel;
    private bool _externalIrlInputs, _selectedExternalInterrupt, _resolvedExternalInterrupt;

    private int _externalVector;

    public void SetIrlInputs(byte pins)
    {
        int level = 15 - (pins & 15);
        _externalLevel = level; _externalVector = level == 0 ? 0 : 64 + (level >> 1);
        _externalIrlInputs = true; UpdateInterrupt();
    }

    public void SetExternalInterrupt(int level, int vector)
    {
        _externalIrlInputs = false;
        if (_externalLevel == level && _externalVector == vector) return;
        _externalLevel = level; _externalVector = vector; UpdateInterrupt();
    }
}
