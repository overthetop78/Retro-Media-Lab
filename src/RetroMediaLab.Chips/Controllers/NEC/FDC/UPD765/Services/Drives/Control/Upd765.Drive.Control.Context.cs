using System.IO;
using RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Enums;
using C = RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Constants.Upd765Constants;

namespace RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Services;

public sealed partial class Upd765DriveControl
{
    internal sealed class ContextState
    {
        internal int _boardClock;
        internal byte _busyMask;
        internal int _controllerClock;
        internal byte[] _cylinders = [];
        internal long[] _delay = [];
        internal bool _direction;
        internal byte[] _heads = [];
        internal (byte Status, byte Cylinder)[] _interrupts = [];
        internal bool _irq;
        internal bool _pollAfterReset;
        internal long _pollClockUnits;
        internal bool _pollingEnabled;
        internal bool _pollPending;
        internal int _pollUnit;
        internal bool[] _ready = [];
        internal bool[] _recalibrating = [];
        internal int _recalibrationLimit;
        internal int[] _remaining = [];
        internal bool _resetPolling;
        internal int _resetReadyReports;
        internal bool[] _seeking = [];
        internal byte _seekingMask;
        internal bool _seekMode;
        internal bool _sensePending;
        internal byte _senseStatus;
        internal byte _senseUnitHead;
        internal long _signalDelay;
        internal int _signalHead;
        internal Upd765DrivePhase _signalPhase;
        internal int _signalUnit;
        internal bool _specified;
        internal bool _stepHigh;
        internal long _stepUnits;
        internal byte[] _targets = [];
        internal long _timeUnits;
        internal int _unitResponseClocks;
        internal long HeadLoadTicks;
        internal long HeadUnloadTicks;
        internal bool NonDma;
    }

    internal void WriteContext(BinaryWriter writer)
    {
        writer.Write(_boardClock);
        writer.Write(_busyMask);
        writer.Write(_controllerClock);
        foreach (var item in _cylinders) writer.Write(item);
        foreach (var item in _delay) writer.Write(item);
        writer.Write(_direction);
        foreach (var item in _heads) writer.Write(item);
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
        foreach (var item in _remaining) writer.Write(item);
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
        foreach (var item in _targets) writer.Write(item);
        writer.Write(_timeUnits);
        writer.Write(_unitResponseClocks);
        writer.Write(HeadLoadTicks);
        writer.Write(HeadUnloadTicks);
        writer.Write(NonDma);
    }

    internal ContextState ReadContext(BinaryReader reader)
    {
        var state = new ContextState();
        state._boardClock = reader.ReadInt32();
        state._busyMask = reader.ReadByte();
        state._controllerClock = reader.ReadInt32();
        state._cylinders = new byte[_cylinders.Length];
        for (int i = 0; i < state._cylinders.Length; i++) state._cylinders[i] = reader.ReadByte();
        state._delay = new long[_delay.Length];
        for (int i = 0; i < state._delay.Length; i++) state._delay[i] = reader.ReadInt64();
        state._direction = reader.ReadBoolean();
        state._heads = new byte[_heads.Length];
        for (int i = 0; i < state._heads.Length; i++) state._heads[i] = reader.ReadByte();
        int count = reader.ReadInt32();
        if (count < 0 || count > (reader.BaseStream.Length - reader.BaseStream.Position) / 2)
            throw new InvalidDataException("Invalid interrupt queue length.");
        state._interrupts = new (byte, byte)[count];
        for (int i = 0; i < state._interrupts.Length; i++) state._interrupts[i] = (reader.ReadByte(), reader.ReadByte());
        state._irq = reader.ReadBoolean();
        state._pollAfterReset = reader.ReadBoolean();
        state._pollClockUnits = reader.ReadInt64();
        state._pollingEnabled = reader.ReadBoolean();
        state._pollPending = reader.ReadBoolean();
        state._pollUnit = reader.ReadInt32();
        state._ready = new bool[_ready.Length];
        for (int i = 0; i < state._ready.Length; i++) state._ready[i] = reader.ReadBoolean();
        state._recalibrating = new bool[_recalibrating.Length];
        for (int i = 0; i < state._recalibrating.Length; i++) state._recalibrating[i] = reader.ReadBoolean();
        state._recalibrationLimit = reader.ReadInt32();
        state._remaining = new int[_remaining.Length];
        for (int i = 0; i < state._remaining.Length; i++) state._remaining[i] = reader.ReadInt32();
        state._resetPolling = reader.ReadBoolean();
        state._resetReadyReports = reader.ReadInt32();
        state._seeking = new bool[_seeking.Length];
        for (int i = 0; i < state._seeking.Length; i++) state._seeking[i] = reader.ReadBoolean();
        state._seekingMask = reader.ReadByte();
        state._seekMode = reader.ReadBoolean();
        state._sensePending = reader.ReadBoolean();
        state._senseStatus = reader.ReadByte();
        state._senseUnitHead = reader.ReadByte();
        state._signalDelay = reader.ReadInt64();
        state._signalHead = reader.ReadInt32();
        state._signalPhase = (Upd765DrivePhase)reader.ReadInt32();
        state._signalUnit = reader.ReadInt32();
        state._specified = reader.ReadBoolean();
        state._stepHigh = reader.ReadBoolean();
        state._stepUnits = reader.ReadInt64();
        state._targets = new byte[_targets.Length];
        for (int i = 0; i < state._targets.Length; i++) state._targets[i] = reader.ReadByte();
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
            || (uint)state._signalUnit >= C.DriveCount
            || (uint)state._signalHead > 1
            || (uint)state._pollUnit > C.DriveCount)
            throw new InvalidDataException("Invalid Upd765DriveControl context.");
        return state;
    }

    internal void RestoreContext(ContextState state)
    {
        unchecked { _resetGeneration++; }
        _busyMask = state._busyMask;
        state._cylinders.CopyTo(_cylinders, 0);
        state._delay.CopyTo(_delay, 0);
        _direction = state._direction;
        state._heads.CopyTo(_heads, 0);
        _interrupts.Clear();
        foreach (var item in state._interrupts) _interrupts.Enqueue(item);
        _irq = state._irq;
        _pollAfterReset = state._pollAfterReset;
        _pollClockUnits = state._pollClockUnits;
        _pollingEnabled = state._pollingEnabled;
        _pollPending = state._pollPending;
        _pollUnit = state._pollUnit;
        state._ready.CopyTo(_ready, 0);
        state._recalibrating.CopyTo(_recalibrating, 0);
        state._remaining.CopyTo(_remaining, 0);
        _resetPolling = state._resetPolling;
        _resetReadyReports = state._resetReadyReports;
        state._seeking.CopyTo(_seeking, 0);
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
        state._targets.CopyTo(_targets, 0);
        _timeUnits = state._timeUnits;
        HeadLoadTicks = state.HeadLoadTicks;
        HeadUnloadTicks = state.HeadUnloadTicks;
        NonDma = state.NonDma;
    }

    internal void PrepareContextRestore(ContextState state) => _interrupts.EnsureCapacity(state._interrupts.Length);
}
