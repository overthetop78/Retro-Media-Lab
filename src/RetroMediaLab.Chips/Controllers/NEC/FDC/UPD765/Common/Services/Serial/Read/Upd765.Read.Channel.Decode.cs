using RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Enums;
using C = RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Constants.Upd765Constants;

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
            if (word == C.MfmA1Word)
            {
                bool wordBoundary =
                    !_aligned || (_cells & C.LowBit) != 0;

                bool zeroPrefix =
                    (_history >> C.EncodedCellsPerByte)
                    == C.MfmZeroWord;

                if (wordBoundary || zeroPrefix)
                {
                    Synchronize(
                        C.SyncA1,
                        Upd765ReadWordKind.SyncA1);

                    return;
                }
            }
            else if (word == C.MfmC2Word)
            {
                bool wordBoundary =
                    !_aligned || (_cells & C.LowBit) != 0;

                if (wordBoundary)
                {
                    bool zeroPrefix =
                        (_history >> C.EncodedCellsPerByte)
                        == C.MfmZeroWord;

                    bool nextC2 =
                        _c2Run != 0 &&
                        _cells == C.EncodedCellsPerByte - 1;

                    if (zeroPrefix || nextC2)
                    {
                        Synchronize(
                            C.SyncC2,
                            Upd765ReadWordKind.SyncC2);

                        return;
                    }
                }
            }
        }
        else
        {
            var clocks = word & C.ClockLaneMask;

            if (clocks == C.FmAddressClockLane)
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
            else if (clocks == C.FmIndexClockLane)
            {
                byte data = DecodeData(word);

                if (data == C.IndexAddressMark)
                {
                    Synchronize(
                        data,
                        Upd765ReadWordKind.IndexMark);

                    return;
                }
            }
        }

        if (!_aligned || ++_cells != C.EncodedCellsPerByte) return;
        _cells = 0;
        var value = DecodeData(word);
        var valid = ValidClocks(word);
        var kind = Upd765ReadWordKind.Data;
        if (_doubleDensity && valid)
        {
            if (_a1Run >= C.MfmSyncWords && IsAddressMark(value)) kind = Upd765ReadWordKind.AddressMark;
            else if (_c2Run >= C.MfmSyncWords && value == C.IndexAddressMark) kind = Upd765ReadWordKind.IndexMark;
        }
        _a1Run = _c2Run = 0;
        ByteReceived?.Invoke(value, kind, valid);
    }

    private bool ValidClocks(ushort word)
    {
        if (!_doubleDensity) return (word & C.ClockLaneMask) == C.ClockLaneMask;
        var data = word & C.DataLaneMask;
        var previous = _previousData ? C.CrcHighBit : 0;
        var expected = ~(data << 1 | data >> 1 | previous) & C.ClockLaneMask;
        _previousData = (data & C.LowBit) != 0;
        return (word & C.ClockLaneMask) == expected;
    }

    private static bool IsAddressMark(byte data) =>
        data is C.IdAddressMark or C.DataAddressMark or C.DeletedAddressMark;

    private static byte DecodeData(int word)
    {
        var data = word & C.DataLaneMask;
        data = (data | data >> 1) & C.PairMergeMask;
        data = (data | data >> 2) & C.NibbleMergeMask;
        return (byte)((data | data >> 4) & C.ByteMask);
    }
}
