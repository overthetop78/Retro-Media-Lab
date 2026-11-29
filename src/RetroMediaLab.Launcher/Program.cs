using System.IO;
using System.Reflection;
using System.Runtime.Loader;

namespace RetroMediaLab.Launcher;

internal static class Program
{
    private static readonly string LibraryDirectory = Path.Combine(AppContext.BaseDirectory, "lib");
    private static readonly string VeldridDirectory = Path.Combine(LibraryDirectory, "Veldrid");
    private static readonly string VeldridDependencies = Path.Combine(VeldridDirectory, "Dependencies");
    private static readonly AssemblyLoadContext VeldridContext = new VeldridLoadContext();

    [STAThread]
    private static int Main(string[] args)
    {
        AssemblyLoadContext.Default.Resolving += ResolveAssembly;
        AddLibraryDirectoriesToPath();

        return LauncherPolicy.Run(AppContext.BaseDirectory, args, path => AssemblyLoadContext.Default.LoadFromAssemblyPath(path).EntryPoint);
    }

    private static Assembly? ResolveAssembly(AssemblyLoadContext context, AssemblyName name)
    {
        if (name.Name is "Veldrid" or "Veldrid.SPIRV" or "Veldrid.MetalBindings" or "Veldrid.OpenGLBindings"
            && Directory.Exists(VeldridDependencies))
            return VeldridContext.LoadFromAssemblyName(name);

        var path = LauncherPolicy.ResolveAssemblyPath(AppContext.BaseDirectory, name, File.Exists, Directory.Exists,
            (directory, pattern) => Directory.EnumerateFiles(directory, pattern, SearchOption.AllDirectories)
                .Where(file => !file.StartsWith(VeldridDependencies + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)));
        return path is null ? null : context.LoadFromAssemblyPath(path);
    }

    private sealed class VeldridLoadContext() : AssemblyLoadContext("RetroMediaLab.Veldrid")
    {
        protected override Assembly? Load(AssemblyName name)
        {
            if (name.Name is not { } assemblyName) return null;
            bool privateDependency = assemblyName.StartsWith("Vortice.", StringComparison.OrdinalIgnoreCase)
                || assemblyName.StartsWith("SharpGen.", StringComparison.OrdinalIgnoreCase);
            string directory = privateDependency ? VeldridDependencies : VeldridDirectory;
            string path = Path.Combine(directory, assemblyName + ".dll");
            if (privateDependency || File.Exists(path)) return LoadFromAssemblyPath(path);
            return null;
        }
    }

    private static void AddLibraryDirectoriesToPath()
    {
        if (!Directory.Exists(LibraryDirectory)) return;
        var directories = Directory.EnumerateDirectories(LibraryDirectory, "*", SearchOption.AllDirectories).Prepend(LibraryDirectory);
        var currentPath = Environment.GetEnvironmentVariable("PATH");
        Environment.SetEnvironmentVariable("PATH", string.Join(Path.PathSeparator, directories.Append(currentPath)));
    }
}
