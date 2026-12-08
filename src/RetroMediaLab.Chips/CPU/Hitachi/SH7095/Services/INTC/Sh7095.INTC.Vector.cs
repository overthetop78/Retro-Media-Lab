using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Interfaces;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private int ResolveInterruptVector(int level, int vector)
    {
        _resolvedExternalInterrupt = _selectedExternalInterrupt && level == _externalLevel && vector == _externalVector;
        if (!_resolvedExternalInterrupt || !_externalIrlInputs) return vector;
        if ((_io[0xe1] & 1) == 0) return 64 + (level >> 1);
        if (_external is ISh7095InterruptVectorBus bus) return bus.FetchInterruptVector(level) & 0x7f;
        throw new InvalidOperationException("External interrupt vector bus is not connected.");
    }
}
