using RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Enums;
using Upd765Constants = RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Constants.Upd765Constants;

namespace RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Services;

/// <summary>Réception RDATA/WINDOW. Le PLL est externe au µPD765 ; aucune rotation
/// ni récupération d'horloge hôte n'est inventée ici. NEC accepte les deux polarités de WINDOW.</summary>
internal sealed partial class Upd765ReadChannel
{

    private void ShiftCell(bool transition)
    {
        _history = _history << 1 | (transition ? 1U : 0U);
        var word = (ushort)_history;
        if (_doubleDensity)
        {
            if (word == Upd765Constants.MfmA1Word)
            {
                bool wordBoundary =
                    !_aligned || (_cells & Upd765Constants.LowBit) != 0;

                bool zeroPrefix =
                    (_history >> Upd765Constants.EncodedCellsPerByte)
                    == Upd765Constants.MfmZeroWord;

                if (wordBoundary || zeroPrefix)
                {
                    Synchronize(
                        Upd765Constants.SyncA1,
                        Upd765ReadWordKind.SyncA1);

                    return;
                }
            }
            else if (word == Upd765Constants.MfmC2Word)
            {
                bool wordBoundary =
                    !_aligned || (_cells & Upd765Constants.LowBit) != 0;

                if (wordBoundary)
                {
                    bool zeroPrefix =
                        (_history >> Upd765Constants.EncodedCellsPerByte)
                        == Upd765Constants.MfmZeroWord;

                    bool nextC2 =
                        _c2Run != 0 &&
                        _cells == Upd765Constants.EncodedCellsPerByte - 1;

                    if (zeroPrefix || nextC2)
                    {
                        Synchronize(
                            Upd765Constants.SyncC2,
                            Upd765ReadWordKind.SyncC2);

                        return;
                    }
                }
            }
        }
        else
        {
            var clocks = word & Upd765Constants.ClockLaneMask;

            if (clocks == Upd765Constants.FmAddressClockLane)
            {
                byte data = DecodeData(word);

                if (IsAddressMark(data))
                {
                    Synchronize(
                        data,
                        Upd765ReadWordKind.AddressMark);

                    return;
                }
            }
            else if (clocks == Upd765Constants.FmIndexClockLane)
            {
                byte data = DecodeData(word);

                if (data == Upd765Constants.IndexAddressMark)
                {
                    Synchronize(
                        data,
                        Upd765ReadWordKind.IndexMark);

                    return;
                }
            }
        }

        if (!_aligned || ++_cells != Upd765Constants.EncodedCellsPerByte) return;
        _cells = 0;
        var value = DecodeData(word);
        var valid = ValidClocks(word);
        var kind = Upd765ReadWordKind.Data;
        if (_doubleDensity && valid)
        {
            if (_a1Run >= Upd765Constants.MfmSyncWords && IsAddressMark(value)) kind = Upd765ReadWordKind.AddressMark;
            else if (_c2Run >= Upd765Constants.MfmSyncWords && value == Upd765Constants.IndexAddressMark) kind = Upd765ReadWordKind.IndexMark;
        }
        _a1Run = _c2Run = 0;
        ByteReceived?.Invoke(value, kind, valid);
    }

    private bool ValidClocks(ushort word)
    {
        if (!_doubleDensity) return (word & Upd765Constants.ClockLaneMask) == Upd765Constants.ClockLaneMask;
        var data = word & Upd765Constants.DataLaneMask;
        var previous = _previousData ? Upd765Constants.CrcHighBit : 0;
        var expected = ~(data << 1 | data >> 1 | previous) & Upd765Constants.ClockLaneMask;
        _previousData = (data & Upd765Constants.LowBit) != 0;
        return (word & Upd765Constants.ClockLaneMask) == expected;
    }

    private static bool IsAddressMark(byte data) =>
        data is Upd765Constants.IdAddressMark or Upd765Constants.DataAddressMark or Upd765Constants.DeletedAddressMark;

    private static byte DecodeData(int word)
    {
        var data = word & Upd765Constants.DataLaneMask;
        data = (data | data >> 1) & Upd765Constants.PairMergeMask;
        data = (data | data >> 2) & Upd765Constants.NibbleMergeMask;
        return (byte)((data | data >> 4) & Upd765Constants.ByteMask);
    }
}
