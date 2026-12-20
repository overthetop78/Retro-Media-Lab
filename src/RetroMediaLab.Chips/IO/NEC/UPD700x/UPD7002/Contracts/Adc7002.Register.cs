using RetroMediaLab.Chips.IO.NEC.UPD700x.UPD7002.Constants;

namespace RetroMediaLab.Chips.IO.NEC.UPD700x.UPD7002.Contracts;

public enum Adc7002Register
{
    Status = Adc7002Constants.StatusRegister,
    High = Adc7002Constants.HighRegister,
    Low = Adc7002Constants.LowRegister,
    Test = Adc7002Constants.TestRegister
}
