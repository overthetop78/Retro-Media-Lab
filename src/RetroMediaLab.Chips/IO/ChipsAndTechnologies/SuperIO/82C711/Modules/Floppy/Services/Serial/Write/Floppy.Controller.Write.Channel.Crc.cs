using RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Functions.ErrorCode;
using RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Enums;
using FloppyConstants = RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Constants.FloppyControllerConstants;

namespace RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Services;

/// <summary>Registre série du 765 : WCLK est fourni par la carte, WDATA reste non
/// précompensé. Les demandes de présélection PS et leur décalage externe sont distincts.</summary>
internal sealed partial class FloppyControllerWriteChannel
{

    // Preview only: neither CRC nor the sequencer advances until WCLK actually shifts DATA.
    internal ushort CrcAtWordEnd
    {
        get
        {
            var crc = Crc;
            if (CrcEnabled)
                for (var bit = _cells - 1; bit >= 0; bit--)
                    if ((bit & FloppyConstants.LowBit) == 0) crc = FloppyControllerCrc.AddBit(crc, (_word >> bit & FloppyConstants.LowBit) != 0);
            return crc;
        }
    }

    internal void ResetCrc(ushort seed = FloppyConstants.CrcInitial) => Crc = seed;
}
