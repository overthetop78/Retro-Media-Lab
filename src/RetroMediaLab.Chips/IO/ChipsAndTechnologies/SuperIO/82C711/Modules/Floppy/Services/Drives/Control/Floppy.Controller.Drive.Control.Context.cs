using System.IO;
using RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Enums;
using FloppyConstants = RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Constants.FloppyControllerConstants;

namespace RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Services;

internal sealed partial class FloppyControllerDriveControl
{
    internal ref struct ContextState
    {
        internal int _boardClock;
        internal byte _busyMask;
        internal int _controllerClock;
        internal FloppyControllerContextValues<byte> _cylinders;
        internal FloppyControllerContextValues<long> _delay;
        internal bool _direction;
        internal FloppyControllerContextValues<byte> _heads;
        internal ReadOnlySpan<byte> _interrupts;
        internal bool _irq;
        internal bool _pollAfterReset;
        internal long _pollClockUnits;
        internal bool _pollingEnabled;
        internal bool _pollPending;
        internal int _pollUnit;
        internal FloppyControllerContextValues<bool> _ready;
        internal FloppyControllerContextValues<bool> _recalibrating;
        internal int _recalibrationLimit;
        internal FloppyControllerContextValues<int> _remaining;
        internal bool _resetPolling;
        internal int _resetReadyReports;
        internal FloppyControllerContextValues<bool> _seeking;
        internal byte _seekingMask;
        internal bool _seekMode;
        internal bool _sensePending;
        internal byte _senseStatus;
        internal byte _senseUnitHead;
        internal long _signalDelay;
        internal int _signalHead;
        internal FloppyControllerDrivePhase _signalPhase;
        internal int _signalUnit;
        internal bool _specified;
        internal bool _stepHigh;
        internal long _stepUnits;
        internal FloppyControllerContextValues<byte> _targets;
        internal long _timeUnits;
        internal int _unitResponseClocks;
        internal long HeadLoadTicks;
        internal long HeadUnloadTicks;
        internal bool NonDma;
    }

    internal int ContextInterruptBytes => checked(_interrupts.Count * 2);

    internal void WriteContext(ref FloppyControllerContextWriter writer)
    {
        writer.Write(_boardClock);
        writer.Write(_busyMask);
        writer.Write(_controllerClock);
        writer.Write(_cylinders.AsSpan());
        writer.Write(_delay.AsSpan());
        writer.Write(_direction);
        writer.Write(_heads.AsSpan());
        writer.Write(_interrupts.Count);
        foreach (var item in _interrupts) { writer.Write(item.Status); writer.Write(item.Cylinder); }
        writer.Write(_irq);
        writer.Write(_pollAfterReset);
        writer.Write(_pollClockUnits);
        writer.Write(_pollingEnabled);
        writer.Write(_pollPending);
        writer.Write(_pollUnit);
        foreach (var item in _ready) writer.Write(item);
        foreach (var item in _recalibrating) writer.Write(item);
        writer.Write(_recalibrationLimit);
        writer.Write(_remaining.AsSpan());
        writer.Write(_resetPolling);
        writer.Write(_resetReadyReports);
        foreach (var item in _seeking) writer.Write(item);
        writer.Write(_seekingMask);
        writer.Write(_seekMode);
        writer.Write(_sensePending);
        writer.Write(_senseStatus);
        writer.Write(_senseUnitHead);
        writer.Write(_signalDelay);
        writer.Write(_signalHead);
        writer.Write((int)_signalPhase);
        writer.Write(_signalUnit);
        writer.Write(_specified);
        writer.Write(_stepHigh);
        writer.Write(_stepUnits);
        writer.Write(_targets.AsSpan());
        writer.Write(_timeUnits);
        writer.Write(_unitResponseClocks);
        writer.Write(HeadLoadTicks);
        writer.Write(HeadUnloadTicks);
        writer.Write(NonDma);
    }

