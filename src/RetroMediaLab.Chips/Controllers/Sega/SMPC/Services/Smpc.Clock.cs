

namespace RetroMediaLab.Chips.Controllers.Sega.SMPC;


public sealed partial class Smpc
{

    public void ChangeClock352()
    {
        _connections.ResetVdp1();
        _connections.ResetVdp2();
        _connections.ResetScu();
        _connections.ResetScsp();
        _connections.StopSlave();
        _connections.ChangeTiming(1);
        _state.DotSelect = 1;
        _connections.MasterNmi();
    }

    public void ChangeClock320()
    {
        _connections.ResetVdp1();
        _connections.ResetVdp2();
        _connections.ResetScu();
        _connections.ResetScsp();
        _connections.StopSlave();
        _connections.ChangeTiming(0);
        _state.DotSelect = 0;
        _connections.MasterNmi();
    }
}
