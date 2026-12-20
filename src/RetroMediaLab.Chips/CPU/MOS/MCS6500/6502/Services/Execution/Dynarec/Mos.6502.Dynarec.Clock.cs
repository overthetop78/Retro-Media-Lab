using Cpu6502Constants = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Constants.Cpu6502Constants;
using Cpu6502CompilationConstants = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Constants.Cpu6502CompilationConstants;
using Phase = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Enums.Cpu6502BusPhase;

namespace RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services;

public partial class Cpu6502
{
    private bool _portableClockOpen;
    private bool _portableClockPublishes;
    private bool _portableClockRaised;

    private void BeginPortableClock(ushort address, bool writing, byte value, bool sync)
    {
        if (_portableSinglePhase)
            return;
        if (_portableClockOpen)
            throw new InvalidOperationException(Cpu6502CompilationConstants.ClockError);
        RequireCycleBoundary();
        _portableClockOpen = true;
        _portableClockPublishes = HasClockReceiver;
        if (!_portableClockPublishes)
            return;

        _clockCycleStart = checked(_cycles * _clockDivider);
        _clockResetCycle = false;
        _clockPresentOnly = true;
        try
        {
            if (writing)
            {
                if (cmos) WriteCmosCycle(address, value);
                else WriteNmosCycle(address, value);
            }
            else
            {
                if (cmos) ReadCmosCycle(address, out _, sync);
                else ReadNmosCycle(address, out _, sync);
            }
        }
        finally { _clockPresentOnly = false; }
        _clockPhaseAdvanced = false;
        _clockCyclePrepared = true;
        _portableClockRaised = true;
        if (_clockDivider == Cpu6502Constants.DirectClockDivider)
        {
            if (_samplesOverflow)
            {
                SampleOverflow();
                _clockOverflowSampled = true;
            }
            PublishDirectClock(true);
            _inputClockPhase = Cpu6502Constants.DirectClockDivider;
        }
        else
        {
            while (++_inputClockPhase < _clockDivider)
            {
                if (_inputClockPhase == Cpu6502Constants.AdvancedPhase2Start && _samplesOverflow)
                {
                    SampleOverflow();
                    _clockOverflowSampled = true;
                }
                AdvancedClockOutputsChanged?.Invoke(AdvancedPhase2High, AdvancedPhase4High);
            }
        }
    }

    private bool PreparePortableTransfer()
    {
        if (_portableSinglePhase || !_portableClockPublishes)
            return true;
        // Le préambule canonique est également rejoué à la complétion après
        // la présentation. RESET peut avoir changé pendant les fronts publiés.
        if (_samplesReset && ResetInputActive)
        {
            if (cmos) HoldCmosReset();
            else HoldNmosReset();
            _clockPhaseAdvanced = false;
            Tick();
            return false;
        }
        if (cmos)
        {
            if (_cmosPhase == Phase.Opcode)
                _cmosFlagsBefore = _p;
        }
        else if (_nmosPhase == Phase.Opcode)
        {
            _nmosFlagsBefore = _p;
        }
        return true;
    }

    private void FinishPortableClock()
    {
        if (!_portableClockOpen)
            return;
        try
        {
            if (_portableClockPublishes)
            {
                _inputClockPhase = 0;
                _clockCyclePrepared = false;
                if (_portableClockRaised)
                {
                    if (_clockDivider == Cpu6502Constants.DirectClockDivider)
                        PublishDirectClock(false);
                    else
                        AdvancedClockOutputsChanged?.Invoke(AdvancedPhase2High, AdvancedPhase4High);
                }
            }
        }
        finally
        {
            _portableClockOpen = false;
            _portableClockPublishes = false;
            _portableClockRaised = false;
        }
    }
}
