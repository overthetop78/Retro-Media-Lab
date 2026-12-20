using Wd177xConstants = RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Constants.Wd177xConstants;

namespace RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Services;

internal sealed partial class Wd177xWriteChannel
{
    internal ushort PredictCrc()
    {
        var crc = _crc;
        for (var cell = _remainingCells - 1; cell >= 0; cell--)
            if ((cell & Wd177xConstants.LowBit) == 0) crc = Wd177xCrc.AddBit(crc, (_word >> cell & Wd177xConstants.LowBit) != 0);
        return crc;
    }

    internal void PresetCrc() => _crc = Wd177xConstants.CrcInitial;

    /// <summary>Premier bit du prochain DR, disponible avant la fin du mot en cours.</summary>
    internal void SetLookAhead(byte value) => _nextDataBit = (value & Wd177xConstants.DataHighBit) != 0;

    /// <summary>Octet DATA ordinaire : F5/F6/F7 ne sont pas des commandes de formatage ici.</summary>
    internal bool TryLoadData(byte value)
    {
        if (!_gate || !CanLoad) return false;
        LoadWord(Encode(value, Wd177xConstants.FmOrdinaryClock), Wd177xConstants.CellsPerWord);
        return true;
    }

    /// <summary>Octet fourni à Write Track ; F7 occupe deux octets de piste et un seul octet CPU.</summary>
    internal bool TryLoadFormat(byte value)
    {
        if (!_gate || !CanLoad) return false;
        if (value == Wd177xConstants.FormatCrc)
        {
            var high = (byte)(_crc >> Wd177xConstants.BitsPerByte);
            var low = (byte)_crc;
            var first = Encode(high, Wd177xConstants.FmOrdinaryClock);
            var second = Encode(low, Wd177xConstants.FmOrdinaryClock);
            LoadWord((uint)first << Wd177xConstants.CellsPerWord | second, Wd177xConstants.CellsPerWord * Wd177xConstants.CrcBytes);
            return true;
        }

        ushort word;
        if (DoubleDensity && value == Wd177xConstants.FormatA1)
        {
            // Deux A1 dans la graine, puis le troisième réellement décalé : CDB4 en fin de mot.
            _crc = Wd177xConstants.MfmCrcBeforeSync;
            _previousData = true;
            word = Wd177xConstants.MfmA1Word;
        }
        else if (DoubleDensity && value == Wd177xConstants.FormatC2)
        {
            _previousData = false;
            word = Wd177xConstants.MfmC2Word;
        }
        else
        {
            var clocks = Wd177xConstants.FmOrdinaryClock;
            if (!DoubleDensity)
            {
                if (value == Wd177xConstants.IdAddressMark || value is >= Wd177xConstants.FirstDataAddressMark and <= Wd177xConstants.LastDataAddressMark)
                {
                    clocks = Wd177xConstants.FmAddressClock;
                    _crc = Wd177xConstants.CrcInitial;
                }
                else if (value == Wd177xConstants.IndexAddressMark) clocks = Wd177xConstants.FmIndexClock;
                // F5/F6 sont interdits dans la fiche en FM : aucun effet spécial n'est inventé.
            }
            word = Encode(value, clocks);
        }
        LoadWord(word, Wd177xConstants.CellsPerWord);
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

        data = (data | (data << Wd177xConstants.NibbleBits))
            & Wd177xConstants.NibbleMergeMask;

        data = (data | (data << Wd177xConstants.CellsPerDataBit))
            & Wd177xConstants.PairMergeMask;

        return (data | (data << 1))
            & Wd177xConstants.AlternatingDataMask;
    }

    private ushort Encode(byte value, byte clocks)
    {
        var data = SpreadDataBits(value);

        int clockLane;

        if (DoubleDensity)
        {
            var previous = _previousData
                ? Wd177xConstants.CrcHighBit
                : 0;

            clockLane = ~(data << 1 | data >> 1 | previous)
                & Wd177xConstants.AlternatingClockMask;
        }
        else
        {
            clockLane = SpreadDataBits(clocks) << 1;
        }

        _previousData = (value & Wd177xConstants.LowBit) != 0;

        return (ushort)(data | clockLane);
    }
}
