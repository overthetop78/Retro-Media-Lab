using System.IO;
using System.Text.Json;
using RetroMediaLab.App.Services.Storage;
using RetroMediaLab.Emulation;

namespace RetroMediaLab.App.Services.Input.GameInput;

internal static class ControllerBindingNames
{
    private static readonly object Gate = new();
    private static Dictionary<string, string>? _names;
    private static string FilePath => Path.Combine(StoragePaths.DataDirectory, "Controllers", "binding-names.json");

    internal static string? Find(string id)
    {
        lock (Gate) return Names().GetValueOrDefault(id);
    }

    internal static IReadOnlyList<EmulationControllerState> ResolveConnectedAliases(IReadOnlyList<EmulationControllerState> controllers)
    {
        if (controllers.Count == 0) return controllers;
        Dictionary<string, string> names;
        lock (Gate) names = Names();
        var missing = names.Where(entry => !controllers.Any(controller =>
            StringComparer.OrdinalIgnoreCase.Equals(controller.DeviceId, entry.Key))).ToArray();
        if (missing.Length == 0) return controllers;

        var devices = GameInputControllerReader.GetConnectedControllerDetailsCached();
        EmulationControllerState[]? resolved = null;
        for (int index = 0; index < controllers.Count; index++)
        {
            var controller = controllers[index];
            var device = devices.FirstOrDefault(candidate => StringComparer.OrdinalIgnoreCase.Equals(candidate.Id, controller.DeviceId));
            if (device is null || string.IsNullOrWhiteSpace(device.ProductName)
                || devices.Count(candidate => StringComparer.OrdinalIgnoreCase.Equals(candidate.ProductName, device.ProductName)) != 1)
                continue;
            var aliases = missing.Where(entry => StringComparer.OrdinalIgnoreCase.Equals(entry.Value, device.ProductName))
                .Select(entry => entry.Key).ToArray();
            if (aliases.Length == 0) continue;
            resolved ??= controllers.ToArray();
            resolved[index] = controller with { AlternateDeviceIds = aliases };
        }
        return resolved ?? controllers;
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
