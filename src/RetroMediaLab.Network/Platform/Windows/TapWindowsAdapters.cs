using System.Net.NetworkInformation;
using System.Runtime.Versioning;
using System.Security;
using Microsoft.Win32;

namespace RetroMediaLab.Network.Platform.Windows;

public static class TapWindowsAdapters
{
    private const string NetworkAdapterClass =
        @"SYSTEM\CurrentControlSet\Control\Class\{4D36E972-E325-11CE-BFC1-08002BE10318}";
    private const string TapComponentId = "tap0901";

    public sealed record Adapter(Guid Id, string Name);

    public static IReadOnlyList<Adapter> List()
    {
        if (!OperatingSystem.IsWindows())
            return [];
        try
        {
            return ListWindows();
        }
        catch (Exception error) when (error is SecurityException or UnauthorizedAccessException)
        {
            return [];
        }
    }

    [SupportedOSPlatform("windows")]
    private static IReadOnlyList<Adapter> ListWindows()
    {
        using var adapters = Registry.LocalMachine.OpenSubKey(NetworkAdapterClass);
        if (adapters is null)
            return [];

        var interfaceNames = new Dictionary<Guid, string>();
        foreach (var networkInterface in NetworkInterface.GetAllNetworkInterfaces())
            if (Guid.TryParse(networkInterface.Id, out Guid id))
                interfaceNames.TryAdd(id, networkInterface.Name);

        var result = new Dictionary<Guid, Adapter>();
        foreach (string key in adapters.GetSubKeyNames())
        {
            if (key.Length != 4 || key.Any(character => !char.IsAsciiDigit(character)))
                continue;
            using var adapter = adapters.OpenSubKey(key);
            if (adapter is null || !string.Equals(adapter.GetValue("ComponentId") as string, TapComponentId, StringComparison.OrdinalIgnoreCase)
                || !Guid.TryParse(adapter.GetValue("NetCfgInstanceId") as string, out Guid id))
                continue;

            string name = interfaceNames.GetValueOrDefault(id) ?? (adapter.GetValue("DriverDesc") as string) ?? id.ToString("B");
            result.TryAdd(id, new Adapter(id, name));
        }
        return result.Values.OrderBy(adapter => adapter.Name, StringComparer.OrdinalIgnoreCase).ToArray();
    }
}
