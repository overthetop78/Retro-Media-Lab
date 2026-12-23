using RetroMediaLab.App.Constants.Machine;
using RetroMediaLab.App.Services.Storage;
using System.Globalization;
using System.IO;
using System.Windows.Media.Imaging;

namespace RetroMediaLab.App.Functions.Machine;

internal static class MachineCaptureFunctions
{
    internal static string Save(BitmapSource snapshot, string captureFolder, DateTime timestamp)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        StoragePaths.EnsureDirectory(captureFolder);
        var stem = timestamp.ToString(MachinePresentationConstants.CaptureTimestampFormat, CultureInfo.InvariantCulture);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(snapshot));
        while (true)
        {
            var path = UniquePath(captureFolder, stem, MachinePresentationConstants.CaptureFileExtension);
            FileStream stream;
            try { stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None); }
            catch (IOException) when (File.Exists(path)) { continue; }
            bool saved = false;
            try
            {
                using (stream) encoder.Save(stream);
                saved = true;
                return path;
            }
            finally
            {
                if (!saved) File.Delete(path);
            }
        }
    }

    private static string UniquePath(string folder, string stem, string extension)
    {
        var path = Path.Combine(folder, stem + extension);
        var suffix = MachinePresentationConstants.FirstDuplicateSuffix;
        while (File.Exists(path))
            path = Path.Combine(folder, stem + MachinePresentationConstants.FileNameSeparator + suffix++ + extension);
        return path;
    }
}
