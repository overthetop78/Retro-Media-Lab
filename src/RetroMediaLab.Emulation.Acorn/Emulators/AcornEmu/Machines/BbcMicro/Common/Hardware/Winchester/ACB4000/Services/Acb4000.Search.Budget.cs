using Acb4000FormatConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000FormatConstants;
using Acb4000SearchConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000SearchConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Services;

/// <summary>Budget des identités de piste ; distinct du délai d'attente sans événement du séquenceur.</summary>
public sealed partial class Acb4000SearchBudget
{
    public int Remaining { get; private set; }

    public void Begin(int sectorsPerTrack)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sectorsPerTrack);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(sectorsPerTrack, Acb4000FormatConstants.SmallBlockInterleavedSectors);
        Remaining = sectorsPerTrack * Acb4000SearchConstants.TrackAttempts;
    }

    /// <summary>À épuisement, le statut de la dernière identité détermine le code, comme B en 16A1.</summary>
    public byte? ObserveId(bool checkValid)
    {
        if (Remaining > 0) Remaining--;
        return Remaining == 0 ? checkValid ? Acb4000SearchConstants.SectorNotFound : Acb4000SearchConstants.IdDataCheck : null;
    }

    public void Reset() => Remaining = 0;
}
