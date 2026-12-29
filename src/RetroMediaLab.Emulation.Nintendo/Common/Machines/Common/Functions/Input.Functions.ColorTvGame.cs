using ComputerControls = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ComputerTvGame.Functions.ComputerTvGameInputFunctions;
using ComputerSettings = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ComputerTvGame.Constants.ComputerTvGameConfigurationConstants;
using BlockControls = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGameBlockKuzushi.Functions.BlockKuzushiInputFunctions;
using BlockSettings = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGameBlockKuzushi.Constants.BlockKuzushiConfigurationConstants;
using Racing112Controls = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGameRacing112.Functions.Racing112InputFunctions;
using Racing112Settings = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGameRacing112.Constants.Racing112ConfigurationConstants;
using Controls6 = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGame6.Functions.ColorTvGame6InputFunctions;
using Controls15 = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGame15.Functions.ColorTvGame15InputFunctions;
using Constants6 = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGame6.Constants.ColorTvGame6ConfigurationConstants;
using Constants15 = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGame15.Constants.ColorTvGame15ConfigurationConstants;

namespace RetroMediaLab.Emulation.Nintendo.Common.Machines.Common.Functions;

internal static partial class InputSettingsFunctions
{
    private static bool IsColorTvGame(Model model) => model.Id is ModelConstants.ComputerTvGame or ModelConstants.ColorTvGame6 or ModelConstants.ColorTvGame15 or ModelConstants.ColorTvGameRacing112 or ModelConstants.ColorTvGameBlockKuzushi;
    private static MachineConfiguration PrepareColorTvGameInput(MachineConfiguration configuration) =>
        configuration.Model == ModelConstants.ComputerTvGame ? ComputerControls.Prepare(configuration) : configuration.Model == ModelConstants.ColorTvGameBlockKuzushi ? BlockControls.Prepare(configuration) : configuration.Model == ModelConstants.ColorTvGameRacing112 ? Racing112Controls.Prepare(configuration) : configuration.Model == ModelConstants.ColorTvGame15 ? Controls15.Prepare(configuration) : Controls6.Prepare(configuration);
    private static IReadOnlyList<InputBindingDefinition> ColorTvGameDefinitions(Model model, int port) =>
        model.Id == ModelConstants.ComputerTvGame ? ComputerControls.Definitions(port) : model.Id == ModelConstants.ColorTvGameBlockKuzushi ? BlockControls.Definitions(port) : model.Id == ModelConstants.ColorTvGameRacing112 ? Racing112Controls.Definitions(port) : model.Id == ModelConstants.ColorTvGame15 ? Controls15.Definitions(port) : Controls6.Definitions(port);
    private static string ColorTvGameTabName(Model model, int port) =>
        model.Id == ModelConstants.ComputerTvGame ? ComputerControls.TabName(port) : model.Id == ModelConstants.ColorTvGameBlockKuzushi ? BlockControls.TabName(port) : model.Id == ModelConstants.ColorTvGameRacing112 ? Racing112Controls.TabName(port) : model.Id == ModelConstants.ColorTvGame15 ? Controls15.TabName(port) : Controls6.TabName(port);
    private static string ColorTvGameVisualId(Model model, int port) =>
        model.Id == ModelConstants.ComputerTvGame ? ComputerControls.VisualId(port) : model.Id == ModelConstants.ColorTvGameBlockKuzushi ? BlockControls.VisualId(port) : model.Id == ModelConstants.ColorTvGameRacing112 ? Racing112Controls.VisualId(port) : model.Id == ModelConstants.ColorTvGame15 ? Controls15.VisualId(port) : Controls6.VisualId(port);
    private static int ColorTvGameOptionsGroup(Model model) =>
        model.Id == ModelConstants.ComputerTvGame ? ComputerSettings.OptionsGroup : model.Id == ModelConstants.ColorTvGameBlockKuzushi ? BlockSettings.OptionsGroup : model.Id == ModelConstants.ColorTvGameRacing112 ? Racing112Settings.OptionsGroup : model.Id == ModelConstants.ColorTvGame15 ? Constants15.OptionsGroup : Constants6.OptionsGroup;
    private static string ColorTvGameOptionsResource(Model model) =>
        RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Constants.NintendoEmuResourceConstants.Options;
}
