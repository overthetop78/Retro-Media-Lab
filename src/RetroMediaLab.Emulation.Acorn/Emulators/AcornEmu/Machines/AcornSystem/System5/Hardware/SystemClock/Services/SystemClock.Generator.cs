using System.Numerics;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.System5.Hardware.SystemClock.Interfaces;
using RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74S163.Services;
using SystemClockConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.System5.Hardware.SystemClock.Constants.SystemClockConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.System5.Hardware.SystemClock.Services;

/// <summary>24 MHz oscillator and three synchronous counters wired as Acorn 400,005 figure 9.</summary>
/// <remarks>Counter state belongs to each SN74S163. All three capture the shared edge
/// before upstream outputs settle. No CPU reset is wired to this free-running network.</remarks>
public sealed partial class SystemClockGenerator : ISystemClockGenerator
{
    private readonly Sn74S163 _ic2;
    private readonly Sn74S163 _ic3;
    private readonly Sn74S163 _ic4;
    private byte _levels;
    private byte _publishedLevels;
    private long _inputClockCount;
    private bool _oscillatorHigh;
    private byte _observedClocks;
    private readonly Action<bool>?[] _receivers = new Action<bool>?[SystemClockConstants.OutputCount];
    private readonly byte[] _nextObserved = new byte[SystemClockConstants.OutputCount + 1];

    public SystemClockGenerator() : this(SystemClockConstants.DivideByThreeSeed, 0, 0) { }

    // A deterministic power-on phase, not a TI-guaranteed initial state.
    internal SystemClockGenerator(byte ic2, byte ic3, byte ic4)
    {
        Array.Fill(_nextObserved, (byte)SystemClockConstants.OutputCount);
        _ic2 = new Sn74S163(SystemClockConstants.OscillatorFrequency, ic2);
        _ic3 = new Sn74S163(SystemClockConstants.OscillatorFrequency, ic3);
        _ic4 = new Sn74S163(SystemClockConstants.OscillatorFrequency, ic4);
        _ic2.OutputsChanged = Ic2Outputs;
        _ic3.OutputsChanged = Ic3Outputs;
        _ic4.OutputsChanged = Ic4Outputs;
        _ic2.SetEnable(true, true);
        _ic4.SetEnable(true, true);
        Ic2Outputs(_ic2.Count, _ic2.Carry);
        Ic3Outputs(_ic3.Count, _ic3.Carry);
        Ic4Outputs(_ic4.Count, _ic4.Carry);
        _publishedLevels = _levels;
    }

    public long OscillatorFrequency => SystemClockConstants.OscillatorFrequency;
    public long InputClockCount => _inputClockCount;
    public bool OscillatorHigh => _oscillatorHigh;
    public bool Clock12MHz => (_levels & SystemClockConstants.Clock12) != 0;
    public bool Clock8MHz => ReadResolvedClock(SystemClockConstants.Clock8);
    public bool Clock6MHz => ReadResolvedClock(SystemClockConstants.Clock6);
    public bool Clock4MHz => ReadResolvedClock(SystemClockConstants.Clock4);
    public bool Clock3MHz => ReadResolvedClock(SystemClockConstants.Clock3);
    public bool Clock2MHz => (_levels & SystemClockConstants.Clock2) != 0;
    public bool Clock1MHz => ReadResolvedClock(SystemClockConstants.Clock1);
    public Action<bool>? Clock12MHzChanged
    {
        get => _clock12Observer;
        set { RequireReceiverBoundary(); _clock12Observer = value; UpdateClock12Route(); }
    }
    public Action<bool>? Clock8MHzChanged { get => GetReceiver(SystemClockConstants.Clock8); set => SetReceiver(value, SystemClockConstants.Clock8); }
    public Action<bool>? Clock6MHzChanged { get => GetReceiver(SystemClockConstants.Clock6); set => SetReceiver(value, SystemClockConstants.Clock6); }
    public Action<bool>? Clock4MHzChanged
    {
        get => GetReceiver(SystemClockConstants.Clock4);
        set { RequireReceiverBoundary(); _clock4CanChangeClock12Inputs = true; SetReceiver(value, SystemClockConstants.Clock4); }
    }
    public Action<bool>? Clock3MHzChanged { get => GetReceiver(SystemClockConstants.Clock3); set => SetReceiver(value, SystemClockConstants.Clock3); }
    public Action<bool>? Clock2MHzChanged { get => GetReceiver(SystemClockConstants.Clock2); set => SetReceiver(value, SystemClockConstants.Clock2); }
    public Action<bool>? Clock1MHzChanged { get => GetReceiver(SystemClockConstants.Clock1); set => SetReceiver(value, SystemClockConstants.Clock1); }
    internal Sn74S163 Ic2 { get { ResolveDeferredClockNetwork(); return _ic2; } }
    internal Sn74S163 Ic3 { get { ResolveDeferredClockNetwork(); return _ic3; } }
    internal Sn74S163 Ic4 { get { ResolveDeferredClockNetwork(); return _ic4; } }

