namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGameBlockKuzushi.Constants;

internal static class BlockKuzushiConfigurationConstants
{
    internal const string Model = "ColorTvGameBlockKuzushi", Prefix = "nintendoemu.block-kuzushi.";
    internal const string Game = Prefix + "game", Balls = Prefix + "balls";
    internal const string ResourcePrefix = "Emulation.Nintendo.BlockKuzushi.";
    internal const string ResourceController = ResourcePrefix + "Controller";
    internal const string HardwareResource = "Emulation.Nintendo.Hardware.MitsubishiM58821P";
    internal const string VisualId = PeripheralHardwareIds.NintendoBlockKuzushiControls;
    internal const string OptionsVisualId = PeripheralHardwareIds.NintendoBlockKuzushiOptions;
    internal const int InputGroupCount = 2, OptionsGroup = 1;
}
