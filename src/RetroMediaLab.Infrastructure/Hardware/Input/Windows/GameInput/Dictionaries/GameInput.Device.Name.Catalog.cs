using RetroMediaLab.Infrastructure.Hardware.Input.Windows;
using RetroMediaLab.Infrastructure.Hardware.Input.Windows.GameInput;
namespace RetroMediaLab.Infrastructure.Hardware.Input.Windows.GameInput;

internal static class GameInputDeviceNameCatalog
{
    private static readonly IReadOnlyDictionary<uint, string> KnownDevices =
        new Dictionary<uint, string>
        {
            [Key(0x045E, 0x028E)] = "Xbox 360 Controller for Windows",
            [Key(0x045E, 0x0B12)] = "Xbox Series X Controller",
            [Key(0x10F5, 0x7122)] = "Xbox Rematch Core Wired Controller- Black",
            [Key(0x0810, 0xE501)] = "SEGA Mega Drive 6 boutons",
            [Key(0x0079, 0x0006)] = "Manette Nintendo 64",
            [Key(0x054C, 0x05C4)] = "DUALSHOCK 4 Wireless Controller",
            [Key(0x054C, 0x09CC)] = "DUALSHOCK 4 Wireless Controller",
            [Key(0x054C, 0x0CE6)] = "DualSense Wireless Controller"
        };

    private static readonly IReadOnlySet<uint> AmbiguousDevices = new HashSet<uint>
    {
        Key(0x081F, 0xE401)
    };

    internal static string ResolveProductName(ushort vendorId, ushort productId, string? windowsName, string? databaseName, string? gameInputName)
    {
        var key = Key(vendorId, productId);
        if (AmbiguousDevices.Contains(key))
            return $"Manette rétro USB ({vendorId:X4}:{productId:X4})";
        if (KnownDevices.TryGetValue(key, out var known)) return known;
        foreach (var candidate in new[] { windowsName, databaseName, gameInputName })
            if (!string.IsNullOrWhiteSpace(candidate) &&
                !WindowsDeviceNameResolver.IsTransportOrGenericName(candidate))
                return candidate.Trim();
        return $"Controller {vendorId:X4}:{productId:X4}";
    }

    private static uint Key(ushort vendorId, ushort productId) => ((uint)vendorId << 16) | productId;
}
