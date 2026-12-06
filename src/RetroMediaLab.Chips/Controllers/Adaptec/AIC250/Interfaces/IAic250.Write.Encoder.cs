namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Interfaces;
public interface IAic250WriteEncoder
{
    void Reset();
    byte ClockBit(bool data, bool writeAddressMark);
}
