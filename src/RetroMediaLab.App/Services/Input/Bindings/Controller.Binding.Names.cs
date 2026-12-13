using System.IO;
using RetroMediaLab.App.Constants.Input.Bindings;
using System.Text.Json;
using RetroMediaLab.App.Services.Storage;
using RetroMediaLab.Emulation;

namespace RetroMediaLab.App.Services.Input.Bindings;

internal static class ControllerBindingNames
{
    private static readonly object Gate = new();

    private static Dictionary<string, string>? _names;

    private static string FilePath => Path.Combine(
        StoragePaths.DataDirectory,
        ControllerBindingStorageConstants.DirectoryName,
        ControllerBindingStorageConstants.FileName);

    internal static string? Find(string id)
    {
        lock (Gate)
            return Names().GetValueOrDefault(id);
    }

    internal static void Remember(string id, string name)
    {
        if (string.IsNullOrWhiteSpace(id) ||
            string.IsNullOrWhiteSpace(name))
            return;

        lock (Gate)
        {
            var names = Names();

            if (names.GetValueOrDefault(id) == name)
                return;

            var updated = new Dictionary<string, string>(
                names,
                StringComparer.OrdinalIgnoreCase)
            {
                [id] = name
            };

            try
            {
                EmulationSdk.ConfigurationFiles.WriteDocument(
                    FilePath,
                    updated,
                    new JsonSerializerOptions(),
                    ControllerBindingStorageConstants.TemporarySuffix);

                _names = updated;
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }
    }

    private static Dictionary<string, string> Names()
    {
        if (_names is not null)
            return _names;

        try
        {
            if (File.Exists(FilePath) &&
                JsonSerializer.Deserialize<
                    Dictionary<string, string>>(
                        File.ReadAllText(FilePath))
                    is { } saved)
            {
                return _names = new(
                    saved,
                    StringComparer.OrdinalIgnoreCase);
            }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
        catch (JsonException)
        {
        }

        return _names = new(
            StringComparer.OrdinalIgnoreCase);
    }
}
