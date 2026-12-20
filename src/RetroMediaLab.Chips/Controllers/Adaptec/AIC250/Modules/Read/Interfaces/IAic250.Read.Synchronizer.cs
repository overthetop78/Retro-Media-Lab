namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Interfaces;
internal interface IAic250ReadSynchronizer
{
    void Reset();
    bool ClockCell(bool cell, bool readGate);
}
