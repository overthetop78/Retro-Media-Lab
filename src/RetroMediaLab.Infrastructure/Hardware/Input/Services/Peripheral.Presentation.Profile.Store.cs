using System.IO;
using RetroMediaLab.Infrastructure.Hardware.Input.Constants;
using System.Text.Json;
using RetroMediaLab.Infrastructure.Hardware.Input.Contracts;

namespace RetroMediaLab.Infrastructure.Hardware.Input.Services;

internal static class PeripheralPresentationProfileStore
{
    private static readonly object Sync = new();

    private static Dictionary<string, PeripheralPresentationProfile>?
        _profiles;

    private static string? _filePath;

    private static Action<
        string,
        Dictionary<string, PeripheralPresentationProfile>>?
        _writeDocument;

    internal static void Configure(
        string filePath,
        Action<
            string,
            Dictionary<string, PeripheralPresentationProfile>>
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

    internal static IReadOnlyDictionary<string, string> GetModels()
    {
        lock (Sync)
        {
            return Profiles().ToDictionary(
                item => item.Key,
                item => item.Value.PeripheralId,
                StringComparer.OrdinalIgnoreCase);
        }
    }

    internal static bool TryGet(
        string deviceId,
        out PeripheralPresentationProfile profile)
    {
        lock (Sync)
        {
            return Profiles().TryGetValue(
                deviceId,
                out profile!);
        }
    }

    internal static void Set(
        string deviceId,
        string peripheralId,
        string displayName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(deviceId);
        ArgumentException.ThrowIfNullOrWhiteSpace(peripheralId);

        lock (Sync)
        {
            var updated = new Dictionary<
                string,
                PeripheralPresentationProfile>(
                    Profiles(),
                    StringComparer.OrdinalIgnoreCase)
            {
                [deviceId] = new(
                    peripheralId,
                    displayName)
            };

            Save(updated);
            _profiles = updated;
        }
    }

    internal static void Remove(string deviceId)
    {
        lock (Sync)
        {
            var updated = new Dictionary<
                string,
                PeripheralPresentationProfile>(
                    Profiles(),
                    StringComparer.OrdinalIgnoreCase);

            if (!updated.Remove(deviceId))
                return;

            Save(updated);
            _profiles = updated;
        }
    }

    private static Dictionary<
        string,
        PeripheralPresentationProfile> Profiles()
        => _profiles ??= Load();

    private static Dictionary<
        string,
        PeripheralPresentationProfile> Load()
    {
        try
        {
            if (_filePath is not null
                && File.Exists(_filePath))
            {
                var profiles = JsonSerializer.Deserialize<
                    Dictionary<string, PeripheralPresentationProfile>>(
                        File.ReadAllText(_filePath));

                if (profiles is not null)
                {
                    return new(
                        profiles,
                        StringComparer.OrdinalIgnoreCase);
                }
            }
        }
        catch (Exception exception)
            when (exception is IOException
                or UnauthorizedAccessException
                or JsonException)
        {
        }

        return new(StringComparer.OrdinalIgnoreCase);
    }

    private static void Save(
        Dictionary<string, PeripheralPresentationProfile> profiles)
    {
        if (_filePath is null || _writeDocument is null)
        {
            throw new InvalidOperationException(
                PeripheralPresentationStorageConstants.NotConfigured);
        }

        _writeDocument(_filePath, profiles);
    }
}
