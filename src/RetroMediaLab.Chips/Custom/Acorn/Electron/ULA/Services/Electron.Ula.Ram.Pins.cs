namespace RetroMediaLab.Chips.Custom.Acorn.Electron.ULA.Services;

public sealed partial class ElectronUla
{
    public static ushort DecodeRamAddress(byte row, byte column)
        => ElectronRamAddress.Logical(row, column);

    public static byte MergeRamData(byte previous, byte pins, bool odd)
        => ElectronRamDataPins.Merge(previous, pins, odd);

    public static byte SelectRamData(byte data, bool odd)
        => ElectronRamDataPins.Select(data, odd);
}
