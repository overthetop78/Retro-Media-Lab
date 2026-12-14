namespace RetroMediaLab.Chips.Controllers.Sega.Holly;

public unsafe interface IHollyMapleDevice
{
    uint RawDma(uint* input, uint inputLength, uint* output);

    bool GetLightGunPosition();
}
