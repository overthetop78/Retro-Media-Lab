using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Enums;
using C = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000FormatChannelConstants;
using F = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000FieldConstants;
using M = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000MfmConstants;
using P = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000ParameterConstants;
using S = RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Constants.Aic010SequencerConstants;
using W = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000WriteSequencerConstants;
using Encoding = RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Constants.Aic250WriteEncoderConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Services;

/// <summary>Segment de sortie DATA du séquenceur : préambule, marque, contenu, ECC et postambule.</summary>
/// <remarks>Le propriétaire décide quand ouvrir ce segment après lecture de l'ID ; aucune recherche
/// de secteur, impulsion INDEX, image ou commande SCSI n'est synthétisée ici.</remarks>
public sealed class Acb4000WriteChannel
{
    private Acb4000WriteChannelPhase phase;
    private int cellsLeft;
    private readonly Aic010 aic;
    private readonly Action clockReferenceCell;
    private readonly Aic250WriteEncoder encoder;
    private bool nativeGate;
    private bool nativeStarted;
    private byte nativePair;
    private bool publishedGate;
    public event Action<bool>? WriteGateChanged;

    private void PublishWriteGate()
    {
        var gate = WriteGate;
        if (publishedGate == gate) return;
        publishedGate = gate;
        WriteGateChanged?.Invoke(gate);
    }

    internal Acb4000WriteChannel(Aic010 aic, Aic250 aic250, Action clockReferenceCell)
    {
        this.aic = aic;
        this.clockReferenceCell = clockReferenceCell;
        encoder = aic250.WriteEncoder;
    }

    public bool WriteGate => nativeGate;
    public bool Complete => phase == Acb4000WriteChannelPhase.Complete;

    /// <summary>Copie les données ; un refus ne modifie pas une émission déjà en cours.</summary>


    /// <summary>La cellule retournée est valable si WriteGate reste actif après cet appel.</summary>
    public bool ClockCell() => ClockNativeCell();

    public void Reset()
    {
        phase = Acb4000WriteChannelPhase.Idle;
        cellsLeft = 0;
        nativeGate = nativeStarted = false;
        nativePair = 0;
        PublishWriteGate();
    }

    internal void BeginSequenced()
    {
        Reset();
        phase = Acb4000WriteChannelPhase.Preamble;
        aic.Sequencer.Start(W.StartState);
    }

    private bool ClockNativeCell()
    {
        if (Complete || phase == Acb4000WriteChannelPhase.Idle) return false;
        clockReferenceCell();
        if (cellsLeft != 0)
        {
            cellsLeft = 0;
            return (nativePair & 1) != 0;
        }
        var sequencer = aic.Sequencer;
        sequencer.ClockBit(false);
        nativePair = encoder.ClockBit(sequencer.NrzOutput, aic.WriteAddressMarkOutput);
        var gate = sequencer.WriteGate;
        if (nativeGate != gate)
        {
            nativeGate = gate;
            PublishWriteGate();
        }
        nativeStarted |= nativeGate;
        if (nativeStarted && !nativeGate)
        {
            phase = Acb4000WriteChannelPhase.Complete;
            sequencer.Start(S.StopState);
            return false;
        }
        cellsLeft = 1;
        return (nativePair & (1 << Encoding.ClockCellShift)) != 0;
    }

}
