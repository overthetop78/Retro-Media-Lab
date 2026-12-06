using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Enums;
using S = RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Constants.Aic010SequencerConstants;
using W = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000WriteSequencerConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Services;

/// <summary>Segment de sortie DATA du séquenceur : préambule, marque, contenu, ECC et postambule.</summary>
/// <remarks>Le propriétaire décide quand ouvrir ce segment après lecture de l'ID ; aucune recherche
/// de secteur, impulsion INDEX, image ou commande SCSI n'est synthétisée ici.</remarks>
public sealed class Acb4000WriteChannel
{
    private Acb4000WriteChannelPhase phase;
    private readonly Aic010 aic;
    private readonly Acb4000WriteWiring output;
    private bool publishedGate;
    public event Action<bool>? WriteGateChanged;

    private void PublishWriteGate()
    {
        var gate = WriteGate;
        if (publishedGate == gate) return;
        publishedGate = gate;
        WriteGateChanged?.Invoke(gate);
    }

    internal Acb4000WriteChannel(Aic010 aic, Acb4000WriteWiring output)
    {
        this.aic = aic;
        this.output = output;
        output.WriteGateChanged += _ => PublishWriteGate();
    }

    public bool WriteGate => phase is not (Acb4000WriteChannelPhase.Idle or Acb4000WriteChannelPhase.Complete) && output.WriteGate;
    public bool Complete => phase == Acb4000WriteChannelPhase.Complete;

    public void Reset()
    {
        phase = Acb4000WriteChannelPhase.Idle;
        output.Reset();
        PublishWriteGate();
    }

    internal void BeginSequenced()
    {
        Reset();
        phase = Acb4000WriteChannelPhase.Preamble;
        aic.Sequencer.Start(W.StartState);
    }

    /// <summary>La cellule retournee est valable si WriteGate reste actif apres cet appel.</summary>
    public bool ClockCell()
    {
        if (Complete || phase == Acb4000WriteChannelPhase.Idle) return false;
        if (!output.BeginCell(out var data)) return data;
        var cell = output.ClockBit(out var started, out var gate);
        var sequencer = aic.Sequencer;
        if (started && !gate)
        {
            output.EndOutput();
            phase = Acb4000WriteChannelPhase.Complete;
            sequencer.Start(S.StopState);
            return false;
        }
        return cell;
    }

}
