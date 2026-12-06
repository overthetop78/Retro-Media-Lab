using RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Services;

namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Interfaces;

public interface IAic250
{
    Aic250ReadSynchronizer ReadSynchronizer { get; }
    Aic250ReadPipeline ReadPipeline { get; }
    Aic250WriteEncoder WriteEncoder { get; }
    void SetReadGate(bool active);
    void ResetReadSynchronization();
}
