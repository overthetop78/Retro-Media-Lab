using RetroMediaLab.MediaEngine.Constants;

namespace RetroMediaLab.MediaEngine.Contracts;

public sealed class OpticalCdTextPack
{
    private readonly byte[] _data;

    public OpticalCdTextPack(
        ReadOnlySpan<byte> data,
        ushort? recordedChecksum = null)
    {
        if (data.Length !=
            OpticalCdTextConstants.PackWithoutChecksumSize)
        {
            throw new ArgumentException(
                OpticalCdTextConstants.InvalidPackLength,
                nameof(data));
        }

        _data = data.ToArray();

        RecordedChecksum = recordedChecksum;
    }

    public byte Type =>
        _data[OpticalCdTextConstants.TypeOffset];

    public byte TrackNumber =>
        (byte)(_data[OpticalCdTextConstants.TrackOffset] &
            OpticalCdTextConstants.TrackMask);

    public bool ExtendedTrackNumber =>
        (_data[OpticalCdTextConstants.TrackOffset] &
            OpticalCdTextConstants.ExtensionMask) != 0;

    public byte Sequence =>
        _data[OpticalCdTextConstants.SequenceOffset];

    public int BlockNumber =>
        (_data[OpticalCdTextConstants.PositionOffset] &
            OpticalCdTextConstants.BlockMask) >>
            OpticalCdTextConstants.BlockShift;

    public bool DoubleByte =>
        (_data[OpticalCdTextConstants.PositionOffset] &
            OpticalCdTextConstants.DoubleByteMask) != 0;

    public int CharacterPosition =>
        _data[OpticalCdTextConstants.PositionOffset] &
        OpticalCdTextConstants.CharacterPositionMask;

    public ushort? RecordedChecksum { get; }

    public ReadOnlyMemory<byte> BinaryData => _data;

    public ReadOnlyMemory<byte> Payload =>
        _data.AsMemory(
            OpticalCdTextConstants.HeaderSize,
            OpticalCdTextConstants.PayloadSize);
}
