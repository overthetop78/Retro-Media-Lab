using static RetroMediaLab.Chips.Common.Memory.MemoryAccess;

namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    private static void GenerateScsp2Pcm16Right(Scsp chip, ref Scsp2Slot slot, Span<int> left, Span<int> right)
    {
        uint address = slot.Address;
        uint step = slot.Step;
        int envelope = slot.Envelope;
        int envelopeStep = slot.EnvelopeStep;
        int i = 0;

        unchecked
        {
            for (; i < left.Length; i++)
            {
                int volume = chip._scsp2Envelope[envelope >> Scsp2FractionBits] * slot.Volume >> Scsp2VolumeBits;
                slot.LastEnvelope = volume;
                if (volume > 0)
                {
                    uint sampleIndex = address >> Scsp2FractionBits;
                    uint offset = slot.SampleBase + sampleIndex * 2;
                    int sample = offset + 1 < chip._soundRam.Length ? (short)ReadWordWordSwapped(chip._soundRam, offset) : 0;
                    sample *= volume;
                    right[i] += sample >> slot.RightShift;
                }
                address += step;
                if (address > slot.ShiftedLoopEnd)
                {
                    if (slot.LoopControl != 0 && slot.ShiftedLoopLength != 0)
                        address = slot.ShiftedLoopStart + (address - slot.ShiftedLoopStart) % slot.ShiftedLoopLength;
                    else
                    {
                        envelope = Scsp2DecayEnd;
                        goto Done;
                    }
                }

                envelope += envelopeStep;
                if (envelope >= slot.EnvelopeTarget)
                {
                    switch (slot.Phase)
                    {
                        case Scsp2EnvelopePhase.Attack:
                            envelope = Scsp2DecayStart;
                            envelopeStep = slot.EnvelopeStep = slot.DecayStep;
                            slot.EnvelopeTarget = slot.SustainTarget;
                            slot.Phase = Scsp2EnvelopePhase.Decay;
                            break;
                        case Scsp2EnvelopePhase.Decay:
                            envelope = slot.SustainTarget;
                            envelopeStep = slot.EnvelopeStep = slot.SustainStep;
                            slot.EnvelopeTarget = Scsp2DecayEnd;
                            slot.Phase = Scsp2EnvelopePhase.Sustain;
                            break;
                        default:
                            envelope = Scsp2DecayEnd;
                            slot.EnvelopeStep = 0;
                            slot.EnvelopeTarget = Scsp2DecayEnd + 1;
                            goto Done;
                    }
                }
            }
        }

    Done:
        slot.LfoCounter = unchecked(slot.LfoCounter + (uint)slot.LfoStep * (uint)i);
        slot.Address = address;
        slot.Envelope = envelope;
    }

    private static void GenerateScsp2Pcm16Left(Scsp chip, ref Scsp2Slot slot, Span<int> left, Span<int> right)
    {
        uint address = slot.Address;
        uint step = slot.Step;
        int envelope = slot.Envelope;
        int envelopeStep = slot.EnvelopeStep;
        int i = 0;

        unchecked
        {
            for (; i < left.Length; i++)
            {
                int volume = chip._scsp2Envelope[envelope >> Scsp2FractionBits] * slot.Volume >> Scsp2VolumeBits;
                slot.LastEnvelope = volume;
                if (volume > 0)
                {
                    uint sampleIndex = address >> Scsp2FractionBits;
                    uint offset = slot.SampleBase + sampleIndex * 2;
                    int sample = offset + 1 < chip._soundRam.Length ? (short)ReadWordWordSwapped(chip._soundRam, offset) : 0;
                    sample *= volume;
                    left[i] += sample >> slot.LeftShift;
                }
                address += step;
                if (address > slot.ShiftedLoopEnd)
                {
                    if (slot.LoopControl != 0 && slot.ShiftedLoopLength != 0)
                        address = slot.ShiftedLoopStart + (address - slot.ShiftedLoopStart) % slot.ShiftedLoopLength;
                    else
                    {
                        envelope = Scsp2DecayEnd;
                        goto Done;
                    }
                }

                envelope += envelopeStep;
                if (envelope >= slot.EnvelopeTarget)
                {
                    switch (slot.Phase)
                    {
                        case Scsp2EnvelopePhase.Attack:
                            envelope = Scsp2DecayStart;
                            envelopeStep = slot.EnvelopeStep = slot.DecayStep;
                            slot.EnvelopeTarget = slot.SustainTarget;
                            slot.Phase = Scsp2EnvelopePhase.Decay;
                            break;
                        case Scsp2EnvelopePhase.Decay:
                            envelope = slot.SustainTarget;
                            envelopeStep = slot.EnvelopeStep = slot.SustainStep;
                            slot.EnvelopeTarget = Scsp2DecayEnd;
                            slot.Phase = Scsp2EnvelopePhase.Sustain;
                            break;
                        default:
                            envelope = Scsp2DecayEnd;
                            slot.EnvelopeStep = 0;
                            slot.EnvelopeTarget = Scsp2DecayEnd + 1;
                            goto Done;
                    }
                }
            }
        }

    Done:
        slot.LfoCounter = unchecked(slot.LfoCounter + (uint)slot.LfoStep * (uint)i);
        slot.Address = address;
        slot.Envelope = envelope;
    }

    private static void GenerateScsp2Pcm16Stereo(Scsp chip, ref Scsp2Slot slot, Span<int> left, Span<int> right)
    {
        uint address = slot.Address;
        uint step = slot.Step;
        int envelope = slot.Envelope;
        int envelopeStep = slot.EnvelopeStep;
        int i = 0;

        unchecked
        {
            for (; i < left.Length; i++)
            {
                int volume = chip._scsp2Envelope[envelope >> Scsp2FractionBits] * slot.Volume >> Scsp2VolumeBits;
                slot.LastEnvelope = volume;
                if (volume > 0)
                {
                    uint sampleIndex = address >> Scsp2FractionBits;
                    uint offset = slot.SampleBase + sampleIndex * 2;
                    int sample = offset + 1 < chip._soundRam.Length ? (short)ReadWordWordSwapped(chip._soundRam, offset) : 0;
                    sample *= volume;
                    left[i] += sample >> slot.LeftShift;
                    right[i] += sample >> slot.RightShift;
                }
                address += step;
                if (address > slot.ShiftedLoopEnd)
                {
                    if (slot.LoopControl != 0 && slot.ShiftedLoopLength != 0)
                        address = slot.ShiftedLoopStart + (address - slot.ShiftedLoopStart) % slot.ShiftedLoopLength;
                    else
                    {
                        envelope = Scsp2DecayEnd;
                        goto Done;
                    }
                }

                envelope += envelopeStep;
                if (envelope >= slot.EnvelopeTarget)
                {
                    switch (slot.Phase)
                    {
                        case Scsp2EnvelopePhase.Attack:
                            envelope = Scsp2DecayStart;
                            envelopeStep = slot.EnvelopeStep = slot.DecayStep;
                            slot.EnvelopeTarget = slot.SustainTarget;
                            slot.Phase = Scsp2EnvelopePhase.Decay;
                            break;
                        case Scsp2EnvelopePhase.Decay:
                            envelope = slot.SustainTarget;
                            envelopeStep = slot.EnvelopeStep = slot.SustainStep;
                            slot.EnvelopeTarget = Scsp2DecayEnd;
                            slot.Phase = Scsp2EnvelopePhase.Sustain;
                            break;
                        default:
                            envelope = Scsp2DecayEnd;
                            slot.EnvelopeStep = 0;
                            slot.EnvelopeTarget = Scsp2DecayEnd + 1;
                            goto Done;
                    }
                }
            }
        }

    Done:
        slot.LfoCounter = unchecked(slot.LfoCounter + (uint)slot.LfoStep * (uint)i);
        slot.Address = address;
        slot.Envelope = envelope;
    }

    private static void GenerateScsp2AmplitudeLfoPcm16Right(Scsp chip, ref Scsp2Slot slot, Span<int> left, Span<int> right)
    {
        uint address = slot.Address;
        uint step = slot.Step;
        int envelope = slot.Envelope;
        int envelopeStep = slot.EnvelopeStep;

        unchecked
        {
            for (int i = 0; i < left.Length; i++)
            {
                int lfoPosition = (int)((slot.LfoCounter >> Scsp2FractionBits) & Scsp2TableMask);
                int volume = chip._scsp2Envelope[envelope >> Scsp2FractionBits] * slot.Volume >> Scsp2VolumeBits;
                volume -= chip._scsp2Amplitude[slot.AmplitudeWave, lfoPosition] >> slot.AmplitudeShift;
                slot.LastEnvelope = volume;
                if (volume > 0)
                {
                    uint sampleIndex = address >> Scsp2FractionBits;
                    uint offset = slot.SampleBase + sampleIndex * 2;
                    int sample = offset + 1 < chip._soundRam.Length ? (short)ReadWordWordSwapped(chip._soundRam, offset) : 0;
                    sample *= volume;
                    right[i] += sample >> slot.RightShift;
                }
                address += step;
                if (address > slot.ShiftedLoopEnd)
                {
                    if (slot.LoopControl != 0 && slot.ShiftedLoopLength != 0)
                        address = slot.ShiftedLoopStart + (address - slot.ShiftedLoopStart) % slot.ShiftedLoopLength;
                    else
                    {
                        envelope = Scsp2DecayEnd;
                        goto Done;
                    }
                }

                envelope += envelopeStep;
                if (envelope >= slot.EnvelopeTarget)
                {
                    switch (slot.Phase)
                    {
                        case Scsp2EnvelopePhase.Attack:
                            envelope = Scsp2DecayStart;
                            envelopeStep = slot.EnvelopeStep = slot.DecayStep;
                            slot.EnvelopeTarget = slot.SustainTarget;
                            slot.Phase = Scsp2EnvelopePhase.Decay;
                            break;
                        case Scsp2EnvelopePhase.Decay:
                            envelope = slot.SustainTarget;
                            envelopeStep = slot.EnvelopeStep = slot.SustainStep;
                            slot.EnvelopeTarget = Scsp2DecayEnd;
                            slot.Phase = Scsp2EnvelopePhase.Sustain;
                            break;
                        default:
                            envelope = Scsp2DecayEnd;
                            slot.EnvelopeStep = 0;
                            slot.EnvelopeTarget = Scsp2DecayEnd + 1;
                            goto Done;
                    }
                }
                slot.LfoCounter += (uint)slot.LfoStep;
            }
        }

    Done:
        slot.Address = address;
        slot.Envelope = envelope;
    }

    private static void GenerateScsp2AmplitudeLfoPcm16Left(Scsp chip, ref Scsp2Slot slot, Span<int> left, Span<int> right)
    {
        uint address = slot.Address;
        uint step = slot.Step;
        int envelope = slot.Envelope;
        int envelopeStep = slot.EnvelopeStep;

        unchecked
        {
            for (int i = 0; i < left.Length; i++)
            {
                int lfoPosition = (int)((slot.LfoCounter >> Scsp2FractionBits) & Scsp2TableMask);
                int volume = chip._scsp2Envelope[envelope >> Scsp2FractionBits] * slot.Volume >> Scsp2VolumeBits;
                volume -= chip._scsp2Amplitude[slot.AmplitudeWave, lfoPosition] >> slot.AmplitudeShift;
                slot.LastEnvelope = volume;
                if (volume > 0)
                {
                    uint sampleIndex = address >> Scsp2FractionBits;
                    uint offset = slot.SampleBase + sampleIndex * 2;
                    int sample = offset + 1 < chip._soundRam.Length ? (short)ReadWordWordSwapped(chip._soundRam, offset) : 0;
                    sample *= volume;
                    left[i] += sample >> slot.LeftShift;
                }
                address += step;
                if (address > slot.ShiftedLoopEnd)
                {
                    if (slot.LoopControl != 0 && slot.ShiftedLoopLength != 0)
                        address = slot.ShiftedLoopStart + (address - slot.ShiftedLoopStart) % slot.ShiftedLoopLength;
                    else
                    {
                        envelope = Scsp2DecayEnd;
                        goto Done;
                    }
                }

                envelope += envelopeStep;
                if (envelope >= slot.EnvelopeTarget)
                {
                    switch (slot.Phase)
                    {
                        case Scsp2EnvelopePhase.Attack:
                            envelope = Scsp2DecayStart;
                            envelopeStep = slot.EnvelopeStep = slot.DecayStep;
                            slot.EnvelopeTarget = slot.SustainTarget;
                            slot.Phase = Scsp2EnvelopePhase.Decay;
                            break;
                        case Scsp2EnvelopePhase.Decay:
                            envelope = slot.SustainTarget;
                            envelopeStep = slot.EnvelopeStep = slot.SustainStep;
                            slot.EnvelopeTarget = Scsp2DecayEnd;
                            slot.Phase = Scsp2EnvelopePhase.Sustain;
                            break;
                        default:
                            envelope = Scsp2DecayEnd;
                            slot.EnvelopeStep = 0;
                            slot.EnvelopeTarget = Scsp2DecayEnd + 1;
                            goto Done;
                    }
                }
                slot.LfoCounter += (uint)slot.LfoStep;
            }
        }

    Done:
        slot.Address = address;
        slot.Envelope = envelope;
    }

    private static void GenerateScsp2AmplitudeLfoPcm16Stereo(Scsp chip, ref Scsp2Slot slot, Span<int> left, Span<int> right)
    {
        uint address = slot.Address;
        uint step = slot.Step;
        int envelope = slot.Envelope;
        int envelopeStep = slot.EnvelopeStep;

        unchecked
        {
            for (int i = 0; i < left.Length; i++)
            {
                int lfoPosition = (int)((slot.LfoCounter >> Scsp2FractionBits) & Scsp2TableMask);
                int volume = chip._scsp2Envelope[envelope >> Scsp2FractionBits] * slot.Volume >> Scsp2VolumeBits;
                volume -= chip._scsp2Amplitude[slot.AmplitudeWave, lfoPosition] >> slot.AmplitudeShift;
                slot.LastEnvelope = volume;
                if (volume > 0)
                {
                    uint sampleIndex = address >> Scsp2FractionBits;
                    uint offset = slot.SampleBase + sampleIndex * 2;
                    int sample = offset + 1 < chip._soundRam.Length ? (short)ReadWordWordSwapped(chip._soundRam, offset) : 0;
                    sample *= volume;
                    left[i] += sample >> slot.LeftShift;
                    right[i] += sample >> slot.RightShift;
                }
                address += step;
                if (address > slot.ShiftedLoopEnd)
                {
                    if (slot.LoopControl != 0 && slot.ShiftedLoopLength != 0)
                        address = slot.ShiftedLoopStart + (address - slot.ShiftedLoopStart) % slot.ShiftedLoopLength;
                    else
                    {
                        envelope = Scsp2DecayEnd;
                        goto Done;
                    }
                }

                envelope += envelopeStep;
                if (envelope >= slot.EnvelopeTarget)
                {
                    switch (slot.Phase)
                    {
                        case Scsp2EnvelopePhase.Attack:
                            envelope = Scsp2DecayStart;
                            envelopeStep = slot.EnvelopeStep = slot.DecayStep;
                            slot.EnvelopeTarget = slot.SustainTarget;
                            slot.Phase = Scsp2EnvelopePhase.Decay;
                            break;
                        case Scsp2EnvelopePhase.Decay:
                            envelope = slot.SustainTarget;
                            envelopeStep = slot.EnvelopeStep = slot.SustainStep;
                            slot.EnvelopeTarget = Scsp2DecayEnd;
                            slot.Phase = Scsp2EnvelopePhase.Sustain;
                            break;
                        default:
                            envelope = Scsp2DecayEnd;
                            slot.EnvelopeStep = 0;
                            slot.EnvelopeTarget = Scsp2DecayEnd + 1;
                            goto Done;
                    }
                }
                slot.LfoCounter += (uint)slot.LfoStep;
            }
        }

    Done:
        slot.Address = address;
        slot.Envelope = envelope;
    }

    private static void GenerateScsp2FrequencyLfoPcm16Right(Scsp chip, ref Scsp2Slot slot, Span<int> left, Span<int> right)
    {
        uint address = slot.Address;
        uint step = slot.Step;
        int envelope = slot.Envelope;
        int envelopeStep = slot.EnvelopeStep;

        unchecked
        {
            for (int i = 0; i < left.Length; i++)
            {
                int lfoPosition = (int)((slot.LfoCounter >> Scsp2FractionBits) & Scsp2TableMask);
                int volume = chip._scsp2Envelope[envelope >> Scsp2FractionBits] * slot.Volume >> Scsp2VolumeBits;
                slot.LastEnvelope = volume;
                if (volume > 0)
                {
                    uint sampleIndex = address >> Scsp2FractionBits;
                    uint offset = slot.SampleBase + sampleIndex * 2;
                    int sample = offset + 1 < chip._soundRam.Length ? (short)ReadWordWordSwapped(chip._soundRam, offset) : 0;
                    sample *= volume;
                    right[i] += sample >> slot.RightShift;
                }
                address += (uint)((chip._scsp2Frequency[slot.FrequencyWave, lfoPosition] << slot.FrequencyShift) >> slot.OctaveShift);
                address += step;
                if (address > slot.ShiftedLoopEnd)
                {
                    if (slot.LoopControl != 0 && slot.ShiftedLoopLength != 0)
                        address = slot.ShiftedLoopStart + (address - slot.ShiftedLoopStart) % slot.ShiftedLoopLength;
                    else
                    {
                        envelope = Scsp2DecayEnd;
                        goto Done;
                    }
                }

                envelope += envelopeStep;
                if (envelope >= slot.EnvelopeTarget)
                {
                    switch (slot.Phase)
                    {
                        case Scsp2EnvelopePhase.Attack:
                            envelope = Scsp2DecayStart;
                            envelopeStep = slot.EnvelopeStep = slot.DecayStep;
                            slot.EnvelopeTarget = slot.SustainTarget;
                            slot.Phase = Scsp2EnvelopePhase.Decay;
                            break;
                        case Scsp2EnvelopePhase.Decay:
                            envelope = slot.SustainTarget;
                            envelopeStep = slot.EnvelopeStep = slot.SustainStep;
                            slot.EnvelopeTarget = Scsp2DecayEnd;
                            slot.Phase = Scsp2EnvelopePhase.Sustain;
                            break;
                        default:
                            envelope = Scsp2DecayEnd;
                            slot.EnvelopeStep = 0;
                            slot.EnvelopeTarget = Scsp2DecayEnd + 1;
                            goto Done;
                    }
                }
                slot.LfoCounter += (uint)slot.LfoStep;
            }
        }

    Done:
        slot.Address = address;
        slot.Envelope = envelope;
    }

    private static void GenerateScsp2FrequencyLfoPcm16Left(Scsp chip, ref Scsp2Slot slot, Span<int> left, Span<int> right)
    {
        uint address = slot.Address;
        uint step = slot.Step;
        int envelope = slot.Envelope;
        int envelopeStep = slot.EnvelopeStep;

        unchecked
        {
            for (int i = 0; i < left.Length; i++)
            {
                int lfoPosition = (int)((slot.LfoCounter >> Scsp2FractionBits) & Scsp2TableMask);
                int volume = chip._scsp2Envelope[envelope >> Scsp2FractionBits] * slot.Volume >> Scsp2VolumeBits;
                slot.LastEnvelope = volume;
                if (volume > 0)
                {
                    uint sampleIndex = address >> Scsp2FractionBits;
                    uint offset = slot.SampleBase + sampleIndex * 2;
                    int sample = offset + 1 < chip._soundRam.Length ? (short)ReadWordWordSwapped(chip._soundRam, offset) : 0;
                    sample *= volume;
                    left[i] += sample >> slot.LeftShift;
                }
                address += (uint)((chip._scsp2Frequency[slot.FrequencyWave, lfoPosition] << slot.FrequencyShift) >> slot.OctaveShift);
                address += step;
                if (address > slot.ShiftedLoopEnd)
                {
                    if (slot.LoopControl != 0 && slot.ShiftedLoopLength != 0)
                        address = slot.ShiftedLoopStart + (address - slot.ShiftedLoopStart) % slot.ShiftedLoopLength;
                    else
                    {
                        envelope = Scsp2DecayEnd;
                        goto Done;
                    }
                }

                envelope += envelopeStep;
                if (envelope >= slot.EnvelopeTarget)
                {
                    switch (slot.Phase)
                    {
                        case Scsp2EnvelopePhase.Attack:
                            envelope = Scsp2DecayStart;
                            envelopeStep = slot.EnvelopeStep = slot.DecayStep;
                            slot.EnvelopeTarget = slot.SustainTarget;
                            slot.Phase = Scsp2EnvelopePhase.Decay;
                            break;
                        case Scsp2EnvelopePhase.Decay:
                            envelope = slot.SustainTarget;
                            envelopeStep = slot.EnvelopeStep = slot.SustainStep;
                            slot.EnvelopeTarget = Scsp2DecayEnd;
                            slot.Phase = Scsp2EnvelopePhase.Sustain;
                            break;
                        default:
                            envelope = Scsp2DecayEnd;
                            slot.EnvelopeStep = 0;
                            slot.EnvelopeTarget = Scsp2DecayEnd + 1;
                            goto Done;
                    }
                }
                slot.LfoCounter += (uint)slot.LfoStep;
            }
        }

    Done:
        slot.Address = address;
        slot.Envelope = envelope;
    }

    private static void GenerateScsp2FrequencyLfoPcm16Stereo(Scsp chip, ref Scsp2Slot slot, Span<int> left, Span<int> right)
    {
        uint address = slot.Address;
        uint step = slot.Step;
        int envelope = slot.Envelope;
        int envelopeStep = slot.EnvelopeStep;

        unchecked
        {
            for (int i = 0; i < left.Length; i++)
            {
                int lfoPosition = (int)((slot.LfoCounter >> Scsp2FractionBits) & Scsp2TableMask);
                int volume = chip._scsp2Envelope[envelope >> Scsp2FractionBits] * slot.Volume >> Scsp2VolumeBits;
                slot.LastEnvelope = volume;
                if (volume > 0)
                {
                    uint sampleIndex = address >> Scsp2FractionBits;
                    uint offset = slot.SampleBase + sampleIndex * 2;
                    int sample = offset + 1 < chip._soundRam.Length ? (short)ReadWordWordSwapped(chip._soundRam, offset) : 0;
                    sample *= volume;
                    left[i] += sample >> slot.LeftShift;
                    right[i] += sample >> slot.RightShift;
                }
                address += (uint)((chip._scsp2Frequency[slot.FrequencyWave, lfoPosition] << slot.FrequencyShift) >> slot.OctaveShift);
                address += step;
                if (address > slot.ShiftedLoopEnd)
                {
                    if (slot.LoopControl != 0 && slot.ShiftedLoopLength != 0)
                        address = slot.ShiftedLoopStart + (address - slot.ShiftedLoopStart) % slot.ShiftedLoopLength;
                    else
                    {
                        envelope = Scsp2DecayEnd;
                        goto Done;
                    }
                }

                envelope += envelopeStep;
                if (envelope >= slot.EnvelopeTarget)
                {
                    switch (slot.Phase)
                    {
                        case Scsp2EnvelopePhase.Attack:
                            envelope = Scsp2DecayStart;
                            envelopeStep = slot.EnvelopeStep = slot.DecayStep;
                            slot.EnvelopeTarget = slot.SustainTarget;
                            slot.Phase = Scsp2EnvelopePhase.Decay;
                            break;
                        case Scsp2EnvelopePhase.Decay:
                            envelope = slot.SustainTarget;
                            envelopeStep = slot.EnvelopeStep = slot.SustainStep;
                            slot.EnvelopeTarget = Scsp2DecayEnd;
                            slot.Phase = Scsp2EnvelopePhase.Sustain;
                            break;
                        default:
                            envelope = Scsp2DecayEnd;
                            slot.EnvelopeStep = 0;
                            slot.EnvelopeTarget = Scsp2DecayEnd + 1;
                            goto Done;
                    }
                }
                slot.LfoCounter += (uint)slot.LfoStep;
            }
        }

    Done:
        slot.Address = address;
        slot.Envelope = envelope;
    }

    private static void GenerateScsp2FrequencyAmplitudeLfoPcm16Right(Scsp chip, ref Scsp2Slot slot, Span<int> left, Span<int> right)
    {
        uint address = slot.Address;
        uint step = slot.Step;
        int envelope = slot.Envelope;
        int envelopeStep = slot.EnvelopeStep;

        unchecked
        {
            for (int i = 0; i < left.Length; i++)
            {
                int lfoPosition = (int)((slot.LfoCounter >> Scsp2FractionBits) & Scsp2TableMask);
                int volume = chip._scsp2Envelope[envelope >> Scsp2FractionBits] * slot.Volume >> Scsp2VolumeBits;
                volume -= chip._scsp2Amplitude[slot.AmplitudeWave, lfoPosition] >> slot.AmplitudeShift;
                slot.LastEnvelope = volume;
                if (volume > 0)
                {
                    uint sampleIndex = address >> Scsp2FractionBits;
                    uint offset = slot.SampleBase + sampleIndex * 2;
                    int sample = offset + 1 < chip._soundRam.Length ? (short)ReadWordWordSwapped(chip._soundRam, offset) : 0;
                    sample *= volume;
                    right[i] += sample >> slot.RightShift;
                }
                address += (uint)((chip._scsp2Frequency[slot.FrequencyWave, lfoPosition] << slot.FrequencyShift) >> slot.OctaveShift);
                address += step;
                if (address > slot.ShiftedLoopEnd)
                {
                    if (slot.LoopControl != 0 && slot.ShiftedLoopLength != 0)
                        address = slot.ShiftedLoopStart + (address - slot.ShiftedLoopStart) % slot.ShiftedLoopLength;
                    else
                    {
                        envelope = Scsp2DecayEnd;
                        goto Done;
                    }
                }

                envelope += envelopeStep;
                if (envelope >= slot.EnvelopeTarget)
                {
                    switch (slot.Phase)
                    {
                        case Scsp2EnvelopePhase.Attack:
                            envelope = Scsp2DecayStart;
                            envelopeStep = slot.EnvelopeStep = slot.DecayStep;
                            slot.EnvelopeTarget = slot.SustainTarget;
                            slot.Phase = Scsp2EnvelopePhase.Decay;
                            break;
                        case Scsp2EnvelopePhase.Decay:
                            envelope = slot.SustainTarget;
                            envelopeStep = slot.EnvelopeStep = slot.SustainStep;
                            slot.EnvelopeTarget = Scsp2DecayEnd;
                            slot.Phase = Scsp2EnvelopePhase.Sustain;
                            break;
                        default:
                            envelope = Scsp2DecayEnd;
                            slot.EnvelopeStep = 0;
                            slot.EnvelopeTarget = Scsp2DecayEnd + 1;
                            goto Done;
                    }
                }
                slot.LfoCounter += (uint)slot.LfoStep;
            }
        }

    Done:
        slot.Address = address;
        slot.Envelope = envelope;
    }

    private static void GenerateScsp2FrequencyAmplitudeLfoPcm16Left(Scsp chip, ref Scsp2Slot slot, Span<int> left, Span<int> right)
    {
        uint address = slot.Address;
        uint step = slot.Step;
        int envelope = slot.Envelope;
        int envelopeStep = slot.EnvelopeStep;

        unchecked
        {
            for (int i = 0; i < left.Length; i++)
            {
                int lfoPosition = (int)((slot.LfoCounter >> Scsp2FractionBits) & Scsp2TableMask);
                int volume = chip._scsp2Envelope[envelope >> Scsp2FractionBits] * slot.Volume >> Scsp2VolumeBits;
                volume -= chip._scsp2Amplitude[slot.AmplitudeWave, lfoPosition] >> slot.AmplitudeShift;
                slot.LastEnvelope = volume;
                if (volume > 0)
                {
                    uint sampleIndex = address >> Scsp2FractionBits;
                    uint offset = slot.SampleBase + sampleIndex * 2;
                    int sample = offset + 1 < chip._soundRam.Length ? (short)ReadWordWordSwapped(chip._soundRam, offset) : 0;
                    sample *= volume;
                    left[i] += sample >> slot.LeftShift;
                }
                address += (uint)((chip._scsp2Frequency[slot.FrequencyWave, lfoPosition] << slot.FrequencyShift) >> slot.OctaveShift);
                address += step;
                if (address > slot.ShiftedLoopEnd)
                {
                    if (slot.LoopControl != 0 && slot.ShiftedLoopLength != 0)
                        address = slot.ShiftedLoopStart + (address - slot.ShiftedLoopStart) % slot.ShiftedLoopLength;
                    else
                    {
                        envelope = Scsp2DecayEnd;
                        goto Done;
                    }
                }

                envelope += envelopeStep;
                if (envelope >= slot.EnvelopeTarget)
                {
                    switch (slot.Phase)
                    {
                        case Scsp2EnvelopePhase.Attack:
                            envelope = Scsp2DecayStart;
                            envelopeStep = slot.EnvelopeStep = slot.DecayStep;
                            slot.EnvelopeTarget = slot.SustainTarget;
                            slot.Phase = Scsp2EnvelopePhase.Decay;
                            break;
                        case Scsp2EnvelopePhase.Decay:
                            envelope = slot.SustainTarget;
                            envelopeStep = slot.EnvelopeStep = slot.SustainStep;
                            slot.EnvelopeTarget = Scsp2DecayEnd;
                            slot.Phase = Scsp2EnvelopePhase.Sustain;
                            break;
                        default:
                            envelope = Scsp2DecayEnd;
                            slot.EnvelopeStep = 0;
                            slot.EnvelopeTarget = Scsp2DecayEnd + 1;
                            goto Done;
                    }
                }
                slot.LfoCounter += (uint)slot.LfoStep;
            }
        }

    Done:
        slot.Address = address;
        slot.Envelope = envelope;
    }

    private static void GenerateScsp2FrequencyAmplitudeLfoPcm16Stereo(Scsp chip, ref Scsp2Slot slot, Span<int> left, Span<int> right)
    {
        uint address = slot.Address;
        uint step = slot.Step;
        int envelope = slot.Envelope;
        int envelopeStep = slot.EnvelopeStep;

        unchecked
        {
            for (int i = 0; i < left.Length; i++)
            {
                int lfoPosition = (int)((slot.LfoCounter >> Scsp2FractionBits) & Scsp2TableMask);
                int volume = chip._scsp2Envelope[envelope >> Scsp2FractionBits] * slot.Volume >> Scsp2VolumeBits;
                volume -= chip._scsp2Amplitude[slot.AmplitudeWave, lfoPosition] >> slot.AmplitudeShift;
                slot.LastEnvelope = volume;
                if (volume > 0)
                {
                    uint sampleIndex = address >> Scsp2FractionBits;
                    uint offset = slot.SampleBase + sampleIndex * 2;
                    int sample = offset + 1 < chip._soundRam.Length ? (short)ReadWordWordSwapped(chip._soundRam, offset) : 0;
                    sample *= volume;
                    left[i] += sample >> slot.LeftShift;
                    right[i] += sample >> slot.RightShift;
                }
                address += (uint)((chip._scsp2Frequency[slot.FrequencyWave, lfoPosition] << slot.FrequencyShift) >> slot.OctaveShift);
                address += step;
                if (address > slot.ShiftedLoopEnd)
                {
                    if (slot.LoopControl != 0 && slot.ShiftedLoopLength != 0)
                        address = slot.ShiftedLoopStart + (address - slot.ShiftedLoopStart) % slot.ShiftedLoopLength;
                    else
                    {
                        envelope = Scsp2DecayEnd;
                        goto Done;
                    }
                }

                envelope += envelopeStep;
                if (envelope >= slot.EnvelopeTarget)
                {
                    switch (slot.Phase)
                    {
                        case Scsp2EnvelopePhase.Attack:
                            envelope = Scsp2DecayStart;
                            envelopeStep = slot.EnvelopeStep = slot.DecayStep;
                            slot.EnvelopeTarget = slot.SustainTarget;
                            slot.Phase = Scsp2EnvelopePhase.Decay;
                            break;
                        case Scsp2EnvelopePhase.Decay:
                            envelope = slot.SustainTarget;
                            envelopeStep = slot.EnvelopeStep = slot.SustainStep;
                            slot.EnvelopeTarget = Scsp2DecayEnd;
                            slot.Phase = Scsp2EnvelopePhase.Sustain;
                            break;
                        default:
                            envelope = Scsp2DecayEnd;
                            slot.EnvelopeStep = 0;
                            slot.EnvelopeTarget = Scsp2DecayEnd + 1;
                            goto Done;
                    }
                }
                slot.LfoCounter += (uint)slot.LfoStep;
            }
        }

    Done:
        slot.Address = address;
        slot.Envelope = envelope;
    }
}
