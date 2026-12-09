using Phase = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Enums.Intel8271Phase;
using SerialPhase = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Enums.Intel8271SerialPhase;

namespace RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Services;

public sealed partial class Intel8271
{
    private long? _publishedClockEvent;
    public event Action<long?>? NextClockEventChanged;

    /// <summary>Instant du prochain traitement interne, en périodes de l'entrée temporelle.
    /// Les entrées de broches peuvent provoquer une échéance plus proche.</summary>
    public long? NextClockEvent
    {
        get
        {
            if (_resetAsserted) return null;
            if (_commandPending || _parameterPending) return checked(_inputClockCount + 1);
            if (_phase == Phase.Idle) return null;
            if (_serialPhase != SerialPhase.Inactive)
            {
                if (_serialPhase == SerialPhase.Writing) return checked(_inputClockCount + 1);
                var cycles = SerialReadClocksToEvent();
                return cycles.HasValue ? checked(_inputClockCount + cycles.Value) : null;
            }
            if (_phase == Phase.ExternalSeek && _delay <= 0) return null;
            return checked(_inputClockCount + Math.Max(1, _delay));
        }
    }

    private void PublishClockEvent()
    {
        var next = NextClockEvent;
        if (_publishedClockEvent == next) return;
        _publishedClockEvent = next;
        NextClockEventChanged?.Invoke(next);
    }
}
