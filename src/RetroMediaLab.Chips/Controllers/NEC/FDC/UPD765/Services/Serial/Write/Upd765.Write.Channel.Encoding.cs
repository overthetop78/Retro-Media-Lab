using RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Enums;
using C = RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Constants.Upd765Constants;

namespace RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Services;

/// <summary>Registre série du 765 : WCLK est fourni par la carte, WDATA reste non
/// précompensé. Les demandes de présélection PS et leur décalage externe sont distincts.</summary>
internal sealed partial class Upd765WriteChannel
{

    private ushort EncodeWord(byte value, Upd765WriteWordKind kind, ref bool previous)
    {
        if (_doubleDensity && kind is Upd765WriteWordKind.SyncA1 or Upd765WriteWordKind.SyncC2)
        {
            var sync = kind == Upd765WriteWordKind.SyncA1 ? C.MfmA1Word : C.MfmC2Word;
            previous = (sync & C.LowBit) != 0;
            return sync;
        }
        var clocks = kind switch
        {
            Upd765WriteWordKind.FmAddress => C.FmAddressClock,
            Upd765WriteWordKind.FmIndex => C.FmIndexClock,
            _ => C.FmOrdinaryClock
        };
        var word = 0;
        for (var bit = C.BitsPerByte - 1; bit >= 0; bit--)
        {
            var data = (value >> bit & C.LowBit) != 0;
            var clock = _doubleDensity ? !(previous || data) : (clocks >> bit & C.LowBit) != 0;
            word = word << C.CellsPerDataBit | (clock ? C.RawClockBit : 0) | (data ? C.LowBit : 0);
            previous = data;
        }
        return (ushort)word;
    }
}
