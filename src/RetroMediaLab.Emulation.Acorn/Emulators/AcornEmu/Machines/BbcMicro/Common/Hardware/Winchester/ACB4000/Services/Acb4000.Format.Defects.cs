using System.Buffers.Binary;
using Acb4000FormatConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000FormatConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Services;

/// <summary>Vue empruntée du bloc de défauts, figure 6-6 ; aucune copie ni allocation par entrée.</summary>
public readonly ref struct Acb4000FormatDefects
{
    private readonly ReadOnlySpan<byte> _entries;
    public int Count => _entries.Length / Acb4000FormatConstants.DefectEntryLength;

    private Acb4000FormatDefects(ReadOnlySpan<byte> entries) => _entries = entries;

    public (int Cylinder, byte Head, uint BytePosition) this[int index]
    {
        get
        {
            if ((uint)index >= (uint)Count) throw new ArgumentOutOfRangeException(nameof(index));
            var entry = _entries.Slice(index * Acb4000FormatConstants.DefectEntryLength, Acb4000FormatConstants.DefectEntryLength);
            return ((int)(BinaryPrimitives.ReadUInt32BigEndian(entry) >> Acb4000FormatConstants.CylinderHeadShift),
                entry[Acb4000FormatConstants.DefectHeadOffset], BinaryPrimitives.ReadUInt32BigEndian(entry[Acb4000FormatConstants.DefectBytePositionOffset..]));
        }
    }

    /// <summary>Détermine la réception requise après les quatre octets d'en-tête.</summary>
    public static bool TryReadLength(ReadOnlySpan<byte> header, out int totalLength)
    {
        totalLength = 0;
        if (header.Length < Acb4000FormatConstants.DefectHeaderLength || header[0] != 0 || header[1] != 0) return false;
        var length = BinaryPrimitives.ReadUInt16BigEndian(header[Acb4000FormatConstants.DefectLengthOffset..]);
        if (length >= Acb4000FormatConstants.DefectBufferLength || length % Acb4000FormatConstants.DefectEntryLength != 0) return false;
        totalLength = Acb4000FormatConstants.DefectHeaderLength + length;
        return totalLength <= Acb4000FormatConstants.DefectBufferLength;
    }

    public static bool TryDecode(ReadOnlySpan<byte> bytes, Acb4000DriveParameters parameters,
        out Acb4000FormatDefects defects)
    {
        defects = default;
        if (!parameters.IsValid || !TryReadLength(bytes, out var length) || length != bytes.Length) return false;
        var entries = bytes[Acb4000FormatConstants.DefectHeaderLength..];
        ulong previous = 0;
        for (var offset = 0; offset < entries.Length; offset += Acb4000FormatConstants.DefectEntryLength)
        {
            var entry = entries.Slice(offset, Acb4000FormatConstants.DefectEntryLength);
            var cylinder = BinaryPrimitives.ReadUInt32BigEndian(entry) >> Acb4000FormatConstants.CylinderHeadShift;
            var head = entry[Acb4000FormatConstants.DefectHeadOffset];
            var position = BinaryPrimitives.ReadUInt64BigEndian(entry);
            var bytePosition = BinaryPrimitives.ReadUInt32BigEndian(entry[Acb4000FormatConstants.DefectBytePositionOffset..]);
            if (cylinder >= parameters.Cylinders || head >= parameters.Heads || position < previous
                || cylinder == 0 && head == 0 || bytePosition >= Acb4000FormatConstants.TrackBytePositionLimit) return false;
            previous = position;
        }
        defects = new(entries);
        return true;
    }
}
