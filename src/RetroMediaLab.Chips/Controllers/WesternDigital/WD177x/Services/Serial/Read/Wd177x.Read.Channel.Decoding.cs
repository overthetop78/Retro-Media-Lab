using RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Enums;
using Wd177xConstants = RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Constants.Wd177xConstants;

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
            var clockPhase = !_aligned || (_wordBits & Wd177xConstants.LowBit) != 0;
            var zeroPreamble = (_history >> Wd177xConstants.CellsPerWord) == Wd177xConstants.MfmZeroWord;
            if ((clockPhase || zeroPreamble) && _shift == Wd177xConstants.MfmA1Word)
            {
                Synchronize(Wd177xConstants.SyncA1, Wd177xReadWordKind.SyncA1);
                return;
            }
            var consecutiveC2 = _c2Run != 0 && _wordBits == Wd177xConstants.CellsPerWord - 1;
            if (clockPhase && (zeroPreamble || consecutiveC2) && _shift == Wd177xConstants.MfmC2Word)
            {
                Synchronize(Wd177xConstants.SyncC2, Wd177xReadWordKind.SyncC2);
                return;
            }
        }
        else if (((_history >> Wd177xConstants.CellsPerWord) & Wd177xConstants.FmZeroPrefixMask) == Wd177xConstants.FmZeroPrefix)
        {
            var clocks = _shift & Wd177xConstants.AlternatingClockMask;
            if (clocks == Wd177xConstants.FmAddressClockLane)
            {
                var data = DecodeLane(_shift);
                if (data is >= Wd177xConstants.FirstFmAddressMark and <= Wd177xConstants.LastFmAddressMark)
                {
                    Synchronize(data, Wd177xReadWordKind.AddressMark);
                    return;
                }
            }
            else if (clocks == Wd177xConstants.FmIndexClockLane && DecodeLane(_shift) == Wd177xConstants.IndexAddressMark)
            {
                Synchronize(Wd177xConstants.IndexAddressMark, Wd177xReadWordKind.IndexMark);
                return;
            }
        }

        if (!_aligned || ++_wordBits != Wd177xConstants.CellsPerWord) return;
        _wordBits = 0;
        var value = DecodeLane(_shift);
        var valid = ValidClocks();
        var kind = Wd177xReadWordKind.Data;
        if (_doubleDensity && valid)
        {
            if (_a1Run >= Wd177xConstants.MfmSyncWords && (value == Wd177xConstants.IdAddressMark
                || value is >= Wd177xConstants.FirstDataAddressMark and <= Wd177xConstants.LastDataAddressMark))
                kind = Wd177xReadWordKind.AddressMark;
            else if (_c2Run >= Wd177xConstants.MfmSyncWords && value == Wd177xConstants.IndexAddressMark)
                kind = Wd177xReadWordKind.IndexMark;
        }
        _a1Run = 0;
        _c2Run = 0;
        ByteReceived?.Invoke(value, kind, valid);
    }

    private void Synchronize(byte value, Wd177xReadWordKind kind)
    {
        var consecutive = _aligned && _wordBits == Wd177xConstants.CellsPerWord - 1;
        _aligned = true;
        _wordBits = 0;
        _previousDataBit = (value & Wd177xConstants.LowBit) != 0;
        _a1Run = kind == Wd177xReadWordKind.SyncA1 ? (consecutive ? Math.Min(Wd177xConstants.MfmSyncWords, _a1Run + 1) : 1) : 0;
        _c2Run = kind == Wd177xReadWordKind.SyncC2 ? (consecutive ? Math.Min(Wd177xConstants.MfmSyncWords, _c2Run + 1) : 1) : 0;
        ByteReceived?.Invoke(value, kind, true);
    }

    private bool ValidClocks()
    {
        if (!_doubleDensity) return (_shift & Wd177xConstants.AlternatingClockMask) == Wd177xConstants.AlternatingClockMask;
        var data = _shift & Wd177xConstants.AlternatingDataMask;
        var previous = _previousDataBit ? Wd177xConstants.CrcHighBit : 0;
        var expected = ~(data << 1 | data >> 1 | previous) & Wd177xConstants.AlternatingClockMask;
        _previousDataBit = (data & Wd177xConstants.LowBit) != 0;
        return (_shift & Wd177xConstants.AlternatingClockMask) == expected;
    }

    private static byte DecodeLane(int word)
    {
        var value = word & Wd177xConstants.AlternatingDataMask;
        value = (value | value >> 1) & Wd177xConstants.PairMergeMask;
        value = (value | value >> 2) & Wd177xConstants.NibbleMergeMask;
        return (byte)((value | value >> 4) & Wd177xConstants.ByteMask);
    }
}
