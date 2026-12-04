using System.IO;
namespace RetroMediaLab.AudioPresentation.Services;

public interface IAudioProfileFiles
{
    bool Exists(string path);
    string Read(string path);
    void WriteAtomically(string path, Action<Stream> write);
    void Delete(string path);
}

internal sealed class AudioProfileFiles : IAudioProfileFiles
{
    public bool Exists(string path) => File.Exists(path);
    public string Read(string path) => File.ReadAllText(path);
    public void Delete(string path) => File.Delete(path);
    public void WriteAtomically(string path, Action<Stream> write)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temporary = path + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                write(stream);
                stream.Flush(flushToDisk: true);
            }
            File.Move(temporary, path, overwrite: true);
        }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
    }
}