    internal ContextState ReadContext(scoped ref FloppyControllerContextReader reader)
    {
        var state = new ContextState();
        state._boardClock = reader.ReadInt32();
        state._busyMask = reader.ReadByte();
        state._controllerClock = reader.ReadInt32();
        state._cylinders = reader.ReadValues<byte>(_cylinders.Length);
        state._delay = reader.ReadValues<long>(_delay.Length);
        state._direction = reader.ReadBoolean();
        state._heads = reader.ReadValues<byte>(_heads.Length);
        int count = reader.ReadInt32();
        if (count < 0 || count > reader.Remaining / 2)
            throw new InvalidDataException("Invalid interrupt queue length.");
        state._interrupts = reader.ReadBytes(checked(count * 2));
        state._irq = reader.ReadBoolean();
        state._pollAfterReset = reader.ReadBoolean();
        state._pollClockUnits = reader.ReadInt64();
        state._pollingEnabled = reader.ReadBoolean();
        state._pollPending = reader.ReadBoolean();
        state._pollUnit = reader.ReadInt32();
        state._ready = reader.ReadValues<bool>(_ready.Length);
        state._recalibrating = reader.ReadValues<bool>(_recalibrating.Length);
        state._recalibrationLimit = reader.ReadInt32();
        state._remaining = reader.ReadValues<int>(_remaining.Length);
        state._resetPolling = reader.ReadBoolean();
        state._resetReadyReports = reader.ReadInt32();
        state._seeking = reader.ReadValues<bool>(_seeking.Length);
        state._seekingMask = reader.ReadByte();
        state._seekMode = reader.ReadBoolean();
        state._sensePending = reader.ReadBoolean();
        state._senseStatus = reader.ReadByte();
        state._senseUnitHead = reader.ReadByte();
        state._signalDelay = reader.ReadInt64();
        state._signalHead = reader.ReadInt32();
        state._signalPhase = (FloppyControllerDrivePhase)reader.ReadInt32();
        state._signalUnit = reader.ReadInt32();
        state._specified = reader.ReadBoolean();
        state._stepHigh = reader.ReadBoolean();
        state._stepUnits = reader.ReadInt64();
        state._targets = reader.ReadValues<byte>(_targets.Length);
        state._timeUnits = reader.ReadInt64();
        state._unitResponseClocks = reader.ReadInt32();
        state.HeadLoadTicks = reader.ReadInt64();
        state.HeadUnloadTicks = reader.ReadInt64();
        state.NonDma = reader.ReadBoolean();
        if (state._boardClock != _boardClock
            || state._controllerClock != _controllerClock
            || state._recalibrationLimit != _recalibrationLimit
            || !Enum.IsDefined(state._signalPhase)
            || state._unitResponseClocks != _unitResponseClocks
            || (uint)state._signalUnit >= FloppyConstants.DriveCount
            || (uint)state._signalHead > 1
            || (uint)state._pollUnit > FloppyConstants.DriveCount
            || state._signalDelay < 0 || state._pollClockUnits < 0 || state._timeUnits < 0
            || state._stepUnits <= 0 || state.HeadLoadTicks < 0 || state.HeadUnloadTicks < 0
            || (uint)state._resetReadyReports >= (1 << FloppyConstants.DriveCount)
            || state._busyMask >= (1 << FloppyConstants.DriveCount) || state._seekingMask >= (1 << FloppyConstants.DriveCount))
            throw new InvalidDataException("Invalid FloppyControllerDriveControl context.");
        byte seekingMask = 0;
        for (int unit = 0; unit < FloppyConstants.DriveCount; unit++)
        {
            if (state._delay[unit] < 0 || state._remaining[unit] < 0)
                throw new InvalidDataException("Invalid seek delay or step count.");
            if (state._seeking[unit]) seekingMask |= (byte)(1 << unit);
        }
        if (seekingMask != state._seekingMask || (seekingMask & ~state._busyMask) != 0)
            throw new InvalidDataException("Inconsistent seek mask.");
        return state;
    }

    internal void RestoreContext(ContextState state)
    {
        unchecked { _resetGeneration++; }
        _busyMask = state._busyMask;
        state._cylinders.CopyTo(_cylinders);
        state._delay.CopyTo(_delay);
        _direction = state._direction;
        state._heads.CopyTo(_heads);
        _interrupts.Clear();
        for (int i = 0; i < state._interrupts.Length; i += 2)
            _interrupts.Enqueue((state._interrupts[i], state._interrupts[i + 1]));
        _irq = state._irq;
        _pollAfterReset = state._pollAfterReset;
        _pollClockUnits = state._pollClockUnits;
        _pollingEnabled = state._pollingEnabled;
        _pollPending = state._pollPending;
        _pollUnit = state._pollUnit;
        state._ready.CopyTo(_ready);
        state._recalibrating.CopyTo(_recalibrating);
        state._remaining.CopyTo(_remaining);
        _resetPolling = state._resetPolling;
        _resetReadyReports = state._resetReadyReports;
        state._seeking.CopyTo(_seeking);
        _seekingMask = state._seekingMask;
        _seekMode = state._seekMode;
        _sensePending = state._sensePending;
        _senseStatus = state._senseStatus;
        _senseUnitHead = state._senseUnitHead;
        _signalDelay = state._signalDelay;
        _signalHead = state._signalHead;
        _signalPhase = state._signalPhase;
        _signalUnit = state._signalUnit;
        _specified = state._specified;
        _stepHigh = state._stepHigh;
        _stepUnits = state._stepUnits;
        state._targets.CopyTo(_targets);
        _timeUnits = state._timeUnits;
        HeadLoadTicks = state.HeadLoadTicks;
        HeadUnloadTicks = state.HeadUnloadTicks;
        NonDma = state.NonDma;
    }

    internal void PrepareContextRestore(ContextState state) => _interrupts.EnsureCapacity(state._interrupts.Length / 2);
}
