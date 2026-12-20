using RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Contracts;
using RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Enums;
using RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Interfaces;
using Upd765Constants = RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Constants.Upd765Constants;

namespace RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Services;

/// <summary>NEC 765 command processor and serial channels. No medium, rotation or physical head position is owned here.</summary>
public abstract partial class Upd765 : IUpd765
{
    public long ByteTicks => Math.Max(1, (long)_clock * Upd765Constants.BitsPerByte * (Mfm ? 1 : 2) / (int)_rate);

    /// <summary>Board data-rate description; the actual serial clocks remain WCLK and WINDOW inputs.</summary>
    public Upd765DataRate DataRate
    {
        get => _rate;
        set
        {
            if (!Enum.IsDefined(value)) throw new ArgumentOutOfRangeException(nameof(value));
            _rate = value;
        }
    }
}
