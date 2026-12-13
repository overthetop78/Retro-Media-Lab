using RetroMediaLab.App.Constants.Controls.Visual;

namespace RetroMediaLab.App.Constants.Emulation;

internal static class EmulationInputSettingsConstants
{
    internal const int VisualizationPollingMilliseconds = 33;
    internal const string ControllerVisualResourceKeyPrefix = "Emulation.Controller.Visual.Model.";
    internal const string ControllerVisualChoiceKeySeparator = ":";
    internal const string NetPlayControllerId = "NetPlayController";
    internal const string ConfigureInMouseTabResourceKey = "Emulation.Controller.ConfigureInMouseTab";
    internal const string ConfigureInKeyboardTabResourceKey = "Emulation.Controller.ConfigureInKeyboardTab";
    internal const string NoneControllerResourceKey = "Emulation.Controller.None";
    internal const string KeyboardControllerId = "Keyboard";
    internal const string MouseControllerId = "Mouse";
    internal static string KeyboardIcon => IconGlyphs.Keyboard;
    internal static string MouseIcon => IconGlyphs.Mouse;
    internal static string ControllerIcon => IconGlyphs.Controller;
    internal static string InformationIcon => IconGlyphs.Information;
}
