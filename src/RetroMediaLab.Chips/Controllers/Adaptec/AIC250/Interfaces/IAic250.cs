
namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Interfaces;

public interface IAic250
{
    bool ClockReadSynchronization(bool cell, bool readGate);
    bool ClockReadPipeline(bool cell);
    byte ClockWriteBit(bool data, bool writeAddressMark);
    void SetReadGate(bool active);
    void ResetReadSynchronization();
}
