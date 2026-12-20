using RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Interfaces;
using System.Numerics;
using RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74LS00.Contracts;
using RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74LS00.Services;
using RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN7438.Contracts;
using RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN7438.Services;
using RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74LS138.Contracts;
using RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74LS138.Services;
using RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74LS393.Contracts;
using RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74LS393.Services;
using RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74LS93.Contracts;
using RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74LS93.Services;
using RetroMediaLab.Chips.Logic.TexasInstruments.CD4000.CD4020B.Contracts;
using RetroMediaLab.Chips.Logic.TexasInstruments.CD4000.CD4020B.Services;
using RetroMediaLab.Chips.Logic.TexasInstruments.CD4000.CD4013B.Contracts;
using RetroMediaLab.Chips.Logic.TexasInstruments.CD4000.CD4013B.Services;
using SystemFloppyBoardConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.System5.Hardware.Floppy.Constants.SystemFloppyBoardConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.System5.Hardware.Floppy.Services;

/// <summary>Wires of Acorn 400,004 with external4 MHz (System5 LK2).
/// Components own all counters, phases and propagation. The controller is borrowed.</summary>
internal sealed partial class SystemFloppyBoard : IDisposable
{
    private readonly IIntel8271 _fdc;
    private readonly Sn74Ls00 _ic2 = new(Sn74Ls00Timing.Typical), _ic12 = new(Sn74Ls00Timing.Typical);
    private readonly Sn7438 _ic3 = new(Sn7438Timing.Typical), _ic5 = new(Sn7438Timing.Typical), _ic6 = new(Sn7438Timing.Typical);
    private readonly Sn74Ls138 _ic4 = new(Sn74Ls138Timing.Typical);
    private readonly Sn74Ls93 _ic7 = new(SystemFloppyBoardConstants.ControllerClock, SystemFloppyBoardConstants.ControllerClock / 2, 0, Sn74Ls93Timing.CalculatedTypical);
    private readonly Sn74Ls93 _ic14 = new(SystemFloppyBoardConstants.Clock4MHz, 0, 0, Sn74Ls93Timing.CalculatedTypical);
    private readonly Sn74Ls393 _ic8 = new(SystemFloppyBoardConstants.Clock4MHz, SystemFloppyBoardConstants.DividerSecondClock, 0, 0, Sn74Ls393Timing.CalculatedTypical);
    private readonly Cd4020B _ic9 = new(SystemFloppyBoardConstants.ReadyClock, 0, Cd4020BTiming.Typical5Volts);
    private readonly Cd4013B _ic10 = new(SystemFloppyBoardConstants.IndexClock, SystemFloppyBoardConstants.IndexClock, Cd4013BTiming.Typical5Volts),
        _ic11 = new(SystemFloppyBoardConstants.IndexClock, SystemFloppyBoardConstants.IndexClock, Cd4013BTiming.Typical5Volts);
    // Received deadlines of these physical packages and their drive connector. No polling of peers, input FIFO,
    // common emulator scheduler or additional oscillator is introduced here.
    private readonly long[] _deadlines = new long[SystemFloppyBoardConstants.LastPart + 1];
    private uint _activeParts;
    private SystemFloppyDrive? _driveTiming;
    private long _time, _next, _publishedNext;
    private int _nextPart;
    private bool _advancing, _disposed;
    private readonly bool _groupStableSeparator;
    private bool _groupDecoderDeadlines = true;

