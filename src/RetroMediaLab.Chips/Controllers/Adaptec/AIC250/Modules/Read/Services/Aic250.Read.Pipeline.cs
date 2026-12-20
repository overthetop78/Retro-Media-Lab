using RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Constants;
namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Services;
internal sealed class Aic250ReadPipeline
{
    private uint pipeline;
    public bool ClockCell(bool cell)
    {
        var output = (pipeline & Aic250ReadSynchronizerConstants.ReadDelayOutputMask) != 0;
        pipeline = (pipeline << 1) | (cell ? 1u : 0u);
        return output;
    }
    public void Reset() => pipeline = 0;
}
