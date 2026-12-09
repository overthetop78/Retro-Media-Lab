namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private ulong _divisionCompletesAt;
    private uint _divisionQuotient, _divisionRemainder;
    private bool _divisionOverflow;

    private void AdvanceDivision()
    {
        if (_divisionCompletesAt == 0 || Ticks < _divisionCompletesAt) return;
        SetIo32(0x104, _divisionQuotient); SetIo32(0x114, _divisionQuotient);
        SetIo32(0x110, _divisionRemainder); SetIo32(0x118, _divisionRemainder);
        SetIo32(0x11c, _divisionQuotient);
        _divisionCompletesAt = 0;
        if (_divisionOverflow && (_io[0x10b] & 1) == 0)
        {
            _io[0x10b] |= 1;
            if ((_io[0x10b] & 2) != 0) UpdateInterrupt();
        }
    }

    private ulong NextDivisionEvent(ulong next) => _divisionCompletesAt == 0
        ? next : Math.Min(next, _divisionCompletesAt);

    private bool WaitForDivision()
    {
        uint generation = _signalGeneration;
        Cpu.SynchronizeBusClock();
        if (generation != _signalGeneration) return false;
        if (_divisionCompletesAt == 0) return true;
        SynchronizePeripherals();
        if (generation != _signalGeneration) return false;
        while (_divisionCompletesAt > Ticks)
        {
            Cpu.Idle((int)Math.Min(int.MaxValue, _divisionCompletesAt - Ticks));
            if (generation != _signalGeneration) return false;
        }
        AdvanceDivision();
        return generation == _signalGeneration;
    }
}
