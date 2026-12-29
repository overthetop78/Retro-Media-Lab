namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ComputerTvGame.Constants;

internal static class ComputerTvGameConfigurationConstants
{
    internal const string Model = "ComputerTvGame";
    internal const string ResourcePrefix = "Emulation.Nintendo.ComputerTvGame.";
    internal const string Prefix = "nintendoemu.computer-tv-game.";
    internal const int InputGroupCount = 3, OptionsGroup = 2;
    internal const string Rom13 = Prefix + "rom13", Rom12 = Prefix + "rom12", Rom11 = Prefix + "rom11";
    internal const string CpuResource = "Emulation.Nintendo.Hardware.MitsubishiM58710S";
    internal const string VideoResource = "Emulation.Nintendo.Hardware.MitsubishiM58741P";
    internal const string RamResource = ResourcePrefix + "RamSize";
    internal const string AudioResource = ResourcePrefix + "Beeper";
    internal static readonly string[] RomFields = [Rom13, Rom12, Rom11];
    internal static readonly string[] RomNames = ["13.ic13", "12.ic12", "11.ic11"];
    internal static readonly string[] RomSha1 = ["b7e568c3503722143815b051de2dd3b60cde635a", "d3bf755104f2fcbc99ebdc9556b3f42cdfacf94e", "4e11699dfee0e34c67872427372ea0b33bd16d09"];
}
