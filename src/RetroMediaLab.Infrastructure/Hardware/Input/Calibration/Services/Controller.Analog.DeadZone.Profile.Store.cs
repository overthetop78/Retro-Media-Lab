using System.IO;
using System.Text.Json;

namespace RetroMediaLab.Infrastructure.Hardware.Input.Calibration;

internal static class ControllerAnalogDeadZoneProfileStore
{
    private static readonly object Sync = new();

    private static Dictionary<string, ControllerAnalogDeadZoneProfile>?
        _profiles;

    private static string? _filePath;

    private static Action<
        string,
        Dictionary<string, ControllerAnalogDeadZoneProfile>>?
        _writeDocument;

    internal static void Configure(
        string filePath,
        Action<
            string,
            Dictionary<string, ControllerAnalogDeadZoneProfile>>
            writeDocument)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        ArgumentNullException.ThrowIfNull(writeDocument);

        lock (Sync)
        {
            var fullPath = Path.GetFullPath(filePath);

            if (!string.Equals(
                    _filePath,
                    fullPath,
                    StringComparison.Ordinal))
            {
                _profiles = null;
            }

            _filePath = fullPath;
            _writeDocument = writeDocument;
        }
    }

    internal static ControllerAnalogDeadZoneProfile Get(
        string deviceId)
    {
        if (string.IsNullOrWhiteSpace(deviceId))
            return ControllerAnalogDeadZoneProfile.Default;

        lock (Sync)
        {
            return Profiles()
                .GetValueOrDefault(
                    deviceId,
                    ControllerAnalogDeadZoneProfile.Default)
                .Normalize();
        }
    }

    internal static void Preview(
        string deviceId,
        ControllerAnalogDeadZoneProfile profile)
    {
        if (string.IsNullOrWhiteSpace(deviceId))
            return;

        lock (Sync)
            Profiles()[deviceId] = profile.Normalize();
    }

    internal static void Save(
        string deviceId,
        ControllerAnalogDeadZoneProfile profile)
    {
        if (string.IsNullOrWhiteSpace(deviceId))
            return;

        lock (Sync)
        {
            if (_filePath is null || _writeDocument is null)
            {
                throw new InvalidOperationException(
                    ControllerAnalogDeadZoneConstants.StorageNotConfigured);
            }

            Profiles()[deviceId] = profile.Normalize();

            _writeDocument(_filePath, Profiles());
        }
    }

    private static Dictionary<string, ControllerAnalogDeadZoneProfile>
        Profiles()
        => _profiles ??= Load();

    private static Dictionary<string, ControllerAnalogDeadZoneProfile>
        Load()
    {
        try
        {
            if (_filePath is null || !File.Exists(_filePath))
                return new(StringComparer.OrdinalIgnoreCase);

            var profiles = JsonSerializer.Deserialize<
                Dictionary<string, ControllerAnalogDeadZoneProfile>>(
                    File.ReadAllText(_filePath));

            return profiles is null
                ? new(StringComparer.OrdinalIgnoreCase)
                : new(
                    profiles.ToDictionary(
                        item => item.Key,
                        item => item.Value.Normalize()),
                    StringComparer.OrdinalIgnoreCase);
        }
        catch (Exception exception)
            when (exception is IOException
                or JsonException
                or NotSupportedException)
        {
            return new(StringComparer.OrdinalIgnoreCase);
        }
    }
}
