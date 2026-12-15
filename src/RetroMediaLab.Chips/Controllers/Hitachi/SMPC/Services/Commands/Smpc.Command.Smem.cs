namespace RetroMediaLab.Chips.Controllers.Hitachi.SMPC;

public sealed partial class Smpc
{

    private void SetSmem()
    {
        for (int index = 0; index < SmemLength; index++)
            _state.Smem[index] = _state.CommandInputs[index];
    }
}
