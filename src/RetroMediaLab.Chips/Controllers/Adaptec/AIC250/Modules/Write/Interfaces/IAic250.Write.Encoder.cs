namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Interfaces;
internal interface IAic250WriteEncoder
{
    void Reset();
    byte ClockBit(bool data, bool writeAddressMark);
}
