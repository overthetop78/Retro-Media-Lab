using Aic010Ecc = RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Modules.Ecc.Services.Aic010Ecc;
using Aic010Sequencer = RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Modules.Sequencer.Services.Aic010Sequencer;
using Aic010ClockConstants = RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Modules.Clocks.Constants.Aic010ClockConstants;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Interfaces;
using Aic010RegisterConstants = RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Constants.Aic010RegisterConstants;

namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Services;

/// <summary>Registres internes AIC-010 ; les ports externes et la RAM de tampon restent au propriétaire.</summary>
/// <remarks>Une lecture non définie ou une pile vide retourne false sans inventer de valeur de bus.
/// Les paramètres d'horloge sont exposés au câblage ; ils ne sont pas des délais de temps hôte.</remarks>
public sealed partial class Aic010
{
    public byte ClockControl => Clocks.Control;
    public bool WriteAddressMarkOutput => Sequencer.AddressMarkOutputWindow
        && (WriteAddressMarkControl & (1 << Sequencer.OutputBitRing)) != 0;
    public byte GpioOutputEnable => (byte)(gpioControl & ~(gpioControl >> Aic010RegisterConstants.DecodeShift) & Aic010RegisterConstants.GpioMask);
    public byte GpioOutputLevels => (byte)(gpioOutput & GpioOutputEnable);
    /// <summary>Broches pilotées par le GPIO ou par le décodeur des ports externes.</summary>
    public byte PinOutputEnable => (byte)(gpioControl & Aic010RegisterConstants.GpioMask);
    /// <summary>Les sorties de décodage sont au repos haut et actives à zéro pendant leur cycle.</summary>
    public byte PinOutputLevels => (byte)(GpioOutputLevels | (DecodedPins & ~externalDecode));
    private byte DecodedPins => (byte)(gpioControl & (gpioControl >> Aic010RegisterConstants.DecodeShift) & Aic010RegisterConstants.GpioMask);
    public int CompareStartBit => ClockControl & Aic010ClockConstants.CompareStartMask;
    public bool ClockOutputsEnabled => (ClockControl & Aic010ClockConstants.ClocksHighImpedance) == 0;
    public int TransferClocksPerByte => (ClockControl & Aic010ClockConstants.FourTransferClocks) == 0
        ? Aic010ClockConstants.TwoCyclesPerByte : Aic010ClockConstants.FourCyclesPerByte;
    public int NonTransferClockSelection => (ClockControl >> Aic010ClockConstants.NonTransferClockShift) & Aic010ClockConstants.NonTransferClockMask;
    public bool HasStableNonTransferClock => NonTransferClockSelection != Aic010ClockConstants.UnstableNonTransferClock;

    public Aic010(IAic010SequencerBus buffer)
    {
        ArgumentNullException.ThrowIfNull(buffer);
        Ecc = new Aic010Ecc();
        Sequencer = new Aic010Sequencer(Ecc, buffer);
    }

}
