using RetroMediaLab.Chips.IO.NEC.UPD700x.UPD7002.Constants;

namespace RetroMediaLab.Chips.IO.NEC.UPD700x.UPD7002.Contracts;

[Flags]
public enum Adc7002Command : byte
{
    TwelveBitMode = Adc7002Constants.TwelveBitMode
}
