using RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Interfaces;
using C = RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Constants.Aic250WriteEncoderConstants;

namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Services;

/// <summary>Encode les bits NRZ et WAM en paires CLOCK/DATA MFM, retardées de trois bits.</summary>
/// <remarks>Sortie numérique nominale ; les délais analogiques de précompensation ne sont pas des cellules supplémentaires.</remarks>
public sealed class Aic250WriteEncoder : IAic250WriteEncoder
{
    private uint delay;
    private bool previousData;
    private bool suppressNextClock;

    /// <summary>Front de bit NRZ. Le résultat contient CLOCK au bit 1 et DATA au bit 0.</summary>
    public byte ClockBit(bool data, bool writeAddressMark)
    {
        var pair = data
            ? 1u
            : previousData || suppressNextClock
                ? 0u
                : 1u << C.ClockCellShift;
        var output = (byte)(delay >> (C.DelayCells - C.CellsPerBit));
        delay = ((delay << C.CellsPerBit) | pair) & C.DelayMask;
        previousData = data;
        suppressNextClock = writeAddressMark;
        return (byte)(output & C.PairMask);
    }

    public void Reset()
    {
        delay = 0;
        previousData = suppressNextClock = false;
    }
}
