using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Controllers.Sanyo.LC8951;

public sealed partial class Lc8951
{
    private void cdc_decoder_update<TSource>(uint header, TSource source)
        where TSource : struct, IDecoderSectorSource
    {
        uint generation = _signalGeneration;
        int cycle = sub_cycles;
        // A complete input block is the host's authoritative block boundary.
        if (_decoder.Active && _decoder.Mode is Lc8951DecoderMode.WriteOnly or Lc8951DecoderMode.RealTimeCorrection
            && unchecked(cycle - _decoder.Deadline) < 0)
            _decoder.Deadline = cycle;
        int completedCycle = _decoder.Deadline;
        bool completed = AdvanceDecoderWork(cycle, out Lc8951SectorFormat completedFormat);
        try
        {
            byte control0 = cdc.ctrl[Control0Index];
            Lc8951DecoderMode mode = GetDecoderMode(control0);
            if (mode == Lc8951DecoderMode.Disabled) return;
            if (mode == Lc8951DecoderMode.RepeatedCorrection)
            {
                if (!_decoder.Active) BeginRepeatedCorrection(cycle);
                return;
            }
            byte syncControl = cdc.ctrl[Control1Index];
            if ((syncControl & (Control1SyncDetection | Control1SyncInsertion)) == 0) return;
            if (header == 0)
            {
                if (mode == Lc8951DecoderMode.Monitor && (syncControl & Control1SyncInsertion) != 0)
                {
                    _decoder.Active = false;
                    _decoder.Mode = mode;
                    _decoder.Format = Lc8951SectorFormat.Unknown;
                    _decoder.CrcValid = _decoder.MissingEdc = false;
                    cdc.head.AsSpan(0, SectorHeaderSize).Clear();
                    cdc.stat[StatusDecodeIndex] = (byte)((cdc.stat[StatusDecodeIndex] & StatusCrcOk) | StatusNoSync);
                    cdc.stat[StatusModeIndex] = (byte)(syncControl & Control1Mode2);
                    cdc.stat[StatusValidationIndex] = 0;
                    PublishDecoderInterrupt(cycle, monitor: true);
                }
                return;
            }
            byte[] sector = _decoderSector ??= new byte[RawSectorSize];
            Span<byte> errors = stackalloc byte[SerialErrorBytes];
            if (!source.ReadRaw(sector, errors) || generation != _signalGeneration) return;
            _decoder.Mode = mode;
            _decoder.Control0 = control0;
            _decoder.Control1 = cdc.ctrl[Control1Index];
            bool synchronized = HasSectorSync(sector);
            if (!synchronized && (syncControl & Control1SyncInsertion) == 0) return;
            _decoder.SyncStatus = synchronized && (syncControl & Control1SyncDetection) != 0 ? (byte)0 : StatusNoSync;
            _decoder.SyncStatus |= source.WordStatus0;
            _decoder.WordStatus = source.WordStatus3;
            _decoder.RawMode = RawMode(sector, errors);
            byte submode = ReadSubheader(sector, errors, XaSubmodeByte, out bool submodeError);
            _decoder.RawForm = (byte)(((submode & XaSubmodeForm2) != 0 ? RawForm2 : 0) | (submodeError ? RawFormError : 0));
            cdc.stat[StatusModeIndex] = (byte)((cdc.stat[StatusModeIndex] & (StatusMode2 | StatusNoCorrection))
                | (_decoder.RawMode << RawModeStatusShift) | _decoder.RawForm);
            _decoder.CorrectedSymbols = 0;
            _decoder.CrcValid = _decoder.MissingEdc = false;
            if (mode == Lc8951DecoderMode.Monitor)
            {
                _decoder.Active = false;
                _decoder.Format = Lc8951SectorFormat.Unknown;
                PublishHeaders(sector, errors);
                cdc.stat[StatusDecodeIndex] = (byte)((cdc.stat[StatusDecodeIndex] & StatusCrcOk) | _decoder.SyncStatus);
                cdc.stat[StatusModeIndex] = (byte)((_decoder.RawMode << RawModeStatusShift) | _decoder.RawForm | (syncControl & Control1Mode2));
                cdc.stat[StatusValidationIndex] = _decoder.WordStatus;
                PublishDecoderInterrupt(cycle, monitor: true);
                return;
            }
            _decoder.Pointer = unchecked((ushort)(cdc.wa.Word + SectorHeaderOffset));
            StoreDecoderBlock(_decoder.Pointer, sector);
            if (_erasureRam is not null || errors.IndexOfAnyExcept((byte)0) >= 0)
                StoreDecoderErasures(_decoder.Pointer, errors);
            cdc.wa.Word = unchecked((ushort)(cdc.wa.Word + RawSectorSize));
            _decoder.HasBlock = true;
            _decoder.Phase = 0;
            _decoder.BlockCycle = cycle;
            _decoder.Deadline = NextBlockCycle(cycle);
            _decoder.Active = true;
            SelectDecoderFormat(sector, errors);
        }
        finally
        {
            if (completed && generation == _signalGeneration)
                PublishDecoderInterrupt(completedCycle, monitor: false, completedFormat);
        }
    }

