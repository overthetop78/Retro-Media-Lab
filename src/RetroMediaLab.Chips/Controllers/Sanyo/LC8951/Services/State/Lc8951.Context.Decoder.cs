using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Controllers.Sanyo.LC8951;

public sealed partial class Lc8951
{
    private bool CanLoadDecoderContext(ReadOnlySpan<byte> data, byte features)
    {
        ReadOnlySpan<byte> source = data.Slice(DecoderContextOffset, DecoderContextSize);
        int flags = source[DecoderFlagsOffset];
        byte phase = source[DecoderPhaseOffset];
        if ((flags & ~DecoderFlagsMask) != 0
            || source[DecoderModeOffset] > (byte)Lc8951DecoderMode.RepeatedCorrection
            || source[DecoderFormatOffset] > (byte)Lc8951SectorFormat.Mode2Form2
            || BinaryPrimitives.ReadInt32LittleEndian(source[DecoderRemainderOffset..]) is < 0 or >= DecoderBlocksPerSecond
            || source[DecoderRawModeOffset] > RawModeError
            || source[DecoderRawFormOffset] > (RawFormError | RawForm2)
            || (source[DecoderSyncOffset] & ~DecoderSyncStatusMask) != 0
            || phase > DecoderCompletedPhase
            || (source[DecoderWordStatusOffset] & ~StatusLongWord) != 0
            || BinaryPrimitives.ReadUInt16LittleEndian(source[DecoderReservedWordOffset..]) != 0
            || BinaryPrimitives.ReadUInt32LittleEndian(source[DecoderReservedTailOffset..]) != 0
            || BinaryPrimitives.ReadUInt16LittleEndian(source[DecoderCorrectedOffset..]) > DecoderMaximumCorrections)
            return false;
        bool active = (flags & DecoderActiveFlag) != 0;
        bool hasBlock = (flags & DecoderBlockFlag) != 0;
        bool sector = (features & ContextDecoderSectorFeature) != 0;
        if ((hasBlock && !sector)
            || (active && (!hasBlock || phase == DecoderCompletedPhase
                || source[DecoderModeOffset] is (byte)Lc8951DecoderMode.Disabled or (byte)Lc8951DecoderMode.Monitor
                || source[DecoderFormatOffset] == (byte)Lc8951SectorFormat.Unknown)))
            return false;
        if (active)
        {
            int period = unchecked(BinaryPrimitives.ReadInt32LittleEndian(source[DecoderDeadlineOffset..])
                - BinaryPrimitives.ReadInt32LittleEndian(source[DecoderBlockCycleOffset..]));
            if (period < _clockFrequency / DecoderBlocksPerSecond
                || period > (_clockFrequency + (long)DecoderBlocksPerSecond - 1) / DecoderBlocksPerSecond)
                return false;
        }
        if ((flags & (DecoderCrcFlag | DecoderMissingEdcFlag)) != 0 && phase != DecoderCompletedPhase) return false;
        if ((flags & DecoderMissingEdcFlag) != 0
            && source[DecoderFormatOffset] != (byte)Lc8951SectorFormat.Mode2Form2)
            return false;
        return true;
    }

