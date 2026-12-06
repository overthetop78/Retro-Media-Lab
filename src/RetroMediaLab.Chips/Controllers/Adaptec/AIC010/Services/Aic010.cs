using RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Interfaces;
using C = RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Constants.Aic010RegisterConstants;
using S = RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Constants.Aic010SequencerConstants;

namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Services;

/// <summary>Registres internes AIC-010 ; les ports externes et la RAM de tampon restent au propriétaire.</summary>
/// <remarks>Une lecture non définie ou une pile vide retourne false sans inventer de valeur de bus.
/// Les paramètres d'horloge sont exposés au câblage ; ils ne sont pas des délais de temps hôte.</remarks>
public sealed partial class Aic010 : IAic010
{
    private byte gpioControl;
    private byte gpioOutput;
    private byte gpioInputs;
    private bool branchInput;
    private byte externalDecode;

    public Aic010Ecc Ecc { get; }
    public Aic010Sequencer Sequencer { get; }
    public byte WriteAddressMarkControl { get; private set; }
    public byte DetectAddressMarkControl { get; private set; }
    public Aic010Clocks Clocks { get; } = new();
    public byte ClockControl => Clocks.Control;
    public bool WriteAddressMarkOutput => Sequencer.AddressMarkOutputWindow
        && (WriteAddressMarkControl & (1 << Sequencer.OutputBitRing)) != 0;
    public byte GpioOutputEnable => (byte)(gpioControl & ~(gpioControl >> C.DecodeShift) & C.GpioMask);
    public byte GpioOutputLevels => (byte)(gpioOutput & GpioOutputEnable);
    /// <summary>Broches pilotées par le GPIO ou par le décodeur des ports externes.</summary>
    public byte PinOutputEnable => (byte)(gpioControl & C.GpioMask);
    /// <summary>Les sorties de décodage sont au repos haut et actives à zéro pendant leur cycle.</summary>
    public byte PinOutputLevels => (byte)(GpioOutputLevels | (DecodedPins & ~externalDecode));
    private byte DecodedPins => (byte)(gpioControl & (gpioControl >> C.DecodeShift) & C.GpioMask);
    public int CompareStartBit => ClockControl & C.CompareStartMask;
    public bool ClockOutputsEnabled => (ClockControl & C.ClocksHighImpedance) == 0;
    public int TransferClocksPerByte => (ClockControl & C.FourTransferClocks) == 0
        ? C.TwoCyclesPerByte : C.FourCyclesPerByte;
    public int NonTransferClockSelection => (ClockControl >> C.NonTransferClockShift) & C.NonTransferClockMask;
    public bool HasStableNonTransferClock => NonTransferClockSelection != C.UnstableNonTransferClock;

    public Aic010(IAic010SequencerBus buffer)
    {
        ArgumentNullException.ThrowIfNull(buffer);
        Ecc = new Aic010Ecc();
        Sequencer = new Aic010Sequencer(Ecc, buffer);
    }

}
