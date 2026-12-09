using Phase = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Enums.Intel8271Phase;
using SerialPhase = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Enums.Intel8271SerialPhase;

namespace RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Services;

public sealed partial class Intel8271
{

    /// <summary>Avance jusqu'au temps fourni par le câblage. Aucun cycle série actif n'est supprimé.</summary>
    public void AdvanceTo(long inputClockCount)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(inputClockCount, _inputClockCount);
        if (inputClockCount == _inputClockCount) return;
        // Une seule période ne peut amortir l'admission des préfixes de la boucle.
        // Réutiliser le même Tick, avec ses effets et sa publication d'échéance.
        if (inputClockCount - _inputClockCount == 1) { Tick(); return; }
        while (_inputClockCount < inputClockCount)
        {
            if (_resetAsserted || (!_commandPending && !_parameterPending &&
                (_phase == Phase.Idle || (_phase == Phase.ExternalSeek && _delay <= 0))))
            {
                _inputClockCount = inputClockCount;
                break;
            }
            if (!_commandPending && !_parameterPending && _serialPhase == SerialPhase.Inactive && _delay > 1)
            {
                var skipped = (int)Math.Min(inputClockCount - _inputClockCount, _delay - 1);
                _delay -= skipped;
                _inputClockCount += skipped;
                continue;
            }
            if (!_commandPending && !_parameterPending && _serialPhase != SerialPhase.Inactive)
            {
                var next = SerialReadClocksToEvent();
                var skipped = Math.Min(inputClockCount - _inputClockCount, next.HasValue ? next.Value - 1 : long.MaxValue);
                if (skipped > 0)
                {
                    AdvanceQuietSerialReadClocks(skipped);
                    _inputClockCount += skipped;
                    continue;
                }
            }
            ++_inputClockCount;
            TickCore();
        }
        PublishClockEvent();
    }

    /// <summary>Avance positionnement et échéances des octets ; un octet non acquitté produit Late DMA.</summary>
    public void Tick()
    {
        _inputClockCount = checked(_inputClockCount + 1);
        TickCore();
        PublishClockEvent();
    }

    private void TickCore()
    {
        if (_resetAsserted)
            return;

        if (_commandPending || _parameterPending)
        {
            TickBusBuffers();

            if (_resetAsserted)
                return;
        }

        if (_phase == Phase.Idle)
            return;

        if (_serialPhase != SerialPhase.Inactive)
        {
            TickSerialRead();
            return;
        }

        if (_delay > 0 && --_delay > 0)
            return;

        AdvancePositioning();
    }
}
