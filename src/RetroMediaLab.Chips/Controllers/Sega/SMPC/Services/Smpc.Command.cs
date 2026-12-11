

namespace RetroMediaLab.Chips.Controllers.Sega.SMPC;


public sealed partial class Smpc
{

    private void SetSmem()
    {
        for (int index = 0; index < 4; index++)
            _state.Smem[index] = _state.Registers[index];
        _state.Output[31] = 0x17;
    }
}
