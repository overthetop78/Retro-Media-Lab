using C = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Constants.Intel8271Constants;
using RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Interfaces;

namespace RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Services;

/// <summary>Contrôleur disquette 8271 : registres, séquence de commandes et demandes de transfert non DMA.</summary>
/// <remarks>Le propriétaire de la carte avance l’horloge et raccorde les broches du lecteur.
/// Le composant ne connaît ni les images, ni les conteneurs, ni leur mécanique.</remarks>
public sealed partial class Intel8271 : IIntel8271
{
    private readonly int _clock;
    private readonly int _chipClock;

    /// <summary>Contrôleur physique : le propriétaire fournit les niveaux et impulsions du lecteur.</summary>
    public Intel8271(int ticksPerSecond = C.DefaultOwnerClock, int chipClock = C.MiniClock)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(ticksPerSecond, C.FmBytesPerSecond);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(chipClock);
        _clock = ticksPerSecond;
        _chipClock = chipClock;
        _clockGcd = GreatestCommonDivisor(_clock, _chipClock);
        _ownerClockRatio = _clock / _clockGcd;
        _chipClockRatio = _chipClock / _clockGcd;
        _writeGateDelayCycles = Math.Max(1, checked((int)((long)chipClock * C.WriteGateDelayMicroseconds / C.MicrosecondsPerSecond)));
        _transferDeadlineTicks = Math.Max(1, checked((int)((long)_clock * C.DmaDeadlineChipCycles / chipClock)));
        _directionSetupTicks = MicrosecondsToTicks(_clock, C.DirectionSetupMicroseconds);
        _stepPulseTicks = MicrosecondsToTicks(_clock, C.StepPulseMicroseconds);
        _serialBitPeriod = (long)_ownerClockRatio * C.ChipCyclesPerBit;
        Reset();
    }
}
