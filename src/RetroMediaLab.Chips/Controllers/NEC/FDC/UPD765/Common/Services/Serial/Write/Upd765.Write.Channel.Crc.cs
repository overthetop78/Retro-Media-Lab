using RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Functions.ErrorCode;
using RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Enums;
using Upd765Constants = RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Constants.Upd765Constants;

namespace RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Services;

/// <summary>Registre série du 765 : WCLK est fourni par la carte, WDATA reste non
/// précompensé. Les demandes de présélection PS et leur décalage externe sont distincts.</summary>
internal sealed partial class Upd765WriteChannel
{

    // Preview only: neither CRC nor the sequencer advances until WCLK actually shifts DATA.
    internal ushort CrcAtWordEnd
    {
        get
        {
            var crc = Crc;
            if (CrcEnabled)
                for (var bit = _cells - 1; bit >= 0; bit--)
                    if ((bit & Upd765Constants.LowBit) == 0) crc = Upd765Crc.AddBit(crc, (_word >> bit & Upd765Constants.LowBit) != 0);
            return crc;
        }
    }

    internal void ResetCrc(ushort seed = Upd765Constants.CrcInitial) => Crc = seed;
}
