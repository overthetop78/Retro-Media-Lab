using Acb4000PhysicalParameterConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000PhysicalParameterConstants;
using Acb4000ParameterConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000ParameterConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Services;

/// <summary>Encodage des paramètres dans les drapeaux ID, sans dépendance à un format d'image.</summary>
public static class Acb4000PhysicalParameters
{
    /// <summary>Décode les drapeaux relus en 0379–03CC ; les octets absents ne sont pas remplacés par une géométrie fictive.</summary>
    public static bool TryRead(ReadOnlySpan<byte> flags, Acb4000DriveParameters previous,
        out Acb4000DriveParameters parameters)
    {
        parameters = previous;
        if (flags.Length != Acb4000PhysicalParameterConstants.FlagCount) return false;
        foreach (var flag in flags)
            if (flag > Acb4000PhysicalParameterConstants.FlagMask) return false;
        var heads = ReadAuxiliary(flags[Acb4000PhysicalParameterConstants.CylinderOffset..])
            | (ReadAuxiliary(flags[Acb4000PhysicalParameterConstants.ReducedCurrentOffset..]) << Acb4000PhysicalParameterConstants.HeadUpperShift);
        var landing = flags[Acb4000PhysicalParameterConstants.LandingOffset]
            | ((flags[Acb4000PhysicalParameterConstants.DerivedOffset + 1] & Acb4000PhysicalParameterConstants.LandingSignFlag) != 0 ? Acb4000ParameterConstants.LandingBeforeTrackZeroMask : 0);
        var candidate = previous with
        {
            BlockSize = (ushort)ReadWord(flags[Acb4000PhysicalParameterConstants.BlockSizeOffset..]),
            StepRate = (byte)ReadAuxiliary(flags[Acb4000PhysicalParameterConstants.BlockSizeOffset..]),
            Cylinders = (ushort)(ReadWord(flags[Acb4000PhysicalParameterConstants.CylinderOffset..]) + 1),
            Heads = (byte)(heads + 1),
            ReducedWriteCurrent = (ushort)ReadWord(flags[Acb4000PhysicalParameterConstants.ReducedCurrentOffset..]),
            LandingZone = (byte)landing
        };
        if (!candidate.IsValid) return false;
        parameters = candidate;
        return true;
    }

    /// <summary>Reproduit les neuf octets construits en 0B68–0BAF et l'empaquetage de 0E55.</summary>
    public static void Write(Span<byte> flags, Acb4000DriveParameters parameters)
    {
        if (!parameters.IsValid) throw new ArgumentOutOfRangeException(nameof(parameters));
        if (flags.Length < Acb4000PhysicalParameterConstants.FlagCount) throw new ArgumentException(nameof(flags));
        var headIndex = parameters.Heads - 1;
        WritePair(flags[Acb4000PhysicalParameterConstants.BlockSizeOffset..], parameters.BlockSize, parameters.StepRate);
        WritePair(flags[Acb4000PhysicalParameterConstants.CylinderOffset..], parameters.Cylinders - 1, headIndex);
        WritePair(flags[Acb4000PhysicalParameterConstants.ReducedCurrentOffset..], parameters.ReducedWriteCurrent, headIndex >> Acb4000PhysicalParameterConstants.HeadUpperShift);
        // 0B98–0BA5 reuses the transformed HL from the preceding pair. It does not reload 80AC.
        flags[Acb4000PhysicalParameterConstants.DerivedOffset] = flags[Acb4000PhysicalParameterConstants.ReducedCurrentOffset];
        flags[Acb4000PhysicalParameterConstants.DerivedOffset + 1] = (byte)((flags[Acb4000PhysicalParameterConstants.ReducedCurrentOffset + 1] & Acb4000PhysicalParameterConstants.WordHighMask)
            | ((parameters.LandingZone & Acb4000ParameterConstants.LandingBeforeTrackZeroMask) != 0 ? Acb4000PhysicalParameterConstants.LandingSignFlag : 0));
        flags[Acb4000PhysicalParameterConstants.LandingOffset] = (byte)(parameters.LandingZone & Acb4000PhysicalParameterConstants.FlagMask);
    }

    private static void WritePair(Span<byte> destination, int value, int auxiliary)
    {
        destination[0] = (byte)(value & Acb4000PhysicalParameterConstants.FlagMask);
        destination[1] = (byte)(((value >> Acb4000PhysicalParameterConstants.PackedWordShift) & Acb4000PhysicalParameterConstants.WordHighMask)
            | ((auxiliary & Acb4000PhysicalParameterConstants.AuxiliaryMask) << Acb4000PhysicalParameterConstants.AuxiliaryShift));
    }

    private static int ReadWord(ReadOnlySpan<byte> pair) => pair[0]
        | ((pair[1] & Acb4000PhysicalParameterConstants.WordHighMask) << Acb4000PhysicalParameterConstants.PackedWordShift);

    private static int ReadAuxiliary(ReadOnlySpan<byte> pair) => pair[1] >> Acb4000PhysicalParameterConstants.AuxiliaryShift;
}
