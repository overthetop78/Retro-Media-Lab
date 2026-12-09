using RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Enums;
using RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Interfaces;
using C = RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Constants.Upd765Constants;

namespace RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Services;

/// <summary>NEC 765 command processor and serial channels. No medium, rotation or physical head position is owned here.</summary>
public sealed partial class Upd765 : IUpd765
{

    private void Result(ReadOnlySpan<byte> bytes, bool interrupt = false)
    {
        bytes.CopyTo(_results);
        _resultCount = bytes.Length;
        _resultOffset = 0;
        _phase = Upd765Phase.Result;
        _serialPhase = Upd765SerialPhase.Idle;
        _delay = 0;
        _resultInterrupt = interrupt;
        SetRequest(false);
        UpdateInterrupt();
    }
}
