namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private int _externalLevel;
    private bool _externalIrlInputs, _selectedExternalInterrupt, _resolvedExternalInterrupt;

    private int _externalVector;

    public void SetIrlInputs(byte pins)
    {
        int level = 15 - (pins & 15);
        int vector = level == 0 ? 0 : 64 + (level >> 1);
        if (_externalIrlInputs && _externalLevel == level && _externalVector == vector) return;
        _externalIrlInputs = true; _externalLevel = level; _externalVector = vector; UpdateInterrupt();
    }

    public void SetExternalInterrupt(int level, int vector)
    {
        if (!_externalIrlInputs && _externalLevel == level && _externalVector == vector) return;
        _externalIrlInputs = false;
        _externalLevel = level; _externalVector = vector; UpdateInterrupt();
    }
}
