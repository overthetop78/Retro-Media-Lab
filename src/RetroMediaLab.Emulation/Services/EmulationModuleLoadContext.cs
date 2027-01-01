using System.IO;
using System.Reflection;
using System.Runtime.Loader;
using RetroMediaLab.Emulation.Interfaces;
using RetroMediaLab.MediaEngine.Images.Reading.Decoding;

namespace RetroMediaLab.Emulation.Services;

public sealed class EmulationModuleLoadContext : AssemblyLoadContext
{
    private static readonly HashSet<string> SharedAssemblyNames = new(StringComparer.OrdinalIgnoreCase)
    {
        typeof(IEmulationModule).Assembly.GetName().Name!,
        "retromedialab.chips",
        typeof(IAudioOutput).Assembly.GetName().Name!,
        typeof(FluxDecoderRegistry).Assembly.GetName().Name!,
        "retromedialab.network"
    };

    private readonly string _entryAssemblyPath;
    private readonly string _moduleDirectory;
    private readonly AssemblyDependencyResolver _resolver;

    private EmulationModuleLoadContext(string entryAssemblyPath)
        : base($"RetroMediaLab.Emulation.Module:{Path.GetFileNameWithoutExtension(entryAssemblyPath)}", isCollectible: false)
    {
        _entryAssemblyPath = Path.GetFullPath(entryAssemblyPath);
        _moduleDirectory = Path.GetDirectoryName(_entryAssemblyPath) ?? throw new ArgumentException("The module entry assembly has no parent directory.", nameof(entryAssemblyPath));
        _resolver = new AssemblyDependencyResolver(_entryAssemblyPath);
    }

    public static Assembly LoadEntryAssembly(string entryAssemblyPath)
    {
        var context = new EmulationModuleLoadContext(entryAssemblyPath);
        return context.LoadFromAssemblyPath(context._entryAssemblyPath);
    }

    protected override Assembly? Load(AssemblyName assemblyName)
    {
        if (assemblyName.Name is not null && SharedAssemblyNames.Contains(assemblyName.Name))
            return Default.LoadFromAssemblyName(new AssemblyName(assemblyName.Name));

        var path = _resolver.ResolveAssemblyToPath(assemblyName) ?? DirectDependencyPath(assemblyName);
        return path is null ? null : LoadFromAssemblyPath(EnsurePackagePath(path));
    }

    protected override nint LoadUnmanagedDll(string unmanagedDllName)
    {
        var path = _resolver.ResolveUnmanagedDllToPath(unmanagedDllName);
        return path is null ? nint.Zero : LoadUnmanagedDllFromPath(EnsurePackagePath(path));
    }

    private string? DirectDependencyPath(AssemblyName assemblyName)
    {
        if (string.IsNullOrWhiteSpace(assemblyName.Name)
            || assemblyName.Name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            return null;
        var path = Path.Combine(_moduleDirectory, assemblyName.Name + ".dll");
        return File.Exists(path) ? path : null;
    }

    private string EnsurePackagePath(string path)
    {
        var fullPath = Path.GetFullPath(path);
        var relative = Path.GetRelativePath(_moduleDirectory, fullPath);
        if (Path.IsPathRooted(relative) || relative == ".."
            || relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal)
            || (File.GetAttributes(fullPath) & FileAttributes.ReparsePoint) != 0)
            throw new InvalidDataException($"Module dependency must be a regular file inside '{_moduleDirectory}': '{fullPath}'.");
        return fullPath;
    }
}
