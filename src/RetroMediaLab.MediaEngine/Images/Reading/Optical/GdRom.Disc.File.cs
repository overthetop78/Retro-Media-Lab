using System.IO;
using RetroMediaLab.MediaFileSystems.FileSystems.Iso9660;
using RetroMediaLab.MediaFileSystems.Interfaces;
using VolumeDescriptor = RetroMediaLab.MediaFileSystems.Contracts.MediaVolumeDescriptor;
using FileSystemEntryKind = RetroMediaLab.MediaFileSystems.FileSystemEntryKind;

namespace RetroMediaLab.MediaEngine.Images.Reading.Optical;

public sealed partial class GdRomDisc
{
    /// <summary>Opens a root ISO file in the selected optical volume. The stream borrows this disc session.</summary>
    public Stream? OpenRootFile(int volumeFrameAddress, string name)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        var track = Tracks.FirstOrDefault(candidate => !candidate.IsAudio &&
            candidate.FirstSector + FirstFrameAddress == volumeFrameAddress)
            ?? throw new InvalidDataException();
        var volume = new VolumeDescriptor(checked(track.FirstSector * DataSectorSize),
            checked(track.SectorCount * DataSectorSize),
            RetroMediaLab.MediaFileSystems.Constants.MediaVolumeOrigins.OpticalTrack,
            sessionNumber: track.SessionNumber, trackNumber: track.TrackNumber);
        var (catalog, extents) = new Iso9660FileSystemReader().ReadCatalog(_session.Document, volume, includeSubdirectories: false);
        var file = catalog.Entries.FirstOrDefault(entry => entry.Kind == FileSystemEntryKind.File &&
            string.Equals(entry.Name, name, StringComparison.Ordinal));
        if (file is null)
            return null;
        if (file.Size < 0 || file.StorageReference < 0)
            throw new InvalidDataException();
        return new OpticalFileStream(extents, file.StorageReference, file.Size);
    }

    private sealed class OpticalFileStream(IMediaOpticalTrack track, long firstBlock, long length) : Stream
    {
        private long _position;
        private bool _disposed;
        public override bool CanRead => !_disposed;
        public override bool CanSeek => !_disposed;
        public override bool CanWrite => false;
        public override long Length { get { ObjectDisposedException.ThrowIf(_disposed, this); return length; } }
        public override long Position
        {
            get { ObjectDisposedException.ThrowIf(_disposed, this); return _position; }
            set
            {
                ObjectDisposedException.ThrowIf(_disposed, this);
                ArgumentOutOfRangeException.ThrowIfNegative(value);
                _position = value;
            }
        }
        public override int Read(byte[] buffer, int offset, int count) => Read(buffer.AsSpan(offset, count));
        public override int Read(Span<byte> buffer)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_position >= length)
                return 0;
            int count = (int)Math.Min(buffer.Length, length - _position);
            int written = 0;
            while (written < count)
            {
                long block = checked(firstBlock + _position / DataSectorSize);
                ValueTask<byte[]> pending = track.ReadUserDataAsync(block);
                byte[] sector = pending.IsCompletedSuccessfully ? pending.Result : pending.AsTask().GetAwaiter().GetResult();
                if (sector.Length != DataSectorSize)
                    throw new EndOfStreamException();
                int within = (int)(_position % DataSectorSize);
                int chunk = Math.Min(count - written, DataSectorSize - within);
                sector.AsSpan(within, chunk).CopyTo(buffer[written..]);
                written += chunk;
                _position += chunk;
            }
            return written;
        }
        public override long Seek(long offset, SeekOrigin origin)
        {
            Position = origin switch
            {
                SeekOrigin.Begin => offset,
                SeekOrigin.Current => checked(Position + offset),
                SeekOrigin.End => checked(Length + offset),
                _ => throw new ArgumentOutOfRangeException(nameof(origin))
            };
            return Position;
        }
        public override void Flush() => ObjectDisposedException.ThrowIf(_disposed, this);
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        protected override void Dispose(bool disposing)
        {
            try { _disposed = true; }
            finally { base.Dispose(disposing); }
        }
    }
}
