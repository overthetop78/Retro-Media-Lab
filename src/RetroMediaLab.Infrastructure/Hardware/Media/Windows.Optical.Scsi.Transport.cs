using System.Buffers.Binary;
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Microsoft.Win32.SafeHandles;
using RetroMediaLab.MediaEngine.Interfaces;
using RetroMediaLab.MediaEngine.Constants;

namespace RetroMediaLab.Infrastructure.Hardware.Media;

/// <summary>Sends synchronous, read-only SCSI commands to a Windows optical drive.</summary>
[SupportedOSPlatform("windows")]
public sealed class WindowsOpticalScsiTransport : IOpticalCdTrackReader, IDisposable
{
    private const uint ScsiPassThrough = 0x0004D004;
    private const int SenseLength = 32;
    private const int MaxTransferLength = 16 * 1024;
    private static readonly int HeaderLength = Marshal.SizeOf<Request>();
    private static readonly int CdbOffset = (int)Marshal.OffsetOf<Request>(nameof(Request.Cdb));
    private readonly SafeFileHandle handle;
    internal delegate bool DeviceIoControlCallback(SafeFileHandle device, uint controlCode,
        byte[] input, int inputSize, byte[] output, int outputSize,
        out int bytesReturned, IntPtr overlapped);
    private readonly DeviceIoControlCallback? _deviceIoControlForTests;

    internal WindowsOpticalScsiTransport(SafeFileHandle handle, DeviceIoControlCallback deviceIoControl)
        : this(handle) => _deviceIoControlForTests = deviceIoControl;

    private WindowsOpticalScsiTransport(SafeFileHandle handle) => this.handle = handle;

