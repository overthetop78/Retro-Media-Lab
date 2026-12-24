namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    private void UpdateScsp2SlotEnvelope(ref Scsp2Slot slot)
    {
        int shift = (Scsp2MaximumOctaveShift - slot.OctaveShift) >> slot.KeyRateShift;
        slot.SustainStep = slot.Sustain == 0 ? 0 : _scsp2DecayRate[(slot.Sustain << 1) + shift];
        slot.DecayStep = slot.Decay == 0 ? 0 : _scsp2DecayRate[(slot.Decay << 1) + shift];
        slot.AttackStep = slot.Attack == 0 ? 0 : _scsp2AttackRate[(slot.Attack << 1) + shift];
        slot.ReleaseStep = slot.Release == 0 ? 0 : _scsp2DecayRate[(slot.Release << 1) + shift];
        slot.EnvelopeStep = slot.Phase switch
        {
            Scsp2EnvelopePhase.Attack => slot.AttackStep,
            Scsp2EnvelopePhase.Decay => slot.DecayStep,
            Scsp2EnvelopePhase.Sustain => slot.SustainStep,
            _ => slot.ReleaseStep,
        };
    }

}
