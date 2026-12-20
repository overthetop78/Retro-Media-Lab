using RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Enums;
using RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Services;
using Upd765Constants = RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Constants.Upd765Constants;

namespace RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.UPD72065B.Services;

public sealed class Upd72065B : Upd765
{
    public Upd72065B(Func<int, byte> statusPins, Action<int, int> step,
        int clockFrequency = Upd765Constants.ReferenceClockHz)
        : base(statusPins, step, clockFrequency, Upd765Model.Upd72065B)
    {
    }
}
