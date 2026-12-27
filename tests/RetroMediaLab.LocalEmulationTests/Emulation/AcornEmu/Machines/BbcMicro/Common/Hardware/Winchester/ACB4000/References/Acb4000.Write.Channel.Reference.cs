using RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Constants;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Services;
using Constants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Enums;
using C = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000FormatChannelConstants;
using F = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000FieldConstants;
using M = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000MfmConstants;
using P = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000ParameterConstants;
using S = RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Modules.Sequencer.Constants.Aic010SequencerConstants;
using W = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000WriteSequencerConstants;
using Encoding = RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Modules.Write.Constants.Aic250WriteEncoderConstants;

namespace RetroMediaLab.Tests.Emulation.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.References;

/// <summary>Segment de sortie DATA du séquenceur : préambule, marque, contenu, ECC et postambule.</summary>
/// <remarks>Le propriétaire décide quand ouvrir ce segment après lecture de l'ID ; aucune recherche
/// de secteur, impulsion INDEX, image ou commande SCSI n'est synthétisée ici.</remarks>
public sealed class Acb4000WriteChannelReference
{
    private readonly byte[] record = new byte[P.MaximumBlockSize + F.DataOverhead];
    private Acb4000WriteChannelPhase phase;
    private int recordLength;
    private int position;
    private int cellsLeft;
    private ushort word;
    private bool previousData;
    private bool publishedGate;
    public event Action<bool>? WriteGateChanged;

    private void PublishWriteGate()
    {
        var gate = WriteGate;
        if (publishedGate == gate) return;
        publishedGate = gate;
        WriteGateChanged?.Invoke(gate);
    }

    public Acb4000WriteChannelReference() { }


    public bool WriteGate => phase is >= Acb4000WriteChannelPhase.Preamble and <= Acb4000WriteChannelPhase.Postamble;
    public bool Complete => phase == Acb4000WriteChannelPhase.Complete;

    /// <summary>Copie les données ; un refus ne modifie pas une émission déjà en cours.</summary>
    public void Begin(ReadOnlySpan<byte> payload, uint polynomial = Constants.Acb4000ErrorCheckConstants.Polynomial)
    {
        if (payload.Length is not (P.MinimumBlockSize or P.MediumBlockSize or P.MaximumBlockSize))
            throw new ArgumentOutOfRangeException(nameof(payload));
        if (WriteGate) throw new InvalidOperationException();
        recordLength = payload.Length + F.DataOverhead;
        Acb4000FieldCodec.WriteData(record.AsSpan(0, recordLength), payload, polynomial);
        position = cellsLeft = 0;
        word = 0;
        previousData = false;
        phase = Acb4000WriteChannelPhase.Preamble;
        PublishWriteGate();
    }

    /// <summary>La cellule retournée est valable si WriteGate reste actif après cet appel.</summary>
    public bool ClockCell()
    {
        if (!WriteGate) return false;
        if (cellsLeft == 0)
        {
            if (position == PhaseLength)
            {
                position = 0;
                phase = phase switch
                {
                    Acb4000WriteChannelPhase.Preamble => Acb4000WriteChannelPhase.Data,
                    Acb4000WriteChannelPhase.Data => Acb4000WriteChannelPhase.Postamble,
                    _ => Acb4000WriteChannelPhase.Complete
                };
                if (!WriteGate) { PublishWriteGate(); return false; }
            }
            if (phase == Acb4000WriteChannelPhase.Data && position == 0)
            {
                word = Aic250MfmConstants.MissingClockA1;
                previousData = (F.SyncByte & 1) != 0;
            }
            else word = Acb4000MfmEncoding.Encode(
                phase == Acb4000WriteChannelPhase.Data ? record[position] : C.PreambleByte, ref previousData);
            position++;
            cellsLeft = Aic250MfmConstants.CellsPerByte;
        }
        return (word & (1 << --cellsLeft)) != 0;
    }

    public void Reset()
    {
        phase = Acb4000WriteChannelPhase.Idle;
        recordLength = position = cellsLeft = 0;
        word = 0;
        previousData = false;
        PublishWriteGate();
    }





    private int PhaseLength => phase switch
    {
        Acb4000WriteChannelPhase.Preamble => C.DataPreambleLength,
        Acb4000WriteChannelPhase.Data => recordLength,
        Acb4000WriteChannelPhase.Postamble => C.PostDataLength,
        _ => 0
    };
}
