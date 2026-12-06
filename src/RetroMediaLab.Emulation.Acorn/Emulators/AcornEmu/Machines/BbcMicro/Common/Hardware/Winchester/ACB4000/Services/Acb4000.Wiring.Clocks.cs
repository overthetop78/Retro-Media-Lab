using B = RetroMediaLab.Chips.Controllers.Adaptec.AIC300.Constants.Aic300RegisterConstants;
using F = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000AicFirmwareConstants;
using R = RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Constants.Aic010RegisterConstants;
using S = RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Constants.Aic010SequencerConstants;
using Read = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000ReadSequencerConstants;
using Write = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000WriteSequencerConstants;
using BusTime = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000BusConstants;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Enums;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Services;

public sealed partial class Acb4000
{
    private readonly long _aicSystemHalfCyclesPerSecond;
    private readonly int _aicSystemEdgesPerTick;
    private readonly long _aicSystemEdgeRemainder;
    private readonly int _aicOwnerTicksPerSecond;
    private long _aicSystemClockFraction;
    private long _aicHostTimeFraction;

    /// <summary>Une cellule MFM représente un demi-cycle RD/REF ; RG/WG choisissent cette source.</summary>
    private void ClockReferenceCell()
    {
        if (!clockedTransfers) return;
        _aic.Clocks.SelectReference(_aic.Sequencer.ReadGate || _aic.Sequencer.WriteGate);
        _aic.AdvanceReferenceHalfCycles(1);
    }

    public void AdvanceIdleTicks(uint ticks)
    {
        if (!IsIdle) throw new InvalidOperationException();
        _aicSystemClockFraction += ticks * _aicSystemHalfCyclesPerSecond;
        var edges = Math.DivRem(_aicSystemClockFraction, _aicOwnerTicksPerSecond,
            out _aicSystemClockFraction);
        _aic.Clocks.SelectReference(false);
        _aic.Clocks.AdvanceSystemHalfCycles(edges);
    }

    private void TickAicSystemClock()
    {
        var edges = _aicSystemEdgesPerTick;
        _aicSystemClockFraction += _aicSystemEdgeRemainder;
        if (_aicSystemClockFraction >= _aicOwnerTicksPerSecond)
        {
            _aicSystemClockFraction -= _aicOwnerTicksPerSecond;
            edges++;
        }
        _aic.Clocks.SelectReference(_aic.Sequencer.ReadGate || _aic.Sequencer.WriteGate);
        _aic.AdvanceSystemHalfCycles(edges);
        if (_sequencerBuffer.HostArbitrationPending)
        {
            _aicHostTimeFraction += BusTime.NanosecondsPerSecond;
            var nanoseconds = Math.DivRem(_aicHostTimeFraction, _aicOwnerTicksPerSecond, out _aicHostTimeFraction);
            _sequencerBuffer.AdvanceHostInterfaceNanoseconds((uint)nanoseconds);
        }
    }

}
