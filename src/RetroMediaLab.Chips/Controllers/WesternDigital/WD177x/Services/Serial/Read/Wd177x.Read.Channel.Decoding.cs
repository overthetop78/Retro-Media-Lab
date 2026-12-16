using RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Enums;
using C = RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Constants.Wd177xConstants;

namespace RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Services;

internal sealed partial class Wd177xReadChannel
{
    private void ShiftCell(bool transition)
    {
        _history = _history << 1 | (transition ? 1U : 0U);
        _shift = (ushort)_history;
        if (_doubleDensity)
        {
            // Une fois la phase clock/data établie, un motif décalé d'une demi-cellule
            // ne constitue pas un mot à horloge manquante. Les données MFM ordinaires
            // peuvent présenter le même motif dans cette mauvaise phase.
            var clockPhase = !_aligned || (_wordBits & C.LowBit) != 0;
            var zeroPreamble = (_history >> C.CellsPerWord) == C.MfmZeroWord;
            if ((clockPhase || zeroPreamble) && _shift == C.MfmA1Word)
            {
                Synchronize(C.SyncA1, Wd177xReadWordKind.SyncA1);
                return;
            }
            var consecutiveC2 = _c2Run != 0 && _wordBits == C.CellsPerWord - 1;
            if (clockPhase && (zeroPreamble || consecutiveC2) && _shift == C.MfmC2Word)
            {
                Synchronize(C.SyncC2, Wd177xReadWordKind.SyncC2);
                return;
            }
        }
        else if (((_history >> C.CellsPerWord) & C.FmZeroPrefixMask) == C.FmZeroPrefix)
        {
            var clocks = _shift & C.AlternatingClockMask;
            if (clocks == C.FmAddressClockLane)
            {
                var data = DecodeLane(_shift);
                if (data is >= C.FirstFmAddressMark and <= C.LastFmAddressMark)
                {
                    Synchronize(data, Wd177xReadWordKind.AddressMark);
                    return;
                }
            }
            else if (clocks == C.FmIndexClockLane && DecodeLane(_shift) == C.IndexAddressMark)
            {
                Synchronize(C.IndexAddressMark, Wd177xReadWordKind.IndexMark);
                return;
            }
        }

        if (!_aligned || ++_wordBits != C.CellsPerWord) return;
        _wordBits = 0;
        var value = DecodeLane(_shift);
        var valid = ValidClocks();
        var kind = Wd177xReadWordKind.Data;
        if (_doubleDensity && valid)
        {
            if (_a1Run >= C.MfmSyncWords && (value == C.IdAddressMark
                || value is >= C.FirstDataAddressMark and <= C.LastDataAddressMark))
                kind = Wd177xReadWordKind.AddressMark;
            else if (_c2Run >= C.MfmSyncWords && value == C.IndexAddressMark)
                kind = Wd177xReadWordKind.IndexMark;
        }
        _a1Run = 0;
        _c2Run = 0;
        ByteReceived?.Invoke(value, kind, valid);
    }

    private void Synchronize(byte value, Wd177xReadWordKind kind)
    {
        var consecutive = _aligned && _wordBits == C.CellsPerWord - 1;
        _aligned = true;
        _wordBits = 0;
        _previousDataBit = (value & C.LowBit) != 0;
        _a1Run = kind == Wd177xReadWordKind.SyncA1 ? (consecutive ? Math.Min(C.MfmSyncWords, _a1Run + 1) : 1) : 0;
        _c2Run = kind == Wd177xReadWordKind.SyncC2 ? (consecutive ? Math.Min(C.MfmSyncWords, _c2Run + 1) : 1) : 0;
        ByteReceived?.Invoke(value, kind, true);
    }

    private bool ValidClocks()
    {
        if (!_doubleDensity) return (_shift & C.AlternatingClockMask) == C.AlternatingClockMask;
        var data = _shift & C.AlternatingDataMask;
        var previous = _previousDataBit ? C.CrcHighBit : 0;
        var expected = ~(data << 1 | data >> 1 | previous) & C.AlternatingClockMask;
        _previousDataBit = (data & C.LowBit) != 0;
        return (_shift & C.AlternatingClockMask) == expected;
    }

    private static byte DecodeLane(int word)
    {
        var value = word & C.AlternatingDataMask;
        value = (value | value >> 1) & C.PairMergeMask;
        value = (value | value >> 2) & C.NibbleMergeMask;
        return (byte)((value | value >> 4) & C.ByteMask);
    }
}
