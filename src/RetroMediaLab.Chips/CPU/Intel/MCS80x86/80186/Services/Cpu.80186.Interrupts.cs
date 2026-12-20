using Interrupt80186Constants = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Interrupt80186Constants;
using Peripheral80186Constants = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Peripheral80186Constants;

namespace RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Services;

public sealed partial class Cpu80186
{
    private readonly ushort[] _interruptControls = new ushort[Interrupt80186Constants.SourceCount];
    private ushort _interruptRequest;
    private ushort _interruptStatus;
    private ushort _interruptInService;
    private ushort _interruptPriorityMask;
    private byte _interruptVectorBase;
    private byte _lastPollVector;
    private byte _externalInterruptLevels;
    public Func<int, byte>? CascadeAcknowledge { get; set; }
    public Func<byte>? ExternalInterruptAcknowledge { get; set; }
    private bool SlaveInterruptMode => (_peripheralRelocation & Peripheral80186Constants.SlaveInterruptMode) != 0;

    private void ResetInterruptController()
    {
        Array.Fill(_interruptControls, Interrupt80186Constants.ControlBits);
        _interruptRequest = _interruptStatus = _interruptInService = 0;
        _interruptPriorityMask = Interrupt80186Constants.PriorityBits;
        _interruptVectorBase = _lastPollVector = _externalInterruptLevels = 0;
    }

    public void SetExternalInterrupt(int pin, bool asserted)
    {
        var level = 1 << pin;
        var previous = (_externalInterruptLevels & level) != 0;
        _externalInterruptLevels = (byte)(asserted ? _externalInterruptLevels | level : _externalInterruptLevels & ~level);
        if (SlaveInterruptMode || previous == asserted) return;
        var mask = Interrupt80186Constants.FirstExternalRequest << pin;
        if (asserted) _interruptRequest |= (ushort)mask;
        else _interruptRequest &= (ushort)~mask;
    }

    private int InterruptSourceAt(int ordinal) => SlaveInterruptMode
        ? ordinal switch { 0 => Interrupt80186Constants.TimerSource, 1 => Interrupt80186Constants.FirstExternalSource, 2 => Interrupt80186Constants.FirstExternalSource + 1, _ => ordinal - 2 }
        : ordinal;

    private int InterruptSourceCount => SlaveInterruptMode ? Interrupt80186Constants.SlaveSourceCount : Interrupt80186Constants.SourceCount;

    private ushort InterruptSourceMask(int source) => source == Interrupt80186Constants.TimerSource ? Interrupt80186Constants.TimerRequest
        : source < Interrupt80186Constants.FirstExternalSource ? (ushort)(Interrupt80186Constants.FirstDmaRequest << (SlaveInterruptMode ? 2 - source : source - Interrupt80186Constants.FirstDmaSource))
        : (ushort)(Interrupt80186Constants.FirstExternalRequest << (source - Interrupt80186Constants.FirstExternalSource));

    private int InterruptTimer(int source) => source == Interrupt80186Constants.TimerSource ? 0 : source - Interrupt80186Constants.FirstExternalSource + 1;

    private bool IsTimerInterruptSource(int source) => source == Interrupt80186Constants.TimerSource || SlaveInterruptMode && source >= Interrupt80186Constants.FirstExternalSource;

    private bool InterruptSourceRequested(int source)
    {
        if (IsTimerInterruptSource(source)) return (_interruptStatus & (SlaveInterruptMode ? 1 << InterruptTimer(source) : Interrupt80186Constants.TimerStatusBits)) != 0;
        return (_interruptRequest & InterruptSourceMask(source)) != 0;
    }

    private byte SourceVector(int source, int priority)
    {
        if (SlaveInterruptMode) return (byte)(_interruptVectorBase | priority);
        if (source == Interrupt80186Constants.TimerSource) return (_interruptStatus & 1) != 0 ? Interrupt80186Constants.Timer0Vector
            : (_interruptStatus & 2) != 0 ? Interrupt80186Constants.Timer1Vector : Interrupt80186Constants.Timer2Vector;
        return source < Interrupt80186Constants.FirstExternalSource ? (byte)(Interrupt80186Constants.FirstDmaVector + source - Interrupt80186Constants.FirstDmaSource)
            : (byte)(Interrupt80186Constants.FirstExternalVector + source - Interrupt80186Constants.FirstExternalSource);
    }

