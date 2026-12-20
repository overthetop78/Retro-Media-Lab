using RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Enums;
using FloppyConstants = RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Constants.FloppyControllerConstants;

namespace RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Services;

/// <summary>Réception RDATA/WINDOW. Le PLL est externe au µPD765 ; aucune rotation
/// ni récupération d'horloge hôte n'est inventée ici. NEC accepte les deux polarités de WINDOW.</summary>
internal sealed partial class FloppyControllerReadChannel
{

    private void ShiftCell(bool transition)
    {
        _history = _history << 1 | (transition ? 1U : 0U);
        var word = (ushort)_history;
        if (_doubleDensity)
        {
            if (word == FloppyConstants.MfmA1Word)
            {
                bool wordBoundary =
                    !_aligned || (_cells & FloppyConstants.LowBit) != 0;

                bool zeroPrefix =
                    (_history >> FloppyConstants.EncodedCellsPerByte)
                    == FloppyConstants.MfmZeroWord;

                if (wordBoundary || zeroPrefix)
                {
                    Synchronize(
                        FloppyConstants.SyncA1,
                        FloppyControllerReadWordKind.SyncA1);

                    return;
                }
            }
            else if (word == FloppyConstants.MfmC2Word)
            {
                bool wordBoundary =
                    !_aligned || (_cells & FloppyConstants.LowBit) != 0;

                if (wordBoundary)
                {
                    bool zeroPrefix =
                        (_history >> FloppyConstants.EncodedCellsPerByte)
                        == FloppyConstants.MfmZeroWord;

                    bool nextC2 =
                        _c2Run != 0 &&
                        _cells == FloppyConstants.EncodedCellsPerByte - 1;

                    if (zeroPrefix || nextC2)
                    {
                        Synchronize(
                            FloppyConstants.SyncC2,
                            FloppyControllerReadWordKind.SyncC2);

                        return;
                    }
                }
            }
        }
        else
        {
            var clocks = word & FloppyConstants.ClockLaneMask;

            if (clocks == FloppyConstants.FmAddressClockLane)
            {
                byte data = DecodeData(word);

                if (IsAddressMark(data))
                {
                    Synchronize(
                        data,
                        FloppyControllerReadWordKind.AddressMark);

                    return;
                }
            }
            else if (clocks == FloppyConstants.FmIndexClockLane)
            {
                byte data = DecodeData(word);

                if (data == FloppyConstants.IndexAddressMark)
                {
                    Synchronize(
                        data,
                        FloppyControllerReadWordKind.IndexMark);

                    return;
                }
            }
        }

        if (!_aligned || ++_cells != FloppyConstants.EncodedCellsPerByte) return;
        _cells = 0;
        var value = DecodeData(word);
        var valid = ValidClocks(word);
        var kind = FloppyControllerReadWordKind.Data;
        if (_doubleDensity && valid)
        {
            if (_a1Run >= FloppyConstants.MfmSyncWords && IsAddressMark(value)) kind = FloppyControllerReadWordKind.AddressMark;
            else if (_c2Run >= FloppyConstants.MfmSyncWords && value == FloppyConstants.IndexAddressMark) kind = FloppyControllerReadWordKind.IndexMark;
        }
        _a1Run = _c2Run = 0;
        ByteReceived?.Invoke(value, kind, valid);
    }

    private bool ValidClocks(ushort word)
    {
        if (!_doubleDensity) return (word & FloppyConstants.ClockLaneMask) == FloppyConstants.ClockLaneMask;
        var data = word & FloppyConstants.DataLaneMask;
        var previous = _previousData ? FloppyConstants.CrcHighBit : 0;
        var expected = ~(data << 1 | data >> 1 | previous) & FloppyConstants.ClockLaneMask;
        _previousData = (data & FloppyConstants.LowBit) != 0;
        return (word & FloppyConstants.ClockLaneMask) == expected;
    }

    private static bool IsAddressMark(byte data) =>
        data is FloppyConstants.IdAddressMark or FloppyConstants.DataAddressMark or FloppyConstants.DeletedAddressMark;

    private static byte DecodeData(int word)
    {
        var data = word & FloppyConstants.DataLaneMask;
        data = (data | data >> 1) & FloppyConstants.PairMergeMask;
        data = (data | data >> 2) & FloppyConstants.NibbleMergeMask;
        return (byte)((data | data >> 4) & FloppyConstants.ByteMask);
    }
}
