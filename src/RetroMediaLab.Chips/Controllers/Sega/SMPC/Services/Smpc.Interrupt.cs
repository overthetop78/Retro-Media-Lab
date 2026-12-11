

namespace RetroMediaLab.Chips.Controllers.Sega.SMPC;


public sealed partial class Smpc
{

    private void RequestNmi()
    {
        _connections.SendMasterInterrupt(0xB, 16);
        _state.Output[31] = 0x18;
    }
}
