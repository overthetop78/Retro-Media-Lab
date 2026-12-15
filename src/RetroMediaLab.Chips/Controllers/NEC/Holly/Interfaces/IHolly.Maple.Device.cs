namespace RetroMediaLab.Chips.Controllers.NEC.Holly;

public unsafe interface IHollyMapleDevice
{
    uint RawDma(uint* input, uint inputLength, uint* output);

    bool GetLightGunPosition();
}
