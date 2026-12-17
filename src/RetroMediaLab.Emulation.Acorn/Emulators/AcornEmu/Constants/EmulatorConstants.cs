namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Constants;

/// <summary>Identité stable du cœur interne ; ses ROM sont toujours fournies séparément par l'utilisateur.</summary>
internal static class EmulatorConstants
{
    internal const int StateFormatVersion = 1;
    /// <summary>Nom invariant de la ROM MOS dans les réglages BBC.</summary>
    internal const string SystemFirmwareLabel = "Emulation.Acorn.Firmware.Mos";

    internal const string Id = "acornemu";
    internal const string Name = "AcornEmu";
    internal const string Version = "0.1.0";
    internal const string SystemFirmware = "acornemu.mos";
    internal const string BasicFirmware = "acornemu.basic";
    internal const string CharacterFirmware = "acornemu.characters";
    internal const string Arm26Execution = "acornemu.arm26-execution";
    internal const string Arm26Interpreter = "interpreter";
    internal const string Arm26Dynarec = "dynarec";
    internal const string Arm26ExecutionResource = "Emulation.Acorn.Arm26.Execution";
    internal const string Arm26InterpreterResource = "Emulation.Acorn.Arm26.Interpreter";
    internal const string Arm26DynarecResource = "Emulation.Acorn.Arm26.Dynarec";

    /// <summary>Choix de raccordement matériel, indépendant des filtres de présentation de l'application.</summary>
    internal const string VideoOutput = "acornemu.video-output";
    internal const string UhfOutput = "uhf";
    internal const string MonochromeOutput = "composite-mono";
    internal const string ColourCompositeOutput = "composite-colour";
    internal const string RgbOutput = "rgb";
    internal static IReadOnlyList<string> VideoOutputs { get; } = Array.AsReadOnly<string>([UhfOutput, MonochromeOutput, ColourCompositeOutput, RgbOutput]);
}
