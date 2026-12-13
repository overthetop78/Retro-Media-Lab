namespace RetroMediaLab.Infrastructure.Hardware.Input.Windows.RawGameController;

internal static class RawGameControllerConstants
{
    internal const string DeviceIdPrefix = "rawgamecontroller:";
    internal const string DeviceIdFormat = "{0:X4}:{1:X4}:{2}";
    internal const string DuplicateNameFormat = "{0} #{1}";
    internal const ushort GenericDesktopUsagePage = 1;
    internal const ushort GamepadUsage = 5;
}