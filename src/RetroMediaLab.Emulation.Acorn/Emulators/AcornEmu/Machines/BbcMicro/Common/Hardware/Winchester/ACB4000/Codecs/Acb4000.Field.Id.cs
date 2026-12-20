using Acb4000FieldConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000FieldConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Services;

/// <summary>Adresse logique et drapeaux d'un champ ID physique ; aucune adresse CHS n'est inventée.</summary>
public readonly record struct Acb4000IdField(uint LogicalAddress, byte Flags, bool IsDefective)
{
    public bool IsLastSector => (Flags & Acb4000FieldConstants.LastSectorMask) != 0;
    public int DefectCount => Flags & Acb4000FieldConstants.DefectCountMask;
}
