

namespace RetroMediaLab.Chips.Controllers.Sega.SMPC;


public sealed partial class Smpc
{

    public SmpcState.Region RegionId => _state.RegionId;

    public void RecheckRegion()
    {
        if (_state.RegionSetting == SmpcState.Region.AutoDetect)
        {
            _state.RegionId = _connections.Cs2GetRegionId();
            if (_state.RegionId == SmpcState.Region.AutoDetect)
                _state.RegionId = SmpcState.Region.Japan;
        }
        else
            _connections.Cs2GetIp();
    }

    public void SetupQuickLoad()
    {
        _state.Command = 0x10;
        _state.ResetDisabled = 0;
    }


    public void Reset()
    {
        Array.Clear(_state.Registers);
        Array.Clear(_state.Smem);
        RecheckRegion();
        _state.DotSelect = 0;
        _state.MasterNmi = 0;
        _state.SystemReset = 0;
        _state.SoundReset = 0;
        _state.ResetDisabled = 1;
        _state.Ste = 0;
        _state.ResetButton = 0;
        _state.Intback = 0;
        _state.IntbackInput0 = 0;
        _state.FirstPeripheral = 0;
        _state.Timing = 0;
        _state.RtcSetAwaitingCommit = false;

        _state.Port1.Offset = 0;
        _state.Port1.Size = 0;
        Array.Clear(_state.Port1.Data);
        _state.Port2.Offset = 0;
        _state.Port2.Size = 0;
        Array.Clear(_state.Port2.Data);
    }

    private void StartSound()
    {
        _connections.StartM68k();
        _state.Output[31] = 0x06;
    }

    private void StopSound()
    {
        _connections.StopM68k();
        _state.Output[31] = 0x07;
    }

    public void ResetButton()
    {
        if (_state.ResetDisabled != 0)
            return;
        _connections.SendMasterInterrupt(0xB, 16);
    }

    private void EnableReset()
    {
        _state.ResetDisabled = 0;
        _state.Output[31] = 0x19;
    }

    private void DisableReset()
    {
        _state.ResetDisabled = 1;
        _state.Output[31] = 0x1A;
    }
}
