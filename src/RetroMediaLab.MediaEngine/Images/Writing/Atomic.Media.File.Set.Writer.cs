using System.IO;
using RetroMediaLab.MediaEngine.Constants;

namespace RetroMediaLab.MediaEngine.Images.Writing;

internal static class AtomicMediaFileSetWriter
{
    public static Task WriteAsync(
        IReadOnlyDictionary<string,
            Func<Stream, CancellationToken, Task>> files,
        CancellationToken cancellationToken = default,
        bool replaceExisting = true,
        IReadOnlyDictionary<string, long>? preallocationSizes = null)
    {
        ArgumentNullException.ThrowIfNull(files);

        var entries = files.ToArray();

        foreach (var entry in entries)
            ArgumentNullException.ThrowIfNull(entry.Value);

        var outputs = entries
            .Select(entry => CreateOutput(entry.Key))
            .ToArray();

        return WriteCoreAsync(
            outputs,
            async (token) =>
            {
                for (int i = 0; i < outputs.Length; i++)
                {
                    token.ThrowIfCancellationRequested();

                    await using var stream = OpenOutput(
                        outputs[i],
                        preallocationSizes);

                    await entries[i].Value(
                        stream,
                        token).ConfigureAwait(false);
                }
            },
            cancellationToken,
            replaceExisting);
    }

    public static Task WriteTogetherAsync(
        IReadOnlyList<string> files,
        Func<IReadOnlyList<Stream>,
            CancellationToken, Task> write,
        CancellationToken cancellationToken = default,
        bool replaceExisting = true,
        IReadOnlyDictionary<string, long>? preallocationSizes = null)
    {
        ArgumentNullException.ThrowIfNull(files);
        ArgumentNullException.ThrowIfNull(write);

        var outputs = files.Select(CreateOutput).ToArray();

        return WriteCoreAsync(
            outputs,
            token => WriteTogetherCoreAsync(
                outputs,
                new Stream[outputs.Length],
                0,
                write,
                preallocationSizes,
                token),
            cancellationToken,
            replaceExisting);
    }

    private static async Task WriteTogetherCoreAsync(
        PendingOutput[] outputs,
        Stream[] streams,
        int index,
        Func<IReadOnlyList<Stream>,
            CancellationToken, Task> write,
        IReadOnlyDictionary<string, long>? preallocationSizes,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (index == outputs.Length)
        {
            await write(
                streams,
                cancellationToken).ConfigureAwait(false);

            return;
        }

        await using var stream = OpenOutput(
            outputs[index],
            preallocationSizes);

        streams[index] = stream;

        await WriteTogetherCoreAsync(
            outputs,
            streams,
            index + 1,
            write,
            preallocationSizes,
            cancellationToken).ConfigureAwait(false);
    }

    private static async Task WriteCoreAsync(
        PendingOutput[] outputs,
        Func<CancellationToken, Task> write,
        CancellationToken cancellationToken,
        bool replaceExisting)
    {
        if (outputs.Length == 0)
            throw new ArgumentException(
                AtomicMediaFileSetConstants.OutputRequired);

        if (outputs.Select(output => output.Path)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Count() != outputs.Length)
        {
            throw new ArgumentException(
                AtomicMediaFileSetConstants.UniquePathsRequired);
        }

        if (!replaceExisting &&
            outputs.Any(output => File.Exists(output.Path)))
        {
            throw new IOException(
                AtomicMediaFileSetConstants.OutputAlreadyExists);
        }

        bool publicationComplete = false;

        try
        {
            await write(cancellationToken)
                .ConfigureAwait(false);

            foreach (var output in outputs)
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (replaceExisting && File.Exists(output.Path))
                {
                    File.Move(output.Path, output.BackupPath);
                }

                File.Move(
                    output.TemporaryPath,
                    output.Path);

                output.Published = true;
            }

            publicationComplete = true;
        }
        catch
        {
            if (!publicationComplete)
            {
                foreach (var output in outputs.Reverse())
                {
                    if (output.Published &&
                        File.Exists(output.Path))
                    {
                        File.Delete(output.Path);
                    }

                    if (File.Exists(output.BackupPath))
                    {
                        File.Move(
                            output.BackupPath,
                            output.Path);
                    }
                }
            }

            throw;
        }
        finally
        {
            foreach (var output in outputs)
            {
                if (File.Exists(output.TemporaryPath))
                    File.Delete(output.TemporaryPath);

                if (publicationComplete &&
                    File.Exists(output.BackupPath))
                {
                    File.Delete(output.BackupPath);
                }
            }
        }
    }

    private static FileStream OpenOutput(
        PendingOutput output,
        IReadOnlyDictionary<string, long>? preallocationSizes)
    {
        Directory.CreateDirectory(
            Path.GetDirectoryName(output.Path)!);

        return new FileStream(
            output.TemporaryPath,
            new FileStreamOptions
            {
                Mode = FileMode.CreateNew,
                Access = FileAccess.Write,
                Share = FileShare.None,
                Options = FileOptions.Asynchronous,
                BufferSize = AtomicMediaFileSetConstants.BufferSize,
                PreallocationSize =
                    preallocationSizes?.GetValueOrDefault(
                        output.Path) ?? 0
            });
    }

    private static PendingOutput CreateOutput(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        string fullPath = Path.GetFullPath(path);

        string directory = Path.GetDirectoryName(fullPath)!;
        string name = Path.GetFileName(fullPath);
        string transaction = Guid.NewGuid().ToString("N");

        return new PendingOutput(
            fullPath,
            Path.Combine(
                directory,
                $".{name}.{transaction}.tmp"),
            Path.Combine(
                directory,
                $".{name}.{transaction}.bak"));
    }

    private sealed class PendingOutput(
        string path,
        string temporaryPath,
        string backupPath)
    {
        public string Path { get; } = path;

        public string TemporaryPath { get; } = temporaryPath;

        public string BackupPath { get; } = backupPath;

        public bool Published { get; set; }
    }
}
