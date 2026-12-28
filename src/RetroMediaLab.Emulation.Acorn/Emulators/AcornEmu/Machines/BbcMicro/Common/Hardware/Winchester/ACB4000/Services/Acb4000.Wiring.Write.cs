
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Services;

/// <summary>Raccordement physique unique NRZ/WAM et sortie MFM, emprunte par WRITE et FORMAT.</summary>
internal sealed partial class Acb4000WriteWiring
{
    private readonly Aic010 aic;
    private readonly Aic250 aic250;
    private readonly Action clockReferenceCell;
    private bool dataCellPending;
    private byte pair;

    private bool writeGate;
    private bool started;
    public bool WriteGate => writeGate;
    public bool Started => started;
    public event Action<bool>? WriteGateChanged;

    public Acb4000WriteWiring(Aic010 aic, Aic250 aic250, Action clockReferenceCell)
    {
        this.aic = aic;
        this.aic250 = aic250;
        this.clockReferenceCell = clockReferenceCell;
    }

    // The reference edge precedes the caller's INDEX/firmware decisions in both channels.
    public bool BeginCell(out bool data)
    {
        clockReferenceCell();
        data = (pair & 1) != 0;
        if (!dataCellPending) return true;
        dataCellPending = false;
        return false;
    }

    public bool ClockBit(out bool hasStarted, out bool gateActive)
    {
        var controller = aic;
        controller.SequencerClockBit(false);
        pair = aic250.ClockWriteBit(controller.SequencerNrzOutput, aic.WriteAddressMarkOutput);
        var gate = controller.SequencerWriteGate;
        if (writeGate != gate) SetWriteGate(gate);
        started |= writeGate;
        dataCellPending = true;
        hasStarted = started;
        gateActive = writeGate;
        return (pair & (1 << Aic250MfmFormat.ClockCellShift)) != 0;
    }

    // FORMAT can close WG on an immediate INDEX branch between CLOCK and DATA.
    public void CloseInactiveGate()
    {
        if (writeGate && !aic.SequencerWriteGate) SetWriteGate(false);
    }

    private void SetWriteGate(bool active)
    {
        if (writeGate == active) return;
        writeGate = active;
        WriteGateChanged?.Invoke(active);
    }

    public void EndOutput() => dataCellPending = false;

    /// <summary>Etat du raccordement uniquement : aucune remise a zero de l’encodeur AIC250.</summary>
    public void Reset()
    {
        dataCellPending = started = false;
        pair = 0;
        SetWriteGate(false);
    }
}
