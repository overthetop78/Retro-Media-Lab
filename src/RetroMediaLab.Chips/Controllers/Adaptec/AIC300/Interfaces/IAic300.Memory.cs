namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC300.Interfaces;
public interface IAic300Memory
{
    byte ReadBuffer();
    void WriteBuffer(byte value);
}
