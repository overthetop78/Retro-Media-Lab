using ElectronRamConstants = RetroMediaLab.Chips.Custom.Acorn.Electron.ULA.Constants.ElectronRamConstants;

namespace RetroMediaLab.Chips.Custom.Acorn.Electron.ULA.Services;

/// <summary>Ferranti sheet 8: RA0–RA7 for the selected CPU or video address.</summary>
/// <remarks>A15 is decoded separately by write control. Column parity selects the data group.</remarks>
internal static class ElectronRamAddress
{
    public static byte Row(ushort address) => (byte)(
        ((address >> ElectronRamConstants.RowLowShift) & ElectronRamConstants.RowLowMask)
        | ((address & ElectronRamConstants.RowBitFiveMask) << ElectronRamConstants.RowBitFiveShift)
        | ((address & ElectronRamConstants.RowBitSixMask) << ElectronRamConstants.RowBitSixShift)
        | ((address & ElectronRamConstants.RowBitSevenMask) >> ElectronRamConstants.RowBitSevenShift));

    public static byte Column(ushort address, bool odd) => (byte)(
        ((address >> ElectronRamConstants.ColumnLowShift) & ElectronRamConstants.ColumnLowMask)
        | ((address & ElectronRamConstants.ColumnBitSixMask) << ElectronRamConstants.ColumnBitSixShift)
        | (odd ? ElectronRamConstants.ColumnParityMask : 0));

    /// <summary>Logical byte selected by latched physical row and column pins; parity is separate.</summary>
    public static ushort Logical(byte row, byte column) => (ushort)(
        ((row & ElectronRamConstants.RowLowMask) << ElectronRamConstants.RowLowShift)
        | ((row >> ElectronRamConstants.RowBitFiveShift) & ElectronRamConstants.RowBitFiveMask)
        | ((row >> ElectronRamConstants.RowBitSixShift) & ElectronRamConstants.RowBitSixMask)
        | ((row << ElectronRamConstants.RowBitSevenShift) & ElectronRamConstants.RowBitSevenMask)
        | ((column & ElectronRamConstants.ColumnLowMask) << ElectronRamConstants.ColumnLowShift)
        | ((column >> ElectronRamConstants.ColumnBitSixShift) & ElectronRamConstants.ColumnBitSixMask));
}