    // Reference transport for native comparisons; no hardware option is added.
    internal bool GroupDecoderDeadlines
    {
        get => _groupDecoderDeadlines;
        set
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_groupDecoderDeadlines == value) return;
            if (_advancing) throw new InvalidOperationException("Cannot replace decoder wiring during an advance.");
            _ic4.AdvanceTo(_time);
            _ic4.NextEventNanosecondsChanged = null;
            _ic4.NextOutputEventNanosecondsChanged = null;
            _groupDecoderDeadlines = value;
            if (value) _ic4.NextOutputEventNanosecondsChanged = next => RememberDeadline(SystemFloppyBoardConstants.Decode, next);
            else _ic4.NextEventNanosecondsChanged = next => RememberDeadline(SystemFloppyBoardConstants.Decode, next);
            RememberDeadline(SystemFloppyBoardConstants.Decode, value ? _ic4.NextOutputEventNanoseconds : _ic4.NextEventNanoseconds);
        }
    }

    internal SystemFloppyBoard(IIntel8271 controller, bool groupStableSeparator = true)
    {
        ArgumentNullException.ThrowIfNull(controller);
        if (controller.InputClockFrequency != SystemFloppyBoardConstants.ControllerClock || controller.ControllerClockFrequency != SystemFloppyBoardConstants.ControllerClock)
            throw new ArgumentException("This board clocks its 8271 from the physical 2 MHz divider output.", nameof(controller));
        _fdc = controller;
        _groupStableSeparator = groupStableSeparator;
        _ic2.NextEventNanosecondsChanged = next => RememberDeadline(SystemFloppyBoardConstants.Control, next);
        _ic3.NextEventNanosecondsChanged = next => RememberDeadline(SystemFloppyBoardConstants.Interrupt, next);
        _ic4.NextOutputEventNanosecondsChanged = next => RememberDeadline(SystemFloppyBoardConstants.Decode, next);
        _ic5.NextEventNanosecondsChanged = next => RememberDeadline(SystemFloppyBoardConstants.Drive, next);
        _ic6.NextEventNanosecondsChanged = next => RememberDeadline(SystemFloppyBoardConstants.Write, next);
        _ic7.NextOutputEventNanosecondsChanged = next => { if (!_separatorRestoring) RememberDeadline(SystemFloppyBoardConstants.Separator, next); };
        _ic8.NextOutputEventNanosecondsChanged = next => RememberDeadline(SystemFloppyBoardConstants.Divider, next);
        _ic9.NextEventNanosecondsChanged = next => RememberDeadline(SystemFloppyBoardConstants.Timeout, next);
        _ic10.NextEventNanosecondsChanged = next => RememberDeadline(SystemFloppyBoardConstants.Ready1, next);
        _ic11.NextEventNanosecondsChanged = next => RememberDeadline(SystemFloppyBoardConstants.Ready0, next);
        _ic12.NextEventNanosecondsChanged = next => { if (!_separatorRestoring) RememberDeadline(SystemFloppyBoardConstants.Latch, next); };
        _ic14.NextOutputEventNanosecondsChanged = next => RememberDeadline(SystemFloppyBoardConstants.Predivider, next);
        WireBus(); WireReady(); WireSeparator(); WireDrive();
        _fdc.DriveSignalsChanged += ControllerDriveChanged;
        _fdc.WriteDataChanged += ControllerWriteDataChanged;
        _fdc.NmiChanged += ControllerInterruptChanged;
        try
        {
            InitializeBus(); InitializeReady(); InitializeSeparator();
            ControllerDriveChanged(); ControllerWriteDataChanged(_fdc.WriteData); ControllerInterruptChanged(_fdc.Nmi);
            _fdc.SetPhaseLockedSeparator(false);
            _fdc.SetCount(false); // PL1 COUNT/OP1 is grounded on this card.
            _fdc.SetWriteFault(0, false); _fdc.SetWriteFault(1, false); // Pin28 is pulled high by R8.
        }
        catch { Dispose(); throw; }
    }

    internal long TimeNanoseconds => _time;
    internal long? NextEventNanoseconds => _next == 0 ? null : _next;
    internal Action<long?>? NextEventNanosecondsChanged { get; set; }
    internal long NextDriveInteractionNanoseconds => _deadlines[SystemFloppyBoardConstants.DriveConnector] == 0
        ? long.MaxValue : _deadlines[SystemFloppyBoardConstants.DriveConnector];

    internal void ConnectDriveTiming(SystemFloppyDrive drives)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(drives);
        if (ReferenceEquals(_driveTiming, drives)) return;
        if (_driveTiming is not null) throw new InvalidOperationException("The physical drive connector is already connected.");
        _driveTiming = drives;
        drives.NextEventChanged = DriveEventChanged;
        DriveEventChanged(drives.NextEventNanoseconds);
    }

    internal void DisconnectDriveTiming(SystemFloppyDrive drives)
    {
        if (!ReferenceEquals(_driveTiming, drives)) return;
        drives.NextEventChanged = null;
        _driveTiming = null;
        if (!_disposed) RememberDeadline(SystemFloppyBoardConstants.DriveConnector, null);
    }

    private void DriveEventChanged(long next) => RememberDeadline(SystemFloppyBoardConstants.DriveConnector, next == long.MaxValue ? null : next);

    internal void SetClock4MHz(bool high)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _ic8.AdvanceTo(_time); _ic8.SetClock(0, high);
        _ic14.AdvanceTo(_time); _ic14.SetClock(0, high);
    }

    /// <summary>Connect the established external4 MHz waveform to its two real
    /// input pins. Both chips retain their own phases, counters and responses.</summary>
    internal void ConnectClock4MHz(long nextFallingNanoseconds)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _ic8.AdvanceTo(_time); _ic14.AdvanceTo(_time);
        _ic8.ConnectPeriodicClock(0, nextFallingNanoseconds, 250, 125);
        _ic14.ConnectPeriodicClock(0, nextFallingNanoseconds, 250, 125);
    }

    internal void AdvanceTo(long nanoseconds)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentOutOfRangeException.ThrowIfLessThan(nanoseconds, _time);
        if (_advancing)
        {
            if (nanoseconds != _time) throw new InvalidOperationException("Cannot advance the board from a wire notification.");
            return;
        }
        _advancing = true;
        try
        {
            while (_next != 0 && _next <= nanoseconds)
            {
                _time = _next;
                // Visit only the package which announced this transition. A recipient
                // catches up to this same instant before receiving the changed input.
                AdvancePart(_nextPart, _time);
            }
            _time = nanoseconds;
            // All connected responses through this instant were handled above.
            // Settle the remaining internal divider stages, then account for its
            // actual QA clocks; idle/delay cycles stay inside the 8271 fast path.
            SynchronizeController(includeCurrentTime: true);
        }
        finally { _advancing = false; PublishDeadline(); }
    }

    private void RememberDeadline(int part, long? next)
    {
        var previous = _deadlines[part];
        var oldNext = _next;
        var value = next ?? 0;
        _deadlines[part] = value;
        if (value == 0) _activeParts &= ~(1u << part);
        else _activeParts |= 1u << part;
        if (value != 0 && (_next == 0 || value < _next)) { _next = value; _nextPart = part; }
        if (previous != 0 && previous == oldNext)
        {
            _next = 0; _nextPart = 0;
            var active = _activeParts;
            while (active != 0)
            {
                var index = BitOperations.TrailingZeroCount(active);
                active &= active - 1;
                if (_next == 0 || _deadlines[index] < _next)
                { _next = _deadlines[index]; _nextPart = index; }
            }
        }
        PublishDeadline();
    }

    private void AdvancePart(int part, long target)
    {
        switch (part)
        {
            case SystemFloppyBoardConstants.Control: _ic2.AdvanceTo(target); break;
            case SystemFloppyBoardConstants.Interrupt: _ic3.AdvanceTo(target); break;
            case SystemFloppyBoardConstants.Decode: _ic4.AdvanceTo(target); break;
            case SystemFloppyBoardConstants.Drive: _ic5.AdvanceTo(target); break;
            case SystemFloppyBoardConstants.Write: _ic6.AdvanceTo(target); break;
            case SystemFloppyBoardConstants.Separator: _ic7.AdvanceTo(target); break;
            case SystemFloppyBoardConstants.Divider: _ic8.AdvanceTo(target); break;
            case SystemFloppyBoardConstants.Timeout: _ic9.AdvanceTo(target); break;
            case SystemFloppyBoardConstants.Ready1: _ic10.AdvanceTo(target); break;
            case SystemFloppyBoardConstants.Ready0: _ic11.AdvanceTo(target); break;
            case SystemFloppyBoardConstants.Latch: _ic12.AdvanceTo(target); break;
            case SystemFloppyBoardConstants.Predivider: _ic14.AdvanceTo(target); break;
            case SystemFloppyBoardConstants.DriveConnector: _driveTiming!.AdvanceTo(target); break;
            default: throw new InvalidOperationException("No physical package or connector for the received deadline.");
        }
    }

    private void PublishDeadline()
    {
        if (_advancing || _publishedNext == _next) return;
        _publishedNext = _next;
        NextEventNanosecondsChanged?.Invoke(_next == 0 ? null : _next);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        if (_driveTiming is not null) DisconnectDriveTiming(_driveTiming);
        _fdc.DriveSignalsChanged -= ControllerDriveChanged;
        _fdc.WriteDataChanged -= ControllerWriteDataChanged;
        _fdc.NmiChanged -= ControllerInterruptChanged;
        _fdc.NextClockEventChanged -= ControllerClockEventChanged;
        _ic4.NextEventNanosecondsChanged = null;
        _ic4.NextOutputEventNanosecondsChanged = null;
        _ic8.NextOutputEventNanosecondsChanged = null;
        _ic8.FirstQaClockReached = null;
        _ic8.SetQdPeriodicClockReceiver(0, null);
        _ic14.QaPeriodicClockChanged = null;
        _ic14.NextOutputEventNanosecondsChanged = null;
        _ic7.QaPeriodicClockChanged = null;
        _ic7.NextOutputEventNanosecondsChanged = null;
        NextEventNanosecondsChanged = null;
        DriveLinesChanged = null; NmiChanged = null;
        // The borrowed controller, media and machine are never reset or destroyed here.
    }
}
