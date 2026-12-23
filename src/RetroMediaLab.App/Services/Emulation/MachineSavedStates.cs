using System.IO;
using RetroMediaLab.Emulation.Interfaces;
using RetroMediaLab.Emulation.Functions;

namespace RetroMediaLab.App.Services.Emulation;

internal sealed class MachineSavedStates(Func<IEmulationSavedStates> states, string path, Func<string, bool>? exists = null, Action<string>? createDirectory = null)
{
    private readonly Func<string, bool> _exists = exists ?? File.Exists;
    private readonly Action<string> _createDirectory = createDirectory ?? (directory => EmulationStoragePathFunctions.EnsureDirectory(directory));

    internal bool IsSupported => states().IsSupported;
    internal bool IsAvailable => IsSupported && _exists(path);

    internal Task<bool> SaveAsync(CancellationToken cancellationToken = default) => SaveAsync(path, cancellationToken);

    internal async Task<bool> SaveAsync(string destination, CancellationToken cancellationToken = default)
    {
        var current = states();
        if (!current.IsSupported) return false;
        cancellationToken.ThrowIfCancellationRequested();
        var folder = Path.GetDirectoryName(destination);
        if (!string.IsNullOrWhiteSpace(folder)) _createDirectory(folder);
        await current.SaveAsync(destination, cancellationToken);
        return true;
    }

    internal Task<bool> LoadAsync(CancellationToken cancellationToken = default) => LoadAsync(path, cancellationToken);

    internal async Task<bool> LoadAsync(string source, CancellationToken cancellationToken = default)
    {
        var current = states();
        if (!current.IsSupported || !_exists(source)) return false;
        cancellationToken.ThrowIfCancellationRequested();
        await current.LoadAsync(source, cancellationToken);
        return true;
    }
}
