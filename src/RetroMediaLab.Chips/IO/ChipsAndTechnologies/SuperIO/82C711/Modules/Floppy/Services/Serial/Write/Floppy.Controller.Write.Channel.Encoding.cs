using System.Runtime.CompilerServices;
using RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Enums;

using FloppyConstants = RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Constants.FloppyControllerConstants;

namespace RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Services;

internal sealed partial class FloppyControllerWriteChannel
{
    private static readonly ushort[] InterleaveTable =
        CreateInterleaveTable();

    private static ushort[] CreateInterleaveTable()
    {
        var table = new ushort[256];

        for (int i = 0; i < table.Length; i++)
        {
            uint value = (uint)i;

            value = (value | value << 4) & 0x0F0F;
            value = (value | value << 2) & 0x3333;
            value = (value | value << 1) & 0x5555;

            table[i] = (ushort)value;
        }

        return table;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private ushort EncodeWord(
        byte value,
        FloppyControllerWriteWordKind kind,
        ref bool previous)
    {
        if (_doubleDensity)
        {
            if (kind is FloppyControllerWriteWordKind.SyncA1
                     or FloppyControllerWriteWordKind.SyncC2)
            {
                ushort sync =
                    kind == FloppyControllerWriteWordKind.SyncA1
                        ? FloppyConstants.MfmA1Word
                        : FloppyConstants.MfmC2Word;

                previous = (sync & FloppyConstants.LowBit) != 0;

                return sync;
            }

            uint data = InterleaveTable[value];

            uint clocks =
                ~(data | (data >> 2)) & 0x5555u;

            // Le premier bit dépend du dernier bit
            // de données du mot précédent.
            if (previous)
                clocks &= ~0x4000u;

            previous = (value & 1) != 0;

            return (ushort)(data | (clocks << 1));
        }

        uint fmClocks = kind switch
        {
            FloppyControllerWriteWordKind.FmAddress =>
                FloppyConstants.FmAddressClockLane,

            FloppyControllerWriteWordKind.FmIndex =>
                FloppyConstants.FmIndexClockLane,

            _ => FloppyConstants.ClockLaneMask
        };

        previous = (value & 1) != 0;

        return (ushort)(InterleaveTable[value] | fmClocks);
    }
}
