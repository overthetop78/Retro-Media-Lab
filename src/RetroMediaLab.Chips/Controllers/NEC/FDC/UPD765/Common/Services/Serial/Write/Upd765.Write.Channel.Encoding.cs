using System.Runtime.CompilerServices;
using RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Enums;

using Upd765Constants = RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Constants.Upd765Constants;

namespace RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Services;

internal sealed partial class Upd765WriteChannel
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
        Upd765WriteWordKind kind,
        ref bool previous)
    {
        if (_doubleDensity)
        {
            if (kind is Upd765WriteWordKind.SyncA1
                     or Upd765WriteWordKind.SyncC2)
            {
                ushort sync =
                    kind == Upd765WriteWordKind.SyncA1
                        ? Upd765Constants.MfmA1Word
                        : Upd765Constants.MfmC2Word;

                previous = (sync & Upd765Constants.LowBit) != 0;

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
            Upd765WriteWordKind.FmAddress =>
                Upd765Constants.FmAddressClockLane,

            Upd765WriteWordKind.FmIndex =>
                Upd765Constants.FmIndexClockLane,

            _ => Upd765Constants.ClockLaneMask
        };

        previous = (value & 1) != 0;

        return (ushort)(InterleaveTable[value] | fmClocks);
    }
}
