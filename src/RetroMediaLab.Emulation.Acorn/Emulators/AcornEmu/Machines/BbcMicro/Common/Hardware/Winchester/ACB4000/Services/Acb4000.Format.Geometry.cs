using Acb4000FormatConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000FormatConstants;
using Acb4000ParameterConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000ParameterConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Services;

/// <summary>Capacité choisie par FORMAT ; indépendante des conteneurs et de leur géométrie antérieure.</summary>
public readonly record struct Acb4000FormatGeometry
{
    [System.Text.Json.Serialization.JsonInclude]
    public int SectorsPerTrack { get; private init; }
    [System.Text.Json.Serialization.JsonInclude]
    public byte Interleave { get; private init; }
    [System.Text.Json.Serialization.JsonInclude]
    public long BlockCount { get; private init; }
    [System.Text.Json.Serialization.JsonInclude]
    public long CapacityBytes { get; private init; }

    private Acb4000FormatGeometry(Acb4000DriveParameters parameters, int sectorsPerTrack, byte interleave)
    {
        SectorsPerTrack = sectorsPerTrack;
        Interleave = interleave;
        BlockCount = (long)parameters.Cylinders * parameters.Heads * sectorsPerTrack;
        CapacityBytes = BlockCount * parameters.BlockSize;
    }

    public static bool TryCreate(Acb4000DriveParameters parameters, byte interleaveHigh, byte interleaveLow,
        out Acb4000FormatGeometry geometry)
    {
        geometry = default;
        if (!parameters.IsValid || interleaveHigh != Acb4000FormatConstants.RequiredInterleaveHighByte) return false;
        var interleave = interleaveLow == 0 ? Acb4000FormatConstants.DefaultInterleave : interleaveLow;
        var sequential = interleave == Acb4000FormatConstants.SequentialInterleave;
        var sectors = parameters.BlockSize switch
        {
            Acb4000ParameterConstants.MinimumBlockSize => sequential ? Acb4000FormatConstants.SmallBlockSequentialSectors : Acb4000FormatConstants.SmallBlockInterleavedSectors,
            Acb4000ParameterConstants.MediumBlockSize => sequential ? Acb4000FormatConstants.MediumBlockSequentialSectors : Acb4000FormatConstants.MediumBlockInterleavedSectors,
            Acb4000ParameterConstants.MaximumBlockSize => Acb4000FormatConstants.LargeBlockSectors,
            _ => 0
        };
        if (interleave >= sectors) return false;
        geometry = new(parameters, sectors, interleave);
        return true;
    }
}