    private int SelectIntegratedInterrupt(out byte vector)
    {
        vector = _lastPollVector;
        if ((_interruptRequest | (_interruptStatus & Interrupt80186Constants.TimerStatusBits) | _interruptInService) == 0) return -1;
        for (var priority = 0; priority <= _interruptPriorityMask; priority++)
        {
            for (var ordinal = 0; ordinal < InterruptSourceCount; ordinal++)
            {
                var source = InterruptSourceAt(ordinal);
                var control = _interruptControls[source];
                if ((control & Interrupt80186Constants.ControlBits) != priority) continue;
                var servicing = (_interruptInService & InterruptSourceMask(source)) != 0;
                var nestedCascade = !SlaveInterruptMode && source >= Interrupt80186Constants.FirstExternalSource && (control & Interrupt80186Constants.SpecialFullyNested) != 0;
                if (servicing && !nestedCascade) return -1;
                if (InterruptSourceRequested(source))
                {
                    var external = source - Interrupt80186Constants.FirstExternalSource;
                    if (!SlaveInterruptMode && external >= Interrupt80186Constants.CascadeCount &&
                        (_interruptControls[source - Interrupt80186Constants.CascadeCount] & Interrupt80186Constants.Cascade) != 0) continue;
                    vector = SourceVector(source, priority);
                    return source;
                }
                if (servicing) return -1;
            }
        }
        return -1;
    }

    private byte AcknowledgeIntegratedInterrupt(int source, byte vector)
    {
        var mask = InterruptSourceMask(source);
        _interruptInService |= mask;
        if (IsTimerInterruptSource(source))
        {
            var timer = SlaveInterruptMode ? InterruptTimer(source) : vector == Interrupt80186Constants.Timer0Vector ? 0 : vector == Interrupt80186Constants.Timer1Vector ? 1 : 2;
            _interruptStatus &= (ushort)~(1 << timer);
        }
        else if (source < Interrupt80186Constants.FirstExternalSource || (_interruptControls[source] & Interrupt80186Constants.LevelTriggered) == 0)
            _interruptRequest &= (ushort)~mask;
        _lastPollVector = vector;
        if (!SlaveInterruptMode && source >= Interrupt80186Constants.FirstExternalSource &&
            (_interruptControls[source] & Interrupt80186Constants.Cascade) != 0)
            return CascadeAcknowledge?.Invoke(source - Interrupt80186Constants.FirstExternalSource) ?? byte.MaxValue;
        return vector;
    }

    private bool TryAcknowledgeMaskableInterrupt(out byte vector)
    {
        var source = SelectIntegratedInterrupt(out vector);
        if (source >= 0)
        {
            vector = AcknowledgeIntegratedInterrupt(source, vector);
            return true;
        }
        if (SlaveInterruptMode && (_externalInterruptLevels & 1) != 0)
        {
            vector = ExternalInterruptAcknowledge?.Invoke() ?? InterruptVector;
            return true;
        }
        vector = InterruptVector;
        return InterruptPending;
    }

    private void IntegratedEndOfInterrupt(ushort value)
    {
        var specific = !SlaveInterruptMode && (value & Interrupt80186Constants.NonSpecificEoi) == 0;
        for (var priority = 0; priority <= Interrupt80186Constants.PriorityBits; priority++)
        {
            for (var ordinal = 0; ordinal < InterruptSourceCount; ordinal++)
            {
                var source = InterruptSourceAt(ordinal);
                if ((_interruptControls[source] & Interrupt80186Constants.PriorityBits) != priority || (_interruptInService & InterruptSourceMask(source)) == 0) continue;
                if (SlaveInterruptMode && priority != (value & Interrupt80186Constants.PriorityBits)) continue;
                if (specific)
                {
                    var requestedVector = value & Interrupt80186Constants.EoiVectorMask;
                    var matches = source == Interrupt80186Constants.TimerSource
                        ? requestedVector is Interrupt80186Constants.Timer0Vector or Interrupt80186Constants.Timer1Vector or Interrupt80186Constants.Timer2Vector
                        : requestedVector == SourceVector(source, priority);
                    if (!matches) continue;
                }
                _interruptInService &= (ushort)~InterruptSourceMask(source);
                return;
            }
        }
    }

