using C = RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Constants.Wd177xConstants;

namespace RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Services;

internal sealed partial class Wd177xWriteChannel
{
    internal ushort PredictCrc()
    {
        var crc = _crc;
        for (var cell = _remainingCells - 1; cell >= 0; cell--)
            if ((cell & C.LowBit) == 0) crc = Wd177xCrc.AddBit(crc, (_word >> cell & C.LowBit) != 0);
        return crc;
    }

    internal void PresetCrc() => _crc = C.CrcInitial;

    /// <summary>Premier bit du prochain DR, disponible avant la fin du mot en cours.</summary>
    internal void SetLookAhead(byte value) => _nextDataBit = (value & C.DataHighBit) != 0;

    /// <summary>Octet DATA ordinaire : F5/F6/F7 ne sont pas des commandes de formatage ici.</summary>
    internal bool TryLoadData(byte value)
    {
        if (!_gate || !CanLoad) return false;
        LoadWord(Encode(value, C.FmOrdinaryClock), C.CellsPerWord);
        return true;
    }

    /// <summary>Octet fourni Ã  Write Track ; F7 occupe deux octets de piste et un seul octet CPU.</summary>
    internal bool TryLoadFormat(byte value)
    {
        if (!_gate || !CanLoad) return false;
        if (value == C.FormatCrc)
        {
            var high = (byte)(_crc >> C.BitsPerByte);
            var low = (byte)_crc;
            var first = Encode(high, C.FmOrdinaryClock);
            var second = Encode(low, C.FmOrdinaryClock);
            LoadWord((uint)first << C.CellsPerWord | second, C.CellsPerWord * C.CrcBytes);
            return true;
        }

        ushort word;
        if (DoubleDensity && value == C.FormatA1)
        {
            // Deux A1 dans la graine, puis le troisiÃ¨me rÃ©ellement dÃ©calÃ© : CDB4 en fin de mot.
            _crc = C.MfmCrcBeforeSync;
            _previousData = true;
            word = C.MfmA1Word;
        }
        else if (DoubleDensity && value == C.FormatC2)
        {
            _previousData = false;
            word = C.MfmC2Word;
        }
        else
        {
            var clocks = C.FmOrdinaryClock;
            if (!DoubleDensity)
            {
                if (value == C.IdAddressMark || value is >= C.FirstDataAddressMark and <= C.LastDataAddressMark)
                {
                    clocks = C.FmAddressClock;
                    _crc = C.CrcInitial;
                }
                else if (value == C.IndexAddressMark) clocks = C.FmIndexClock;
                // F5/F6 sont interdits dans la fiche en FM : aucun effet spÃ©cial n'est inventÃ©.
            }
            word = Encode(value, clocks);
        }
        LoadWord(word, C.CellsPerWord);
        return true;
    }
    private void LoadWord(uint word, int cells)
    {
        _word = word;
        _remainingCells = cells;
        _nextDataBit = false;
        _nextCell = _halfClocks + (ulong)CellHalfClocks;
    }
    private static int SpreadDataBits(byte value)
    {
        int data = value;

        data = (data | (data << C.NibbleBits))
            & C.NibbleMergeMask;

        data = (data | (data << C.CellsPerDataBit))
            & C.PairMergeMask;

        return (data | (data << 1))
            & C.AlternatingDataMask;
    }

    private ushort Encode(byte value, byte clocks)
    {
        var data = SpreadDataBits(value);

        int clockLane;

        if (DoubleDensity)
        {
            var previous = _previousData
                ? C.CrcHighBit
                : 0;

            clockLane = ~(data << 1 | data >> 1 | previous)
                & C.AlternatingClockMask;
        }
        else
        {
            clockLane = SpreadDataBits(clocks) << 1;
        }

        _previousData = (value & C.LowBit) != 0;

        return (ushort)(data | clockLane);
    }
}
