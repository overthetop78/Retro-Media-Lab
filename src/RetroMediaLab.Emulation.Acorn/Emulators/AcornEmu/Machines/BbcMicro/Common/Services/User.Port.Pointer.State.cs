using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Contracts;
using UserPortPointerConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Constants.UserPortPointerConstants;
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services;

internal sealed partial class UserPortPointer
{
    internal UserPortPointerState CaptureState() => new(UserPortPointerConstants.StateVersion, _xMask, _yMask, _leftMask,
        _middleMask, _rightMask, _x.CaptureState(), _y.CaptureState(), _lastInputTime, _sampleCycles,
        _hasInputTime, _phaseX, _phaseY, PortB, Time);

    internal void RestoreState(UserPortPointerState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (state.Version != UserPortPointerConstants.StateVersion || state.XMask != _xMask || state.YMask != _yMask
            || state.LeftMask != _leftMask || state.MiddleMask != _middleMask || state.RightMask != _rightMask
            || state.Time < 0 || state.LastInputTime < 0 || state.SampleCycles <= 0)
            throw new ArgumentException(nameof(state));
        _x.RestoreState(state.X);
        _y.RestoreState(state.Y);
        _lastInputTime = state.LastInputTime;
        _sampleCycles = state.SampleCycles;
        _hasInputTime = state.HasInputTime;
        _phaseX = state.PhaseX;
        _phaseY = state.PhaseY;
        PortB = state.PortB;
        Time = state.Time;
        _nextSignal = Math.Min(_x.Next, _y.Next);
        // VIA pins are restored with the VIA context, without generating a new input edge.
        NextSignalChanged?.Invoke(NextSignal);
    }

    private partial struct Motion
    {
        internal readonly UserPortMotionState CaptureState() => new(_start, _duration, _total, _emitted, _remaining);
        internal void RestoreState(UserPortMotionState state)
        {
            ArgumentNullException.ThrowIfNull(state);
            if (state.Start < 0 || state.Duration < 0 || state.Total < 0 || state.Emitted < 0
                || state.Emitted > state.Total || state.Remaining is < int.MinValue or > int.MaxValue
                || Math.Abs(state.Remaining) != state.Total - state.Emitted
                || (state.Total != 0 && state.Duration == 0))
                throw new ArgumentException(nameof(state));
            _start = state.Start;
            _duration = state.Duration;
            _total = state.Total;
            _emitted = state.Emitted;
            _remaining = state.Remaining;
        }
    }
}
