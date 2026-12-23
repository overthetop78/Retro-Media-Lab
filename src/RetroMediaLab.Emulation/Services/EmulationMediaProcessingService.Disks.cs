using System.IO;
using RetroMediaLab.Emulation.Functions;
using RetroMediaLab.Chips.Controllers.Common.Interfaces;
using RetroMediaLab.MediaEngine.Contracts;
using RetroMediaLab.MediaEngine.Interfaces;

namespace RetroMediaLab.Emulation.Services;

/// <summary>Projection des accès secteurs sur le contrat SDK, avec les contrats sectoriels communs de MediaEngine.</summary>
internal sealed partial class EmulationMediaProcessingService
{
    /// <inheritdoc/>
    public Task CreateBlankDiskAsync(string path, string formatId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        EmulationStoragePathFunctions.EnsureDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        return Preparation.CreateBlankDiskAsync(path, formatId, cancellationToken);
    }

    public Task CreateHardDiskAsync(string path, string formatId, RetroMediaLab.Emulation.HardDisks.DiskImageGeometry geometry, string? fileSystemId = null, CancellationToken cancellationToken = default, bool preallocate = false, bool overwrite = false)
    {
        ArgumentNullException.ThrowIfNull(geometry);
        cancellationToken.ThrowIfCancellationRequested();
        EmulationStoragePathFunctions.EnsureDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        return Preparation.CreateHardDiskAsync(path, formatId, new RetroMediaLab.MediaEngine.Contracts.HardDiskGeometry(geometry.Cylinders, geometry.Heads, geometry.SectorsPerTrack, geometry.SectorSize), fileSystemId, cancellationToken, preallocate, overwrite);
    }
    public async Task<IEmulationDiskImage> OpenDiskAsync(string path, bool writable = false, string? formatId = null, CancellationToken cancellationToken = default, IEmulationDriveMechanics? mechanics = null)
    {
        var source = mechanics is null ? null : mechanics is DriveMechanics bridge ? bridge.Source : throw new ArgumentException(nameof(mechanics));
        return new DiskImage(await Preparation.OpenDiskAsync(path, writable, formatId, cancellationToken, source).ConfigureAwait(false), mechanics, Path.GetFullPath(path));
    }

    /// <summary>Possède l'image reçue de MediaEngine et lui transfère exactement les mêmes opérations.</summary>
    private sealed class DiskImage(IMediaRuntimeDisk image, IEmulationDriveMechanics? mechanics, string sourcePath) : IEmulationDiskImage
    {
        public IEmulationDriveMechanics Mechanics { get; } = mechanics ?? new DriveMechanics(image.Mechanics);
        public string FormatId => image.FormatId;
        public string SourcePath => sourcePath;
        public int SectorSize => image.SectorSize;
        public long SectorCount => image.SectorCount;
        public long Cylinders => image.Cylinders;
        public int Heads => image.Heads;
        public int SectorsPerTrack => image.SectorsPerTrack;
        public bool IsReadOnly => image.IsReadOnly;
        public bool HasChanges => image.HasChanges;
        public IReadOnlyDictionary<string, string> Metadata => image.Metadata;
        public void UpdateMetadata(IReadOnlyDictionary<string, string> metadata) => image.UpdateMetadata(metadata);
        public void PrepareBlockFormat(HardDisks.DiskImageGeometry geometry)
        {
            ArgumentNullException.ThrowIfNull(geometry);
            image.PrepareBlockFormat(new(geometry.Cylinders, geometry.Heads, geometry.SectorsPerTrack, geometry.SectorSize));
        }
        public long? FindSector(int cylinder, int head, int number) => image.FindSector(cylinder, head, number);
        public IReadOnlyList<long> GetTrackSectors(int cylinder, int head) => image.GetTrackSectors(cylinder, head);
        public ValueTask<IDiskSector> ReadSectorAsync(long index, CancellationToken cancellationToken = default)
        {
            var read = image.ReadSectorAsync(index, cancellationToken);
            return read.IsCompletedSuccessfully ? ValueTask.FromResult<IDiskSector>(new EmulationDiskSectorView(read.Result))
                : AwaitSector(read);
        }
        private static async ValueTask<IDiskSector> AwaitSector(ValueTask<MediaDiskSector> read)
            => new EmulationDiskSectorView(await read.ConfigureAwait(false));
        public void WriteSector(long index, ReadOnlySpan<byte> data) => image.WriteSector(index, data);
        public void WriteSector(long index, ReadOnlySpan<byte> data, bool deletedDataMark) => image.WriteSector(index, data, deletedDataMark);
        public EmulationDiskTrack ReadTrack(int cylinder, int head, string encodingId, uint bitCellNanoseconds,
            uint indexTimeNanoseconds, IReadOnlyDictionary<string, int>? attributes = null)
        {
            var track = image.ReadTrack(cylinder, head, encodingId, bitCellNanoseconds, indexTimeNanoseconds, attributes);
            return new(track.Revolutions.Select(revolution => new EmulationDiskRevolution(
                revolution.IndexTimeNanoseconds, revolution.FluxIntervalsNanoseconds)).ToArray())
            { EncodingId = track.EncodingId, BitCellNanoseconds = track.BitCellNanoseconds };
        }
        public void WriteTrackWindow(int cylinder, int head, string encodingId, uint bitCellNanoseconds,
            uint indexTimeNanoseconds, uint startNanoseconds, uint durationNanoseconds,
            IReadOnlyList<uint> transitionOffsetsNanoseconds, IReadOnlyDictionary<string, int>? attributes = null,
        bool includeEndingInstant = false)
            => image.WriteTrackWindow(cylinder, head, encodingId, bitCellNanoseconds, indexTimeNanoseconds,
                startNanoseconds, durationNanoseconds, transitionOffsetsNanoseconds, attributes, includeEndingInstant);
        public Task FlushAsync(CancellationToken cancellationToken = default) => image.FlushAsync(cancellationToken);
        public void FormatTrack(int cylinder, int head, IReadOnlyList<IDiskSector> sectors,
            int? dataRate = null, bool? mfm = null) => image.FormatTrack(cylinder, head, sectors.Select(EmulationDiskSectorView.Materialize).ToArray(), dataRate, mfm);
        public void Dispose() => image.Dispose();
    }
}