    private ushort ReadInterruptRegister(int offset)
    {
        if (offset >= Interrupt80186Constants.TimerControl)
        {
            var source = (offset - Interrupt80186Constants.TimerControl) / Interrupt80186Constants.RegisterStride;
            return SlaveInterruptMode && source >= Interrupt80186Constants.FirstExternalSource + Interrupt80186Constants.CascadeCount ? (ushort)0 : _interruptControls[source];
        }
        switch (offset)
        {
            case Interrupt80186Constants.Vector: return _interruptVectorBase;
            case Interrupt80186Constants.Poll:
            case Interrupt80186Constants.PollStatus:
                var source = SelectIntegratedInterrupt(out var vector);
                var result = source < 0 ? vector : (ushort)(Interrupt80186Constants.PollPending | vector);
                if (source >= 0 && offset == Interrupt80186Constants.Poll) AcknowledgeIntegratedInterrupt(source, vector);
                return result;
            case Interrupt80186Constants.Mask:
                ushort mask = 0;
                for (var ordinal = 0; ordinal < InterruptSourceCount; ordinal++)
                {
                    var index = InterruptSourceAt(ordinal);
                    if ((_interruptControls[index] & Interrupt80186Constants.MaskBit) != 0) mask |= InterruptSourceMask(index);
                }
                return mask;
            case Interrupt80186Constants.PriorityMask: return _interruptPriorityMask;
            case Interrupt80186Constants.InService: return _interruptInService;
            case Interrupt80186Constants.Request: return (ushort)(_interruptRequest | ((_interruptStatus & Interrupt80186Constants.TimerStatusBits) != 0 ? Interrupt80186Constants.TimerRequest : 0));
            case Interrupt80186Constants.Status: return _interruptStatus;
            default: return 0;
        }
    }

    private void WriteInterruptRegister(int offset, ushort value)
    {
        if (offset >= Interrupt80186Constants.TimerControl)
        {
            var source = (offset - Interrupt80186Constants.TimerControl) / Interrupt80186Constants.RegisterStride;
            if (SlaveInterruptMode && source >= Interrupt80186Constants.FirstExternalSource + Interrupt80186Constants.CascadeCount) return;
            _interruptControls[source] = (ushort)(value & (SlaveInterruptMode || source < Interrupt80186Constants.FirstExternalSource ? Interrupt80186Constants.ControlBits
                : source < Interrupt80186Constants.FirstExternalSource + Interrupt80186Constants.CascadeCount ? Interrupt80186Constants.CascadedControlBits : Interrupt80186Constants.ExternalControlBits));
            return;
        }
        switch (offset)
        {
            case Interrupt80186Constants.Vector: _interruptVectorBase = (byte)(value & Interrupt80186Constants.VectorBaseMask); break;
            case Interrupt80186Constants.EndOfInterrupt: IntegratedEndOfInterrupt(value); break;
            case Interrupt80186Constants.Mask:
                for (var ordinal = 0; ordinal < InterruptSourceCount; ordinal++)
                {
                    var source = InterruptSourceAt(ordinal);
                    _interruptControls[source] = (ushort)((_interruptControls[source] & ~Interrupt80186Constants.MaskBit) | ((value & InterruptSourceMask(source)) != 0 ? Interrupt80186Constants.MaskBit : 0));
                }
                break;
            case Interrupt80186Constants.PriorityMask: _interruptPriorityMask = (ushort)(value & Interrupt80186Constants.PriorityBits); break;
            case Interrupt80186Constants.InService: _interruptInService = (ushort)(value & Interrupt80186Constants.SourceBits); break;
            case Interrupt80186Constants.Request: _interruptRequest = (ushort)((_interruptRequest & ~Interrupt80186Constants.DmaRequests) | (value & Interrupt80186Constants.DmaRequests)); break;
            case Interrupt80186Constants.Status: _interruptStatus = (ushort)((_interruptStatus & ~Interrupt80186Constants.WritableStatus) | (value & Interrupt80186Constants.WritableStatus)); break;
        }
    }
}