    public static WindowsOpticalScsiTransport Open(string driveName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(driveName);
        string drive = driveName.TrimEnd('\\');
        if (drive.Length != 2 || !char.IsAsciiLetter(drive[0]) || drive[1] != ':' ||
            !DriveInfo.GetDrives().Any(candidate => candidate.DriveType == DriveType.CDRom &&
                candidate.Name.Equals(drive + "\\", StringComparison.OrdinalIgnoreCase)))
            throw new ArgumentException("Select a Windows optical drive by its drive letter.", nameof(driveName));

        // Windows requires both handle access flags for SCSI pass-through even for data-in commands.
        var handle = File.OpenHandle(@"\\.\" + drive, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite);
        return new WindowsOpticalScsiTransport(handle);
    }

    public byte[] Inquiry() => Read([0x12, 0, 0, 0, 36, 0], 36);

    public byte[] ReadCapacity() => Read([0x25, 0, 0, 0, 0, 0, 0, 0, 0, 0], 8);

    public byte[] ReadTableOfContents() => Read([0x43, 0, 0, 0, 0, 0, 0, 3, 36, 0], 804);

    public byte[] ReadFullTableOfContents()
{
    Span<byte> cdb =
    [
        WindowsOpticalScsiConstants.ReadToc,
        WindowsOpticalScsiConstants.MsfAddressing,
        WindowsOpticalScsiConstants.FullTocFormat,
        0, 0, 0, 0, 0, 0, 0
    ];

    BinaryPrimitives.WriteUInt16BigEndian(
        cdb[WindowsOpticalScsiConstants.TocAllocationLengthOffset..],
        WindowsOpticalScsiConstants.TocHeaderSize);

    byte[] header = Read(
        cdb,
        WindowsOpticalScsiConstants.TocHeaderSize);

    if (header.Length != WindowsOpticalScsiConstants.TocHeaderSize)
    {
        throw new InvalidDataException(
            WindowsOpticalScsiConstants.InvalidFullToc);
    }

    int length =
        BinaryPrimitives.ReadUInt16BigEndian(header) +
        WindowsOpticalScsiConstants.TocLengthFieldSize;

    if (length <= WindowsOpticalScsiConstants.TocHeaderSize ||
        length > MaxTransferLength)
    {
        throw new InvalidDataException(
            WindowsOpticalScsiConstants.InvalidFullToc);
    }

    int transferLength = (length + 1) & ~1;

    BinaryPrimitives.WriteUInt16BigEndian(
        cdb[WindowsOpticalScsiConstants.TocAllocationLengthOffset..],
        checked((ushort)transferLength));

    byte[] toc = Read(cdb, transferLength);

    if (toc.Length < length ||
        !toc.AsSpan(
            0,
            WindowsOpticalScsiConstants.TocHeaderSize)
            .SequenceEqual(header))
    {
        throw new IOException(
            WindowsOpticalScsiConstants.FullTocChanged);
    }

    return toc.Length == length ? toc : toc[..length];
}

    public bool SupportsCdText()
    {
        const int length =
            WindowsOpticalScsiConstants.ConfigurationHeaderSize +
            WindowsOpticalScsiConstants.CdReadFeatureSize;

        Span<byte> cdb =
        [
            WindowsOpticalScsiConstants.GetConfiguration,
            WindowsOpticalScsiConstants.RequestSingleFeature,
            0, 0, 0, 0, 0, 0, 0, 0
        ];

        BinaryPrimitives.WriteUInt16BigEndian(
            cdb[2..],
            WindowsOpticalScsiConstants.CdReadFeature);

        BinaryPrimitives.WriteUInt16BigEndian(
            cdb[7..],
            length);

        byte[] response = Read(cdb, length);

        if (response.Length <
            WindowsOpticalScsiConstants.ConfigurationHeaderSize)
        {
            throw new InvalidDataException(
                WindowsOpticalScsiConstants.IncompleteConfiguration);
        }

        long announcedLength =
            (long)BinaryPrimitives.ReadUInt32BigEndian(response) + 4;

        if (announcedLength ==
            WindowsOpticalScsiConstants.ConfigurationHeaderSize)
        {
            return false;
        }

        if (response.Length < length ||
            announcedLength < length ||
            BinaryPrimitives.ReadUInt16BigEndian(
                response.AsSpan(
                    WindowsOpticalScsiConstants.FeatureCodeOffset)) !=
                WindowsOpticalScsiConstants.CdReadFeature ||
            response[WindowsOpticalScsiConstants.FeatureAdditionalLengthOffset]
                < 4)
        {
            throw new InvalidDataException(
                WindowsOpticalScsiConstants.InvalidCdReadFeature);
        }

        return (response[WindowsOpticalScsiConstants.FeatureDataOffset]
            & WindowsOpticalScsiConstants.CdTextSupportedMask) != 0;
    }

    public byte[] ReadCdText()
    {
        if (!SupportsCdText())
            throw new NotSupportedException(WindowsOpticalScsiConstants.CdTextUnsupported);

        Span<byte> cdb =
        [
            WindowsOpticalScsiConstants.ReadToc,
            0,
            WindowsOpticalScsiConstants.CdTextTocFormat,
            0, 0, 0, 0, 0, 0, 0
        ];

        BinaryPrimitives.WriteUInt16BigEndian(
            cdb[WindowsOpticalScsiConstants.TocAllocationLengthOffset..],
            OpticalCdTextConstants.MmcHeaderSize);

        byte[] header = Read(
            cdb,
            OpticalCdTextConstants.MmcHeaderSize);

        if (header.Length != OpticalCdTextConstants.MmcHeaderSize)
        {
            throw new InvalidDataException(
                WindowsOpticalScsiConstants.IncompleteCdTextHeader);
        }

        int length =
            BinaryPrimitives.ReadUInt16BigEndian(header) +
            OpticalCdTextConstants.MmcLengthFieldSize;

        if (length < OpticalCdTextConstants.MmcHeaderSize ||
            length > OpticalCdTextConstants.MaximumMmcLength ||
            (length - OpticalCdTextConstants.MmcHeaderSize) %
                OpticalCdTextConstants.PackSize != 0)
        {
            throw new InvalidDataException(
                WindowsOpticalScsiConstants.InvalidCdTextLength);
        }

        // Aucun CD-TEXT enregistré sur le disque.
        if (length == OpticalCdTextConstants.MmcHeaderSize)
            return header;

        BinaryPrimitives.WriteUInt16BigEndian(
            cdb[WindowsOpticalScsiConstants.TocAllocationLengthOffset..],
            checked((ushort)length));

        byte[] response = Read(
            cdb,
            length,
            OpticalCdTextConstants.MaximumMmcLength);

        if (response.Length != length ||
            !response.AsSpan(
                0,
                OpticalCdTextConstants.MmcHeaderSize)
                .SequenceEqual(header))
        {
            throw new IOException(
                WindowsOpticalScsiConstants.CdTextChanged);
        }

        return response;
    }

    public string? ReadMediaCatalogNumber()
        => ReadSubchannelIdentifier(WindowsOpticalScsiConstants.MediaCatalogFormat, 0, WindowsOpticalScsiConstants.MediaCatalogNumberLength);

    public string? ReadTrackIsrc(int trackNumber)
    {
        if (trackNumber is < 1 or > 99)
            throw new ArgumentOutOfRangeException(nameof(trackNumber));

        return ReadSubchannelIdentifier(
            WindowsOpticalScsiConstants.TrackIsrcFormat,
            checked((byte)trackNumber),
            WindowsOpticalScsiConstants.IsrcLength);
    }

    private string? ReadSubchannelIdentifier(
        byte format,
        byte trackNumber,
        int identifierLength)
    {
        const int size =
            WindowsOpticalScsiConstants.SubchannelIdentifierResponseSize;

        Span<byte> cdb =
        [
            WindowsOpticalScsiConstants.ReadSubchannel,
            0,
            WindowsOpticalScsiConstants.SubchannelQ,
            format,
            0, 0,
            trackNumber,
            0, size, 0
        ];

        byte[] response = Read(cdb, size);

        if (response.Length != size ||
            BinaryPrimitives.ReadUInt16BigEndian(
                response.AsSpan(2)) !=
                size - WindowsOpticalScsiConstants.SubchannelHeaderSize ||
            response[WindowsOpticalScsiConstants.SubchannelFormatOffset]
                != format)
        {
            throw new InvalidDataException(
                WindowsOpticalScsiConstants.InvalidSubchannelIdentifier);
        }

        if ((response[WindowsOpticalScsiConstants.SubchannelValidOffset] &
             WindowsOpticalScsiConstants.SubchannelIdentifierValidMask) == 0)
        {
            return null;
        }

        if (format == WindowsOpticalScsiConstants.TrackIsrcFormat &&
            response[WindowsOpticalScsiConstants.SubchannelTrackOffset]
                != trackNumber)
        {
            throw new InvalidDataException(
                WindowsOpticalScsiConstants.WrongTrackIsrc);
        }

        ReadOnlySpan<byte> identifier = response.AsSpan(
            WindowsOpticalScsiConstants.SubchannelIdentifierOffset,
            identifierLength);

        bool allZero = true;

        for (int i = 0; i < identifier.Length; i++)
        {
            byte value = identifier[i];

            bool digit = value is >= (byte)'0' and <= (byte)'9';
            bool letter = value is >= (byte)'A' and <= (byte)'Z';

            bool valid =
                format == WindowsOpticalScsiConstants.MediaCatalogFormat
                    ? digit
                    : i < 2
                        ? letter
                        : i < 5
                            ? letter || digit
                            : digit;

            if (!valid)
            {
                throw new InvalidDataException(
                    WindowsOpticalScsiConstants.InvalidIdentifierEncoding);
            }

            allZero &= value == (byte)'0';
        }

        return allZero
            ? null
            : System.Text.Encoding.ASCII.GetString(identifier);
    }

    public byte[] ReadBlocks(uint firstBlock, ushort blockCount, int bytesPerBlock)
    {
        ArgumentOutOfRangeException.ThrowIfZero(blockCount);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(bytesPerBlock);
        Span<byte> cdb = [0x28, 0, 0, 0, 0, 0, 0, 0, 0, 0];
        BinaryPrimitives.WriteUInt32BigEndian(cdb[2..], firstBlock);
        BinaryPrimitives.WriteUInt16BigEndian(cdb[7..], blockCount);
        int length = checked(blockCount * bytesPerBlock);
        byte[] data = Read(cdb, length);
        if (data.Length != length)
            throw new EndOfStreamException($"The drive returned an incomplete block transfer at LBA {firstBlock}.");
        return data;
    }

    public byte[] ReadRawCdSectors(uint firstBlock, byte blockCount, bool audio)
    {
        ArgumentOutOfRangeException.ThrowIfZero(blockCount);
        const int rawSectorSize = 2352;
        // MMC READ CD selects CD-DA user bytes or all components of the detected data sector type.
        Span<byte> cdb = [0xBE, audio ? (byte)0x04 : (byte)0x00, 0, 0, 0, 0, 0, 0, blockCount,
            audio ? (byte)0x10 : (byte)0xF8, 0, 0];
        BinaryPrimitives.WriteUInt32BigEndian(cdb[2..], firstBlock);
        int length = blockCount * rawSectorSize;
        byte[] data = Read(cdb, length);
        if (data.Length != length)
            throw new EndOfStreamException($"The drive returned an incomplete raw CD transfer at LBA {firstBlock}.");
        return data;
    }

    public byte[] ReadRawCdFrames(uint firstBlock, byte blockCount)
        => ReadRawCdSectorsWithSubchannels(firstBlock, blockCount, audio: false);

    public byte[] ReadRawCdSectorsWithSubchannels(
        uint firstBlock,
        byte blockCount,
        bool audio)
    {
        ArgumentOutOfRangeException.ThrowIfZero(
            blockCount);

        Span<byte> cdb =
        [
            WindowsOpticalScsiConstants.ReadCd,
            audio ? WindowsOpticalScsiConstants.AudioSectorType : (byte)0,
            0, 0, 0, 0,
            0, 0,
            blockCount,
            audio ? WindowsOpticalScsiConstants.AudioUserData : WindowsOpticalScsiConstants.DataSectorComponents,
            WindowsOpticalScsiConstants.RawPwSubchannels,
            0
        ];

        BinaryPrimitives.WriteUInt32BigEndian(
            cdb[WindowsOpticalScsiConstants.LbaOffset..],
            firstBlock);

        int length = blockCount * OpticalSectorConstants.RawSectorWithSubchannelsSize;

        byte[] data = Read(cdb, length);

        if (data.Length != length)
        {
            throw new EndOfStreamException(
                string.Format(WindowsOpticalScsiConstants.IncompleteCdFrameTransfer, firstBlock));
        }

        return data;
    }

    private byte[] Read(ReadOnlySpan<byte> cdb, int length, int maximumTransferLength = MaxTransferLength)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(length);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(length, maximumTransferLength);
        int dataOffset = HeaderLength + SenseLength;
        var packet = new byte[dataOffset + length];
        var request = new Request
        {
            Length = (ushort)HeaderLength,
            CdbLength = (byte)cdb.Length,
            SenseLength = SenseLength,
            DataDirection = 1,
            TransferLength = (uint)length,
            TimeoutSeconds = 10,
            DataOffset = (nuint)dataOffset,
            SenseOffset = (uint)HeaderLength
        };
        MemoryMarshal.Write(packet, in request);
        cdb.CopyTo(packet.AsSpan(CdbOffset));

        int transferred;
        bool succeeded = _deviceIoControlForTests is { } injected
            ? injected(handle, ScsiPassThrough, packet, packet.Length, packet, packet.Length,
                out transferred, IntPtr.Zero)
            : DeviceIoControl(handle, ScsiPassThrough, packet, packet.Length, packet, packet.Length,
                out transferred, IntPtr.Zero);
        if (!succeeded)
            throw new Win32Exception(Marshal.GetLastWin32Error());

        request = MemoryMarshal.Read<Request>(packet);
        if (request.Status != 0)
        {
            string sense = Convert.ToHexString(packet.AsSpan(HeaderLength, Math.Min((int)request.SenseLength, SenseLength)));
            throw new IOException($"SCSI command 0x{cdb[0]:X2} returned status 0x{request.Status:X2}, sense {sense}.");
        }
        if (request.TransferLength > length || transferred < dataOffset + request.TransferLength)
            throw new IOException("The optical driver returned an invalid SCSI transfer length.");
        return packet.AsSpan(dataOffset, (int)request.TransferLength).ToArray();
    }

    public void Dispose() => handle.Dispose();

    [StructLayout(LayoutKind.Sequential)]
    private struct Request
    {
        public ushort Length;
        public byte Status;
        public byte PathId;
        public byte TargetId;
        public byte Lun;
        public byte CdbLength;
        public byte SenseLength;
        public byte DataDirection;
        public uint TransferLength;
        public uint TimeoutSeconds;
        public nuint DataOffset;
        public uint SenseOffset;
        public uint Cdb;
        public uint CdbWord2;
        public uint CdbWord3;
        public uint CdbWord4;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DeviceIoControl(SafeFileHandle device, uint controlCode, [In] byte[] input, int inputSize,
        [Out] byte[] output, int outputSize, out int bytesReturned, IntPtr overlapped);
}
