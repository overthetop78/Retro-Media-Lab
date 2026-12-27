using Aic010ClockConstants = RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Modules.Clocks.Constants.Aic010ClockConstants;

namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Modules.Clocks.Services;

/// <summary>Horloges divisées et demande périphérique ; le propriétaire fournit les demi-cycles sources.</summary>
/// <remarks>Les périodes sont celles des sources fournies, jamais des temps d'attente hôte.
/// Les sorties non définies sont distinctes d'un niveau logique bas.</remarks>
internal sealed partial class Aic010Clocks
{
    /// <summary>Front descendant CLKA utile au tampon demandeur ; les phases avancent aussi sans demande.</summary>
    public event Action? BufferClockFell;
    /// <summary>La demande CLKB est engagée ou complètement relâchée.</summary>
    public event Action<bool>? TransferPendingChanged;
    public bool OutputsEnabled => (Control & Aic010ClockConstants.ClocksHighImpedance) == 0;
    public bool SourceIsDefined => ReferenceSelected || SystemSelection != Aic010ClockConstants.UnstableNonTransferClock;
    public bool? ClockA => outputsDriven ? Phase < Divider : null;
    /// <summary>CLKB est actif à zéro ; son impulsion encadre le front descendant CLKA.</summary>
    public bool? ClockB => outputsDriven ? !requestActive : null;
    public bool TransferPending => pending || requestActive;
    private int SystemSelection => (Control >> Aic010ClockConstants.NonTransferClockShift) & Aic010ClockConstants.NonTransferClockMask;
    private int Divider => selectedDivider;
    private int Phase => ReferenceSelected ? referencePhase : systemPhase;
    public void SetBufferClockRequired(bool required, bool peripheralStrobe)
    {
        bufferClockRequired = required;
        peripheralStrobeRequired = peripheralStrobe;
    }

    public void WriteControl(byte value)
    {
        Control = value;
        systemDivider = SystemSelection switch
        {
            Aic010ClockConstants.SystemQuarterSelection => Aic010ClockConstants.SystemQuarterDivider,
            Aic010ClockConstants.SystemHalfSelection => Aic010ClockConstants.SystemHalfDivider,
            _ => Aic010ClockConstants.SystemDirectDivider
        };
        referenceDivider = Aic010ClockConstants.BitsPerByte / ((Control & Aic010ClockConstants.FourTransferClocks) == 0
            ? Aic010ClockConstants.TwoCyclesPerByte : Aic010ClockConstants.FourCyclesPerByte);
        selectedDivider = ReferenceSelected ? referenceDivider : systemDivider;
        systemPhase &= systemDivider * Aic010ClockConstants.EdgesPerCycle - 1;
        referencePhase &= referenceDivider * Aic010ClockConstants.EdgesPerCycle - 1;
        outputsDriven = OutputsEnabled && SourceIsDefined;
    }

    /// <summary>Le mux de source est indépendant des horloges fournies aux deux entrées.</summary>
    public void SelectReference(bool selected)
    {
        if (ReferenceSelected == selected) return;
        var wasPending = TransferPending;
        ReferenceSelected = selected;
        selectedDivider = selected ? referenceDivider : systemDivider;
        outputsDriven = OutputsEnabled && SourceIsDefined;
        requestActive = false;
        if (wasPending && !TransferPending) TransferPendingChanged?.Invoke(false);
    }

    public bool TryRequestTransfer()
    {
        if (TransferPending) return false;
        pending = true;
        TransferPendingChanged?.Invoke(true);
        return true;
    }

    public void AdvanceSystemHalfCycles(long count) => Advance(ref systemPhase, systemDivider, reference: false, count);
    public void AdvanceReferenceHalfCycles(long count) => Advance(ref referencePhase, referenceDivider, reference: true, count);

    private void Advance(ref int phase, int divider, bool reference, long count)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        var period = divider * Aic010ClockConstants.EdgesPerCycle;
        var mask = period - 1;
        // Only useful edges are visited. RAM completion callbacks may change the requests
        // before the next edge in the same span; idle phases still advance arithmetically.
        while (reference == ReferenceSelected && count > 0)
        {
            if (outputsDriven && peripheralStrobeRequired && !TransferPending) TryRequestTransfer();
            var falling = bufferClockRequired && outputsDriven;
            if (!TransferPending && !falling) break;
            var distance = int.MaxValue;
            var pulseEdge = false;
            var fallingEdge = false;
            if (TransferPending)
            {
                var target = requestActive ? (divider + Aic010ClockConstants.HoldHalfCycles) & mask : divider - Aic010ClockConstants.SetupHalfCycles;
                distance = (target - phase) & mask;
                if (requestActive && distance == 0) distance = period;
                pulseEdge = true;
            }
            if (falling)
            {
                var nextFall = phase < divider ? divider - phase : period + divider - phase;
                if (nextFall <= distance)
                {
                    if (nextFall < distance) pulseEdge = false;
                    distance = nextFall;
                    fallingEdge = true;
                }
            }
            if (distance > count) break;
            phase = (phase + distance) & mask;
            count -= distance;
            if (pulseEdge && requestActive)
            {
                requestActive = false;
                TransferPendingChanged?.Invoke(false);
            }
            else if (pulseEdge) { pending = false; requestActive = true; }
            if (fallingEdge && bufferClockRequired && outputsDriven) BufferClockFell?.Invoke();
            divider = reference ? referenceDivider : systemDivider;
            period = divider * Aic010ClockConstants.EdgesPerCycle;
            mask = period - 1;
        }
        phase = (int)(((long)phase + count) & mask);
    }

    /// <summary>Réalignement du bit ring ; le contrôle 7Fh est conservé.</summary>
    public void ResetPhase()
    {
        var wasPending = TransferPending;
        systemPhase = referencePhase = 0;
        pending = requestActive = false;
        if (wasPending) TransferPendingChanged?.Invoke(false);
    }
}
