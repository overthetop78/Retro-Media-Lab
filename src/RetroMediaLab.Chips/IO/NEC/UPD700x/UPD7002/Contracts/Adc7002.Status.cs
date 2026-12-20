using RetroMediaLab.Chips.IO.NEC.UPD700x.UPD7002.Constants;

namespace RetroMediaLab.Chips.IO.NEC.UPD700x.UPD7002.Contracts;

[Flags]
public enum Adc7002Status : byte
{
    Busy = Adc7002Constants.Busy,
    Complete = Adc7002Constants.Complete
}
