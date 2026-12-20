using ElectronRamConstants = RetroMediaLab.Chips.Custom.Acorn.Electron.ULA.Constants.ElectronRamConstants;

namespace RetroMediaLab.Chips.Custom.Acorn.Electron.ULA.Services;

/// <summary>Four DRAM data lines: even and odd groups share the same physical pins.</summary>
internal static class ElectronRamDataPins
{
    public static byte Select(byte data, bool odd)
    {
        var group = (odd ? data >> ElectronRamConstants.LaneShift : data) & ElectronRamConstants.EvenMask;
        group = (group | (group >> ElectronRamConstants.LaneShift)) & ElectronRamConstants.PairMask;
        return (byte)((group | (group >> ElectronRamConstants.GroupShift)) & ElectronRamConstants.NibbleMask);
    }

    /// <summary>A write strobe replaces one group, preserving the four unwired bits.</summary>
    public static byte Merge(byte previous, byte pins, bool odd) => odd
        ? (byte)((previous & ElectronRamConstants.EvenMask) | (Spread(pins) << ElectronRamConstants.LaneShift))
        : (byte)((previous & ElectronRamConstants.OddMask) | Spread(pins));

    internal static int Spread(byte pins)
    {
        var group = pins & ElectronRamConstants.NibbleMask;
        group = (group | (group << ElectronRamConstants.GroupShift)) & ElectronRamConstants.PairMask;
        return (group | (group << ElectronRamConstants.LaneShift)) & ElectronRamConstants.EvenMask;
    }
}
