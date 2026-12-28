using Acb4000FormatConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000FormatConstants;
using Acb4000CommandOptionConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000CommandOptionConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Services;

/// <summary>Options de la commande FORMAT UNIT, OEM 6.3.1.4, sans effet sur le support.</summary>
public readonly record struct Acb4000FormatRequest
{
    [System.Text.Json.Serialization.JsonInclude]
    public int Unit { get; private init; }
    [System.Text.Json.Serialization.JsonInclude]
    public byte Fill { get; private init; }
    [System.Text.Json.Serialization.JsonInclude]
    public bool HasDefectList { get; private init; }
    [System.Text.Json.Serialization.JsonInclude]
    public Acb4000FormatGeometry Geometry { get; private init; }

    private Acb4000FormatRequest(int unit, byte fill, bool defects, Acb4000FormatGeometry geometry)
    {
        Unit = unit;
        Fill = fill;
        HasDefectList = defects;
        Geometry = geometry;
    }

    public static bool TryDecode(ReadOnlySpan<byte> command, Acb4000DriveParameters parameters,
        out Acb4000FormatRequest request, bool expandedCommandSet = false)
    {
        request = default;
        var controlMask = expandedCommandSet ? Acb4000CommandOptionConstants.LinkedControlMask : byte.MaxValue;
        if (command.Length != Acb4000FormatConstants.CommandLength || command[0] != Acb4000FormatConstants.Opcode || (command[Acb4000FormatConstants.ControlOffset] & controlMask) != 0)
            return false;
        var options = command[Acb4000FormatConstants.OptionsOffset] & Acb4000FormatConstants.OptionsMask;
        var defects = (options & Acb4000FormatConstants.DefectDataMask) != 0;
        var complete = (options & Acb4000FormatConstants.CompleteDefectsMask) != 0;
        var extended = (options & Acb4000FormatConstants.ExtendedOptionsMask) != 0;
        var uniqueFill = (options & Acb4000FormatConstants.UniqueFillMask) != 0;
        if ((options & Acb4000FormatConstants.DefectEncodingMask) != 0 || defects != complete
            || (defects || uniqueFill) && !extended) return false;
        if (!Acb4000FormatGeometry.TryCreate(parameters, command[Acb4000FormatConstants.InterleaveHighOffset],
            command[Acb4000FormatConstants.InterleaveLowOffset], out var geometry)) return false;
        request = new(command[Acb4000FormatConstants.OptionsOffset] >> Acb4000FormatConstants.UnitShift,
            uniqueFill ? command[Acb4000FormatConstants.FillOffset] : Acb4000FormatConstants.DefaultFill, defects, geometry);
        return true;
    }
}
