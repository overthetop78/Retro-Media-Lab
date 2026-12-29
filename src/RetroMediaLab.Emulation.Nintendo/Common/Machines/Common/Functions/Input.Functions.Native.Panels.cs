namespace RetroMediaLab.Emulation.Nintendo.Common.Machines.Common.Functions;

internal static partial class InputSettingsFunctions
{
    private static bool IsNativePanelMachine(Model model) => NativePanelCatalog.All.ContainsKey(model.Id);
    private static MachineConfiguration PrepareNativePanelInput(MachineConfiguration configuration) =>
        NativePanelCatalog.All[configuration.Model].Prepare(configuration);
    private static IReadOnlyList<InputBindingDefinition> NativePanelDefinitions(Model model, int port) =>
        NativePanelCatalog.All[model.Id].Definitions(port);
    private static string NativePanelTabName(Model model, int port) => NativePanelCatalog.All[model.Id].TabName(port);
    private static string NativePanelVisualId(Model model, int port) => NativePanelCatalog.All[model.Id].VisualId(port);
    private static int NativePanelOptionsGroup(Model model) => NativePanelCatalog.All[model.Id].OptionsGroup;
    private static string NativePanelOptionsResource(Model model) =>
        RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Constants.NintendoEmuResourceConstants.Options;
}