    private void BeginRepeatedCorrection(int cycle)
    {
        _decoder.Mode = Lc8951DecoderMode.RepeatedCorrection;
        _decoder.Control0 = cdc.ctrl[Control0Index];
        _decoder.Control1 = cdc.ctrl[Control1Index];
        _decoder.Pointer = cdc.pt.Word;
        LoadDecoderBlock(_decoder.Pointer);
        Span<byte> errors = stackalloc byte[SerialErrorBytes];
        LoadDecoderErasures(_decoder.Pointer, errors);
        if ((_decoder.Control0 & Control0ErasureRam) == 0) errors.Clear();
        _decoder.CorrectedSymbols = 0;
        _decoder.CrcValid = _decoder.MissingEdc = false;
        _decoder.SyncStatus = _decoder.WordStatus = 0;
        SelectDecoderFormat(_decoderSector!, errors);
        _decoder.Phase = 0;
        _decoder.HasBlock = _decoder.Active = true;
        _decoder.BlockCycle = cycle;
        _decoder.Deadline = NextBlockCycle(cycle);
    }

    private bool CompleteDecoderBlock()
    {
        Span<byte> sector = _decoderSector!;
        Span<byte> errors = stackalloc byte[SerialErrorBytes];
        if (_decoder.Phase == 0)
        {
            _decoder.Control0 = cdc.ctrl[Control0Index];
            _decoder.Control1 = cdc.ctrl[Control1Index];
            _decoder.Mode = GetDecoderMode(_decoder.Control0);
            if ((_decoder.Control0 & Control0ProcessingMask) == 0)
            {
                _decoder.Active = false;
                return false;
            }
        }
        LoadDecoderErasures(_decoder.Pointer, errors);
        bool erasures = (_decoder.Control0 & Control0ErasureRam) != 0;
        if (!erasures) errors.Clear();
        if (_decoder.Phase == 0) SelectDecoderFormat(sector, errors);
        if (!_decoder.NoCorrection)
        {
            while (_decoder.Phase < EccPhaseCount)
            {
                var result = RunEccPhase(_decoder.Phase, sector, errors,
                    _decoder.Format != Lc8951SectorFormat.Mode1, _decoder.Control0, _decoder.Control1);
                _decoder.CorrectedSymbols += (ushort)result.Corrected;
                _decoder.Phase++;
            }
        }
        _decoder.Phase = EccPhaseCount;
        int offset = CurrentEdcOffset;
        int start = _decoder.Format == Lc8951SectorFormat.Mode1 ? Mode1EdcStart : Mode2EdcStart;
        _decoder.MissingEdc = _decoder.Format == Lc8951SectorFormat.Mode2Form2
            && BinaryPrimitives.ReadUInt32LittleEndian(sector[offset..]) == 0;
        _decoder.CrcValid = _decoder.EdcEnabled && ValidateEdc(sector, start, offset);
        bool eccValid = _decoder.NoCorrection
            || (_decoder.Control0 & (Control0CorrectionP | Control0CorrectionQ)) == 0
            || ValidateSectorEcc(sector);
        if (_decoder.CorrectedSymbols != 0)
        {
            StoreDecoderBlock(_decoder.Pointer, sector);
            if (erasures) StoreDecoderErasures(_decoder.Pointer, errors);
        }
        else if (erasures) StoreDecoderErasures(_decoder.Pointer, errors);
        cdc.pt.Word = _decoder.Pointer;
        PublishDecoderStatus(errors, eccValid);
        _decoder.Phase = DecoderCompletedPhase;
        _decoder.Active = false;
        return true;
    }
}