    public void SetOscillator(bool high)
    {
        ResolveDeferredClockNetwork();
        if (_oscillatorHigh == high) return;
        if (high) RisingClock();
        else FallingClock();
    }

    private void RisingClock()
    {
        ResolveDeferredClockNetwork();
        var aligning = !_stableDomainsAligned && !_ic4ClearHigh;
        _oscillatorHigh = true;
        _inputClockCount = checked(_inputClockCount + 1);
        // All receivers start low: the source owns their shared CLK and every
        // preceding falling edge reached them. Capture before resolving outputs.
        _ic2.CaptureRisingEdge();
        _ic3.CaptureRisingEdge();
        _ic4.CaptureRisingEdge();
        _ic2.PublishClockEdge();
        _ic3.PublishClockEdge();
        _ic4.PublishClockEdge();
        if (aligning && _ic2Pins == SystemClockConstants.DivideByThreeSeed)
        {
            _stableDomainsAligned = true;
            _stableClockOrigin = _inputClockCount;
            if (_stableClock12Eligible) UpdateNextReceiverEdge();
        }
        PublishOutputs();
        PublishClock4Pattern();
    }

    private void FallingClock()
    {
        _oscillatorHigh = false;
        _ic2.ReceiveFallingEdge();
        _ic3.ReceiveFallingEdge();
        _ic4.ReceiveFallingEdge();
    }

    /// <summary>One complete source period, starting and ending low.</summary>
    public void Clock()
    {
        if (_oscillatorHigh) throw new InvalidOperationException(nameof(OscillatorHigh));
        ClockPeriod();
    }

    public void AdvanceClocks(long clocks)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(clocks);
        if (_oscillatorHigh) throw new InvalidOperationException(nameof(OscillatorHigh));
        if (clocks != 0) ResolveDeferredClockNetwork();
        if (_stableClock12Eligible) AdvanceWithStableReceiver(clocks);
        else for (long clock = 0; clock < clocks; clock++) ClockPeriod();
    }

    private void ClockPeriod()
    {
        RisingClock();
        FallingClock();
    }

    private void Ic2Outputs(byte count, bool carry)
    {
        _ic2Pins = count;
        _levels = (byte)((_levels & ~SystemClockConstants.Clock8) | ((count & 1) << 1));
        _ic2.SetClear((count & 2) == 0);
        var enable = (count & 1) != 0;
        _ic3.SetEnable(enable, enable);
    }

    private void Ic3Outputs(byte count, bool carry)
    {
        _levels = (byte)((_levels & ~(SystemClockConstants.Clock4 | SystemClockConstants.Clock2 | SystemClockConstants.Clock1))
            | ((count & 1) << 3) | ((count & 6) << 4));
        _ic4ClearHigh = !carry;
        _ic4.SetClear(_ic4ClearHigh);
    }

    private void Ic4Outputs(byte count, bool carry)
    {
        _levels = (byte)((_levels & ~(SystemClockConstants.Clock12 | SystemClockConstants.Clock6 | SystemClockConstants.Clock3))
            | (count & 1) | ((count & 2) << 1) | ((count & 4) << 2));
    }

    private void PublishOutputs()
    {
        var remaining = (uint)(_levels ^ _publishedLevels);
        _publishedLevels = _levels;
        if (_stableClock12Eligible && (remaining & (SystemClockConstants.Clock2 | (_observedClocks & SystemClockConstants.Clock4))) != 0)
            UpdateNextReceiverEdge();
        if ((remaining & _observedClocks) == 0) return;
        var index = (int)_nextObserved[0];
        while (index < SystemClockConstants.OutputCount)
        {
            var bit = 1u << index;
            // Preserve the original ascending order. A callback can attach or
            // detach a later output of this same edge, but cannot replay an earlier one.
            if ((remaining & bit) != 0) _receivers[index]?.Invoke((_levels & bit) != 0);
            index = _nextObserved[index + 1];
        }
    }

    private Action<bool>? GetReceiver(byte output) => _receivers[BitOperations.TrailingZeroCount((uint)output)];

    private void SetReceiver(Action<bool>? receiver, byte output)
    {
        RequireReceiverBoundary();
        ResolveDeferredClockNetwork();
        _receivers[BitOperations.TrailingZeroCount((uint)output)] = receiver;
        var previous = _observedClocks;
        if (receiver is null) _observedClocks &= (byte)~output;
        else _observedClocks |= output;
        UpdateStableClockEligibility();
        if (previous == _observedClocks) return;
        // Subscription metadata only; no clock, signal or counter state is shared.
        var next = (byte)SystemClockConstants.OutputCount;
        for (var index = SystemClockConstants.OutputCount - 1; index >= 0; index--)
        {
            if ((_observedClocks & (1 << index)) != 0) next = (byte)index;
            _nextObserved[index] = next;
        }
    }
}
