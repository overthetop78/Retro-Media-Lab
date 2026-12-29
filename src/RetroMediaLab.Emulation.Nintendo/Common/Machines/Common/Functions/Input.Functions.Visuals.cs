namespace RetroMediaLab.Emulation.Nintendo.Common.Machines.Common.Functions;

internal static partial class InputSettingsFunctions
{
    private static IReadOnlyList<string>? CompatibleVisualIds(PeripheralCategory type, Model model) =>
        type == PeripheralCategory.Joystick ? ControllerVisualCatalog.Get(model.Id).VisualIds : null;
    private static string? DefaultVisualId(PeripheralCategory type, Model model) => CompatibleVisualIds(type, model)?.FirstOrDefault();
    private static IReadOnlyDictionary<EmulationControllerVisualControl, string>? VisualCommandIds(PeripheralCategory type, Model model) =>
        type == PeripheralCategory.Joystick ? ControllerVisualCatalog.Get(model.Id).Commands : null;
    private static string ControllerResourceKey(PeripheralCategory type, Model model) =>
        type == PeripheralCategory.Joystick ? ControllerVisualCatalog.Get(model.Id).ResourceKey
            : ControllerVisualCatalog.CategoryResources.GetValueOrDefault(type, $"Emulation.Controller.{type}");
}
