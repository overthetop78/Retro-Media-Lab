using System.IO;
using System.IO.MemoryMappedFiles;
using System.Security.Cryptography;
using System.Text;

namespace RetroMediaLab.Emulation.Functions;

internal static partial class EmulationHostProtocolFunctions
{
    internal static MemoryMappedFile CreateSharedVideoMemory(string name, long capacity)
        => OperatingSystem.IsWindows()
            ? MemoryMappedFile.CreateNew(name, capacity, MemoryMappedFileAccess.ReadWrite)
            : CreateFileBackedVideoMemory(name, capacity);

    internal static MemoryMappedFile OpenSharedVideoMemory(string name, MemoryMappedFileAccess access)
        => OperatingSystem.IsWindows()
            ? MemoryMappedFile.OpenExisting(name, access == MemoryMappedFileAccess.Read
                ? MemoryMappedFileRights.Read : MemoryMappedFileRights.ReadWrite)
            : OpenFileBackedVideoMemory(name, access);

    internal static MemoryMappedFile OpenFileBackedVideoMemory(string name, MemoryMappedFileAccess access)
    {
        var file = new FileStream(SharedVideoFilePath(name), FileMode.Open,
            access == MemoryMappedFileAccess.Read ? FileAccess.Read : FileAccess.ReadWrite,
            FileShare.ReadWrite | FileShare.Delete);
        try
        {
            return MemoryMappedFile.CreateFromFile(file, mapName: null, capacity: 0,
                access, HandleInheritability.None, leaveOpen: false);
        }
        catch
        {
            file.Dispose();
            throw;
        }
    }

    internal static string SharedVideoFilePath(string name)
        => Path.Combine(Path.GetTempPath(), EmulationHostProtocolConstants.SharedVideoFilePrefix
            + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(name))));

    internal static MemoryMappedFile CreateFileBackedVideoMemory(string name, long capacity)
    {
        var options = new FileStreamOptions
        {
            Mode = FileMode.CreateNew,
            Access = FileAccess.ReadWrite,
            Share = FileShare.ReadWrite | FileShare.Delete,
            Options = FileOptions.DeleteOnClose
        };
        if (!OperatingSystem.IsWindows())
            options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;

        var file = new FileStream(SharedVideoFilePath(name), options);
        try
        {
            file.SetLength(capacity);
            return MemoryMappedFile.CreateFromFile(file, mapName: null, capacity,
                MemoryMappedFileAccess.ReadWrite, HandleInheritability.None, leaveOpen: false);
        }
        catch
        {
            file.Dispose();
            throw;
        }
    }
}
