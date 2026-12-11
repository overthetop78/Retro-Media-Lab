using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Controllers.Sanyo.LC8951;

public sealed partial class Lc8951
{
    private static byte RawMode(ReadOnlySpan<byte> sector, ReadOnlySpan<byte> errors)
    {
        byte mode = sector[SectorModeOffset];
        if (GetEccErasure(errors, SectorModeOffset)) return RawModeError;
        return (byte)((mode & RawModeLowBits) | ((mode & RawModeHighBits) != 0 ? ByteBits : 0));
    }

    private static byte ReadSubheader(ReadOnlySpan<byte> sector, ReadOnlySpan<byte> errors, int index, out bool error)
    {
        int first = XaSubheaderOffset + index;
        int second = first + SectorHeaderSize;
        bool firstError = GetEccErasure(errors, first);
        error = firstError && GetEccErasure(errors, second);
        return sector[firstError ? second : first];
    }

    private void PublishHeaders(ReadOnlySpan<byte> sector, ReadOnlySpan<byte> errors)
    {
        sector.Slice(SectorHeaderOffset, SectorHeaderSize).CopyTo(cdc.head);
        byte flags = 0;
        for (int i = 0; i < SectorHeaderSize; i++)
        {
            if (GetEccErasure(errors, SectorHeaderOffset + i)) flags |= (byte)(HeaderErrorFirstBit >> i);
            cdc.head[SectorHeaderSize + i] = ReadSubheader(sector, errors, i, out bool error);
            if (error) flags |= (byte)(HeaderErrorFirstBit >> (SectorHeaderSize + i));
        }
        cdc.stat[StatusHeaderErrorIndex] = flags;
    }

    private void SelectDecoderFormat(ReadOnlySpan<byte> sector, ReadOnlySpan<byte> errors)
    {
        bool mode2 = (_decoder.Control1 & Control1Mode2) != 0;
        bool automatic = (_decoder.Control0 & Control0FormFromSubheader) != 0;
        byte submode = ReadSubheader(sector, errors, XaSubmodeByte, out bool submodeError);
        bool form2 = mode2 && (automatic ? (submode & XaSubmodeForm2) != 0 : (_decoder.Control1 & Control1Form2) != 0);
        _decoder.Format = mode2 ? form2 ? Lc8951SectorFormat.Mode2Form2 : Lc8951SectorFormat.Mode2Form1 : Lc8951SectorFormat.Mode1;
        bool modeError = (_decoder.Control1 & Control1ModeByteCheck) != 0
            && (GetEccErasure(errors, SectorModeOffset) || sector[SectorModeOffset] != (mode2 ? Mode2TrackMode : SectorMode1));
        bool blocked = modeError || (mode2 && automatic && submodeError)
            || (_decoder.SyncStatus & (StatusIllegalSync | StatusShortWord)) != 0;
        _decoder.NoCorrection = blocked || form2;
        _decoder.EdcEnabled = !blocked;
    }

    private int CurrentEdcOffset => _decoder.Format switch
    {
        Lc8951SectorFormat.Mode1 => Mode1EdcOffset,
        Lc8951SectorFormat.Mode2Form1 => Mode2Form1EdcOffset,
        _ => Mode2Form2EdcOffset
    };

    private void PublishDecoderStatus(ReadOnlySpan<byte> errors, bool eccValid)
    {
        byte status = _decoder.SyncStatus;
        if (_decoder.CrcValid) status |= StatusCrcOk;
        int end = CurrentEdcOffset + EdcValueSize;
        if ((_decoder.Control0 & Control0ErasureRam) != 0)
        {
            for (int i = SectorHeaderOffset; i < end; i++)
                if (GetEccErasure(errors, i)) { status |= StatusErasureBlock; break; }
        }
        if (!eccValid) status |= StatusUncorrectableBlock;
        cdc.stat[StatusDecodeIndex] = status;
        byte mode = _decoder.Format == Lc8951SectorFormat.Mode1 ? (byte)0 : StatusMode2;
        if (_decoder.NoCorrection && (_decoder.Control1 & Control1CorrectionWrite) != 0
            && (_decoder.Control0 & (Control0CorrectionP | Control0CorrectionQ)) != 0) mode |= StatusNoCorrection;
        cdc.stat[StatusModeIndex] = (byte)((_decoder.RawMode << RawModeStatusShift) | mode | _decoder.RawForm);
        cdc.stat[StatusValidationIndex] = (byte)(_decoder.WordStatus | (_decoder.CorrectedSymbols != 0 ? StatusCorrectedBlock : 0));
        PublishHeaders(_decoderSector!, errors);
    }
}
