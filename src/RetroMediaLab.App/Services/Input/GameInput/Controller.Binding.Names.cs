using RetroMediaLab.App.Services.Input.Emulation.Windows;
using RetroMediaLab.Infrastructure.Hardware.Input.Windows.GameInput;
using System.IO;
using System.Text.Json;
using RetroMediaLab.App.Services.Storage;
using RetroMediaLab.Emulation;

namespace RetroMediaLab.App.Services.Input.GameInput;

internal static class ControllerBindingNames
{
    private static readonly object Gate = new();
    private static Dictionary<string, string>? _names;
    private static IReadOnlyList<GameInputDeviceDescriptor> _lastDevices = [];
    private static Dictionary<string, string[]>? _aliases;
    private static string FilePath => Path.Combine(StoragePaths.DataDirectory, "Controllers", "binding-names.json");

    internal static string? Find(string id)
    {
        lock (Gate) return Names().GetValueOrDefault(id);
    }

    internal static IReadOnlyList<EmulationControllerState> ResolveConnectedAliases(IReadOnlyList<EmulationControllerState> controllers)
    {
        if (controllers.Count == 0) return controllers;
        lock (Gate)
            if (Names().Count == 0) return controllers;

        var devices = WindowsEmulationInputReader.GetConnectedControllerDetailsCached();
        Dictionary<string, string[]> aliasesById;
        lock (Gate)
        {
            if (_aliases is null || !SameDevices(devices, _lastDevices))
            {
                var comparer = StringComparer.OrdinalIgnoreCase;
                var connectedIds = devices.Select(device => device.Id).ToHashSet(comparer);
                var names = Names().Where(entry => !connectedIds.Contains(entry.Key)).ToLookup(entry => entry.Value, entry => entry.Key, comparer);
                _aliases = devices.Where(device => !string.IsNullOrWhiteSpace(device.ProductName))
                    .GroupBy(device => device.ProductName, comparer)
                    .Where(group => group.Count() == 1 && names.Contains(group.Key))
                    .ToDictionary(group => group.First().Id, group => names[group.Key].ToArray(), comparer);
                _lastDevices = devices;
            }
            aliasesById = _aliases;
        }
        EmulationControllerState[]? resolved = null;
        for (int index = 0; index < controllers.Count; index++)
        {
            var controller = controllers[index];
            if (!aliasesById.TryGetValue(controller.DeviceId, out var aliases)) continue;
            resolved ??= controllers.ToArray();
            resolved[index] = controller with { AlternateDeviceIds = aliases };
        }
        return resolved ?? controllers;
    }

    private static bool SameDevices(IReadOnlyList<GameInputDeviceDescriptor> left, IReadOnlyList<GameInputDeviceDescriptor> right)
    {
        if (left.Count != right.Count) return false;
        for (int index = 0; index < left.Count; index++)
            if (left[index].Id != right[index].Id || left[index].ProductName != right[index].ProductName)
                return false;
        return true;
    }

    internal static void Remember(string id, string name)
    {
        if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(name)) return;
        lock (Gate)
        {
            var names = Names();
            if (names.GetValueOrDefault(id) == name) return;
            var updated = new Dictionary<string, string>(names, StringComparer.OrdinalIgnoreCase) { [id] = name };
            try
            {
                EmulationSdk.ConfigurationFiles.WriteDocument(FilePath, updated, new JsonSerializerOptions(), ".tmp");
                _names = updated;
                _aliases = null;
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }

    private static Dictionary<string, string> Names()
    {
        if (_names is not null) return _names;
        try
        {
            if (File.Exists(FilePath) && JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(FilePath)) is { } saved)
                return _names = new(saved, StringComparer.OrdinalIgnoreCase);
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
        catch (JsonException) { }
        return _names = new(StringComparer.OrdinalIgnoreCase);
    }
}