    private void SaveDecoderContext(Span<byte> data)
    {
        Span<byte> target = data.Slice(DecoderContextOffset, DecoderContextSize);
        int flags = (_decoder.Active ? DecoderActiveFlag : 0)
            | (_decoder.HasBlock ? DecoderBlockFlag : 0)
            | (_decoder.NoCorrection ? DecoderNoCorrectionFlag : 0)
            | (_decoder.CrcValid ? DecoderCrcFlag : 0)
            | (_decoder.MissingEdc ? DecoderMissingEdcFlag : 0)
            | (_decoder.EdcEnabled ? DecoderEdcEnabledFlag : 0);
        target[DecoderFlagsOffset] = (byte)flags;
        target[DecoderModeOffset] = (byte)_decoder.Mode;
        target[DecoderFormatOffset] = (byte)_decoder.Format;
        target[DecoderPhaseOffset] = _decoder.Phase;
        target[DecoderControl0Offset] = _decoder.Control0;
        target[DecoderControl1Offset] = _decoder.Control1;
        target[DecoderSyncOffset] = _decoder.SyncStatus;
        target[DecoderWordStatusOffset] = _decoder.WordStatus;
        target[DecoderRawModeOffset] = _decoder.RawMode;
        target[DecoderRawFormOffset] = _decoder.RawForm;
        BinaryPrimitives.WriteUInt16LittleEndian(target[DecoderPointerOffset..], _decoder.Pointer);
        BinaryPrimitives.WriteUInt16LittleEndian(target[DecoderCorrectedOffset..], _decoder.CorrectedSymbols);
        BinaryPrimitives.WriteInt32LittleEndian(target[DecoderDeadlineOffset..], _decoder.Deadline);
        BinaryPrimitives.WriteInt32LittleEndian(target[DecoderBlockCycleOffset..], _decoder.BlockCycle);
        BinaryPrimitives.WriteInt32LittleEndian(target[DecoderRemainderOffset..], _decoder.BlockRemainder);
        _decoderSector?.CopyTo(target[DecoderStateSize..]);
        _erasureRam?.CopyTo(target[(DecoderStateSize + RawSectorSize)..]);
    }

    private void LoadDecoderContext(ReadOnlySpan<byte> data, byte features)
    {
        ReadOnlySpan<byte> source = data.Slice(DecoderContextOffset, DecoderContextSize);
        int flags = source[DecoderFlagsOffset];
        _decoder = new DecoderState
        {
            Mode = (Lc8951DecoderMode)source[DecoderModeOffset],
            Format = (Lc8951SectorFormat)source[DecoderFormatOffset],
            Phase = source[DecoderPhaseOffset],
            Control0 = source[DecoderControl0Offset],
            Control1 = source[DecoderControl1Offset],
            SyncStatus = source[DecoderSyncOffset],
            WordStatus = source[DecoderWordStatusOffset],
            RawMode = source[DecoderRawModeOffset],
            RawForm = source[DecoderRawFormOffset],
            Pointer = BinaryPrimitives.ReadUInt16LittleEndian(source[DecoderPointerOffset..]),
            CorrectedSymbols = BinaryPrimitives.ReadUInt16LittleEndian(source[DecoderCorrectedOffset..]),
            Deadline = BinaryPrimitives.ReadInt32LittleEndian(source[DecoderDeadlineOffset..]),
            BlockCycle = BinaryPrimitives.ReadInt32LittleEndian(source[DecoderBlockCycleOffset..]),
            Active = (flags & DecoderActiveFlag) != 0,
            HasBlock = (flags & DecoderBlockFlag) != 0,
            NoCorrection = (flags & DecoderNoCorrectionFlag) != 0,
            CrcValid = (flags & DecoderCrcFlag) != 0,
            BlockRemainder = BinaryPrimitives.ReadInt32LittleEndian(source[DecoderRemainderOffset..]),
            MissingEdc = (flags & DecoderMissingEdcFlag) != 0,
            EdcEnabled = (flags & DecoderEdcEnabledFlag) != 0
        };
        if ((features & ContextDecoderSectorFeature) != 0)
        {
            _decoderSector ??= new byte[RawSectorSize];
            source.Slice(DecoderStateSize, RawSectorSize).CopyTo(_decoderSector);
        }
        else _decoderSector = null;
        if ((features & ContextErasureRamFeature) != 0)
        {
            _erasureRam ??= new byte[ErasureRamSize];
            source.Slice(DecoderStateSize + RawSectorSize, ErasureRamSize).CopyTo(_erasureRam);
        }
        else _erasureRam = null;
    }

    private void ResetDecoderState()
    {
        _decoder = default;
        _decoderSector?.AsSpan().Clear();
        _erasureRam?.AsSpan().Clear();
    }
}
