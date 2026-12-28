using RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Modules.Read.Constants;

namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Modules.Read.Services;

internal sealed partial class Aic250ReadPipeline
{
    private uint pipeline;
    public bool ClockCell(bool cell)
    {
        var output = (pipeline & Aic250ReadConstants.ReadDelayOutputMask) != 0;
        pipeline = (pipeline << 1) | (cell ? 1u : 0u);
        return output;
    }
}
