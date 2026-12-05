// Copyright 2004 Stephane Dallongeville
// Copyright 2004-2007 Theo Berkau
// Copyright 2006 Guillaume Duhamel
// Copyright 2010 Andrew Church
// Translated from Yabause scsp2.c.
// SPDX-License-Identifier: GPL-2.0-or-later

using System.Runtime.ExceptionServices;
using static RetroMediaLab.Chips.Controllers.Sega.SaturnMemoryAccess;

namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    // The 25 DEFINE_AUDIOGEN instantiations from scsp2.c.
    private static void GenerateNull(Scsp chip, ref Scsp2Slot slot, Span<int> left, Span<int> right)
    {
        uint address = slot.Address;
        uint step = slot.Step;
        int envelope = slot.Envelope;
        int envelopeStep = slot.EnvelopeStep;

        unchecked
        {
            for (int i = 0; i < left.Length; i++)
            {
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
        slot.Address = address;
        slot.Envelope = envelope;
    }

    private static void GeneratefaslR(Scsp chip, ref Scsp2Slot slot, Span<int> left, Span<int> right)
    {
        uint address = slot.Address;
        uint step = slot.Step;
        int envelope = slot.Envelope;
        int envelopeStep = slot.EnvelopeStep;

        unchecked
        {
            for (int i = 0; i < left.Length; i++)
            {
                int volume = chip._scsp2Envelope[envelope >> Scsp2FractionBits] * slot.Volume >> 10;
                slot.LastEnvelope = volume;
                if (volume > 0)
                {
                    uint sampleIndex = address >> Scsp2FractionBits;
                    uint offset = slot.SampleBase + sampleIndex;
                    int sample = offset < chip._soundRam.Length ? (sbyte)T2ReadByte(chip._soundRam, offset) << 8 : 0;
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
        slot.Address = address;
        slot.Envelope = envelope;
    }

    private static void GeneratefasLr(Scsp chip, ref Scsp2Slot slot, Span<int> left, Span<int> right)
    {
        uint address = slot.Address;
        uint step = slot.Step;
        int envelope = slot.Envelope;
        int envelopeStep = slot.EnvelopeStep;

        unchecked
        {
            for (int i = 0; i < left.Length; i++)
            {
                int volume = chip._scsp2Envelope[envelope >> Scsp2FractionBits] * slot.Volume >> 10;
                slot.LastEnvelope = volume;
                if (volume > 0)
                {
                    uint sampleIndex = address >> Scsp2FractionBits;
                    uint offset = slot.SampleBase + sampleIndex;
                    int sample = offset < chip._soundRam.Length ? (sbyte)T2ReadByte(chip._soundRam, offset) << 8 : 0;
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
        slot.Address = address;
        slot.Envelope = envelope;
    }

    private static void GeneratefasLR(Scsp chip, ref Scsp2Slot slot, Span<int> left, Span<int> right)
    {
        uint address = slot.Address;
        uint step = slot.Step;
        int envelope = slot.Envelope;
        int envelopeStep = slot.EnvelopeStep;

        unchecked
        {
            for (int i = 0; i < left.Length; i++)
            {
                int volume = chip._scsp2Envelope[envelope >> Scsp2FractionBits] * slot.Volume >> 10;
                slot.LastEnvelope = volume;
                if (volume > 0)
                {
                    uint sampleIndex = address >> Scsp2FractionBits;
                    uint offset = slot.SampleBase + sampleIndex;
                    int sample = offset < chip._soundRam.Length ? (sbyte)T2ReadByte(chip._soundRam, offset) << 8 : 0;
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
        slot.Address = address;
        slot.Envelope = envelope;
    }

    private static void GeneratefaSlR(Scsp chip, ref Scsp2Slot slot, Span<int> left, Span<int> right)
    {
        uint address = slot.Address;
        uint step = slot.Step;
        int envelope = slot.Envelope;
        int envelopeStep = slot.EnvelopeStep;

        unchecked
        {
            for (int i = 0; i < left.Length; i++)
            {
                int volume = chip._scsp2Envelope[envelope >> Scsp2FractionBits] * slot.Volume >> 10;
                slot.LastEnvelope = volume;
                if (volume > 0)
                {
                    uint sampleIndex = address >> Scsp2FractionBits;
                    uint offset = slot.SampleBase + sampleIndex * 2;
                    int sample = offset + 1 < chip._soundRam.Length ? (short)T2ReadWord(chip._soundRam, offset) : 0;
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
        slot.Address = address;
        slot.Envelope = envelope;
    }

    private static void GeneratefaSLr(Scsp chip, ref Scsp2Slot slot, Span<int> left, Span<int> right)
    {
        uint address = slot.Address;
        uint step = slot.Step;
        int envelope = slot.Envelope;
        int envelopeStep = slot.EnvelopeStep;

        unchecked
        {
            for (int i = 0; i < left.Length; i++)
            {
                int volume = chip._scsp2Envelope[envelope >> Scsp2FractionBits] * slot.Volume >> 10;
                slot.LastEnvelope = volume;
                if (volume > 0)
                {
                    uint sampleIndex = address >> Scsp2FractionBits;
                    uint offset = slot.SampleBase + sampleIndex * 2;
                    int sample = offset + 1 < chip._soundRam.Length ? (short)T2ReadWord(chip._soundRam, offset) : 0;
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
        slot.Address = address;
        slot.Envelope = envelope;
    }

    private static void GeneratefaSLR(Scsp chip, ref Scsp2Slot slot, Span<int> left, Span<int> right)
    {
        uint address = slot.Address;
        uint step = slot.Step;
        int envelope = slot.Envelope;
        int envelopeStep = slot.EnvelopeStep;

        unchecked
        {
            for (int i = 0; i < left.Length; i++)
            {
                int volume = chip._scsp2Envelope[envelope >> Scsp2FractionBits] * slot.Volume >> 10;
                slot.LastEnvelope = volume;
                if (volume > 0)
                {
                    uint sampleIndex = address >> Scsp2FractionBits;
                    uint offset = slot.SampleBase + sampleIndex * 2;
                    int sample = offset + 1 < chip._soundRam.Length ? (short)T2ReadWord(chip._soundRam, offset) : 0;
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
        slot.Address = address;
        slot.Envelope = envelope;
    }

    private static void GeneratefAslR(Scsp chip, ref Scsp2Slot slot, Span<int> left, Span<int> right)
    {
        uint address = slot.Address;
        uint step = slot.Step;
        int envelope = slot.Envelope;
        int envelopeStep = slot.EnvelopeStep;

        unchecked
        {
            for (int i = 0; i < left.Length; i++)
            {
                int lfoPosition = (int)((slot.LfoCounter >> Scsp2FractionBits) & 1023);
                int volume = chip._scsp2Envelope[envelope >> Scsp2FractionBits] * slot.Volume >> 10;
                volume -= chip._scsp2Amplitude[slot.AmplitudeWave, lfoPosition] >> slot.AmplitudeShift;
                slot.LastEnvelope = volume;
                if (volume > 0)
                {
                    uint sampleIndex = address >> Scsp2FractionBits;
                    uint offset = slot.SampleBase + sampleIndex;
                    int sample = offset < chip._soundRam.Length ? (sbyte)T2ReadByte(chip._soundRam, offset) << 8 : 0;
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

    private static void GeneratefAsLr(Scsp chip, ref Scsp2Slot slot, Span<int> left, Span<int> right)
    {
        uint address = slot.Address;
        uint step = slot.Step;
        int envelope = slot.Envelope;
        int envelopeStep = slot.EnvelopeStep;

        unchecked
        {
            for (int i = 0; i < left.Length; i++)
            {
                int lfoPosition = (int)((slot.LfoCounter >> Scsp2FractionBits) & 1023);
                int volume = chip._scsp2Envelope[envelope >> Scsp2FractionBits] * slot.Volume >> 10;
                volume -= chip._scsp2Amplitude[slot.AmplitudeWave, lfoPosition] >> slot.AmplitudeShift;
                slot.LastEnvelope = volume;
                if (volume > 0)
                {
                    uint sampleIndex = address >> Scsp2FractionBits;
                    uint offset = slot.SampleBase + sampleIndex;
                    int sample = offset < chip._soundRam.Length ? (sbyte)T2ReadByte(chip._soundRam, offset) << 8 : 0;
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

    private static void GeneratefAsLR(Scsp chip, ref Scsp2Slot slot, Span<int> left, Span<int> right)
    {
        uint address = slot.Address;
        uint step = slot.Step;
        int envelope = slot.Envelope;
        int envelopeStep = slot.EnvelopeStep;

        unchecked
        {
            for (int i = 0; i < left.Length; i++)
            {
                int lfoPosition = (int)((slot.LfoCounter >> Scsp2FractionBits) & 1023);
                int volume = chip._scsp2Envelope[envelope >> Scsp2FractionBits] * slot.Volume >> 10;
                volume -= chip._scsp2Amplitude[slot.AmplitudeWave, lfoPosition] >> slot.AmplitudeShift;
                slot.LastEnvelope = volume;
                if (volume > 0)
                {
                    uint sampleIndex = address >> Scsp2FractionBits;
                    uint offset = slot.SampleBase + sampleIndex;
                    int sample = offset < chip._soundRam.Length ? (sbyte)T2ReadByte(chip._soundRam, offset) << 8 : 0;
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

    private static void GeneratefASlR(Scsp chip, ref Scsp2Slot slot, Span<int> left, Span<int> right)
    {
        uint address = slot.Address;
        uint step = slot.Step;
        int envelope = slot.Envelope;
        int envelopeStep = slot.EnvelopeStep;

        unchecked
        {
            for (int i = 0; i < left.Length; i++)
            {
                int lfoPosition = (int)((slot.LfoCounter >> Scsp2FractionBits) & 1023);
                int volume = chip._scsp2Envelope[envelope >> Scsp2FractionBits] * slot.Volume >> 10;
                volume -= chip._scsp2Amplitude[slot.AmplitudeWave, lfoPosition] >> slot.AmplitudeShift;
                slot.LastEnvelope = volume;
                if (volume > 0)
                {
                    uint sampleIndex = address >> Scsp2FractionBits;
                    uint offset = slot.SampleBase + sampleIndex * 2;
                    int sample = offset + 1 < chip._soundRam.Length ? (short)T2ReadWord(chip._soundRam, offset) : 0;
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

    private static void GeneratefASLr(Scsp chip, ref Scsp2Slot slot, Span<int> left, Span<int> right)
    {
        uint address = slot.Address;
        uint step = slot.Step;
        int envelope = slot.Envelope;
        int envelopeStep = slot.EnvelopeStep;

        unchecked
        {
            for (int i = 0; i < left.Length; i++)
            {
                int lfoPosition = (int)((slot.LfoCounter >> Scsp2FractionBits) & 1023);
                int volume = chip._scsp2Envelope[envelope >> Scsp2FractionBits] * slot.Volume >> 10;
                volume -= chip._scsp2Amplitude[slot.AmplitudeWave, lfoPosition] >> slot.AmplitudeShift;
                slot.LastEnvelope = volume;
                if (volume > 0)
                {
                    uint sampleIndex = address >> Scsp2FractionBits;
                    uint offset = slot.SampleBase + sampleIndex * 2;
                    int sample = offset + 1 < chip._soundRam.Length ? (short)T2ReadWord(chip._soundRam, offset) : 0;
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

    private static void GeneratefASLR(Scsp chip, ref Scsp2Slot slot, Span<int> left, Span<int> right)
    {
        uint address = slot.Address;
        uint step = slot.Step;
        int envelope = slot.Envelope;
        int envelopeStep = slot.EnvelopeStep;

        unchecked
        {
            for (int i = 0; i < left.Length; i++)
            {
                int lfoPosition = (int)((slot.LfoCounter >> Scsp2FractionBits) & 1023);
                int volume = chip._scsp2Envelope[envelope >> Scsp2FractionBits] * slot.Volume >> 10;
                volume -= chip._scsp2Amplitude[slot.AmplitudeWave, lfoPosition] >> slot.AmplitudeShift;
                slot.LastEnvelope = volume;
                if (volume > 0)
                {
                    uint sampleIndex = address >> Scsp2FractionBits;
                    uint offset = slot.SampleBase + sampleIndex * 2;
                    int sample = offset + 1 < chip._soundRam.Length ? (short)T2ReadWord(chip._soundRam, offset) : 0;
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

    private static void GenerateFaslR(Scsp chip, ref Scsp2Slot slot, Span<int> left, Span<int> right)
    {
        uint address = slot.Address;
        uint step = slot.Step;
        int envelope = slot.Envelope;
        int envelopeStep = slot.EnvelopeStep;

        unchecked
        {
            for (int i = 0; i < left.Length; i++)
            {
                int lfoPosition = (int)((slot.LfoCounter >> Scsp2FractionBits) & 1023);
                int volume = chip._scsp2Envelope[envelope >> Scsp2FractionBits] * slot.Volume >> 10;
                slot.LastEnvelope = volume;
                if (volume > 0)
                {
                    uint sampleIndex = address >> Scsp2FractionBits;
                    uint offset = slot.SampleBase + sampleIndex;
                    int sample = offset < chip._soundRam.Length ? (sbyte)T2ReadByte(chip._soundRam, offset) << 8 : 0;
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

    private static void GenerateFasLr(Scsp chip, ref Scsp2Slot slot, Span<int> left, Span<int> right)
    {
        uint address = slot.Address;
        uint step = slot.Step;
        int envelope = slot.Envelope;
        int envelopeStep = slot.EnvelopeStep;

        unchecked
        {
            for (int i = 0; i < left.Length; i++)
            {
                int lfoPosition = (int)((slot.LfoCounter >> Scsp2FractionBits) & 1023);
                int volume = chip._scsp2Envelope[envelope >> Scsp2FractionBits] * slot.Volume >> 10;
                slot.LastEnvelope = volume;
                if (volume > 0)
                {
                    uint sampleIndex = address >> Scsp2FractionBits;
                    uint offset = slot.SampleBase + sampleIndex;
                    int sample = offset < chip._soundRam.Length ? (sbyte)T2ReadByte(chip._soundRam, offset) << 8 : 0;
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

    private static void GenerateFasLR(Scsp chip, ref Scsp2Slot slot, Span<int> left, Span<int> right)
    {
        uint address = slot.Address;
        uint step = slot.Step;
        int envelope = slot.Envelope;
        int envelopeStep = slot.EnvelopeStep;

        unchecked
        {
            for (int i = 0; i < left.Length; i++)
            {
                int lfoPosition = (int)((slot.LfoCounter >> Scsp2FractionBits) & 1023);
                int volume = chip._scsp2Envelope[envelope >> Scsp2FractionBits] * slot.Volume >> 10;
                slot.LastEnvelope = volume;
                if (volume > 0)
                {
                    uint sampleIndex = address >> Scsp2FractionBits;
                    uint offset = slot.SampleBase + sampleIndex;
                    int sample = offset < chip._soundRam.Length ? (sbyte)T2ReadByte(chip._soundRam, offset) << 8 : 0;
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

    private static void GenerateFaSlR(Scsp chip, ref Scsp2Slot slot, Span<int> left, Span<int> right)
    {
        uint address = slot.Address;
        uint step = slot.Step;
        int envelope = slot.Envelope;
        int envelopeStep = slot.EnvelopeStep;

        unchecked
        {
            for (int i = 0; i < left.Length; i++)
            {
                int lfoPosition = (int)((slot.LfoCounter >> Scsp2FractionBits) & 1023);
                int volume = chip._scsp2Envelope[envelope >> Scsp2FractionBits] * slot.Volume >> 10;
                slot.LastEnvelope = volume;
                if (volume > 0)
                {
                    uint sampleIndex = address >> Scsp2FractionBits;
                    uint offset = slot.SampleBase + sampleIndex * 2;
                    int sample = offset + 1 < chip._soundRam.Length ? (short)T2ReadWord(chip._soundRam, offset) : 0;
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

    private static void GenerateFaSLr(Scsp chip, ref Scsp2Slot slot, Span<int> left, Span<int> right)
    {
        uint address = slot.Address;
        uint step = slot.Step;
        int envelope = slot.Envelope;
        int envelopeStep = slot.EnvelopeStep;

        unchecked
        {
            for (int i = 0; i < left.Length; i++)
            {
                int lfoPosition = (int)((slot.LfoCounter >> Scsp2FractionBits) & 1023);
                int volume = chip._scsp2Envelope[envelope >> Scsp2FractionBits] * slot.Volume >> 10;
                slot.LastEnvelope = volume;
                if (volume > 0)
                {
                    uint sampleIndex = address >> Scsp2FractionBits;
                    uint offset = slot.SampleBase + sampleIndex * 2;
                    int sample = offset + 1 < chip._soundRam.Length ? (short)T2ReadWord(chip._soundRam, offset) : 0;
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

    private static void GenerateFaSLR(Scsp chip, ref Scsp2Slot slot, Span<int> left, Span<int> right)
    {
        uint address = slot.Address;
        uint step = slot.Step;
        int envelope = slot.Envelope;
        int envelopeStep = slot.EnvelopeStep;

        unchecked
        {
            for (int i = 0; i < left.Length; i++)
            {
                int lfoPosition = (int)((slot.LfoCounter >> Scsp2FractionBits) & 1023);
                int volume = chip._scsp2Envelope[envelope >> Scsp2FractionBits] * slot.Volume >> 10;
                slot.LastEnvelope = volume;
                if (volume > 0)
                {
                    uint sampleIndex = address >> Scsp2FractionBits;
                    uint offset = slot.SampleBase + sampleIndex * 2;
                    int sample = offset + 1 < chip._soundRam.Length ? (short)T2ReadWord(chip._soundRam, offset) : 0;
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

    private static void GenerateFAslR(Scsp chip, ref Scsp2Slot slot, Span<int> left, Span<int> right)
    {
        uint address = slot.Address;
        uint step = slot.Step;
        int envelope = slot.Envelope;
        int envelopeStep = slot.EnvelopeStep;

        unchecked
        {
            for (int i = 0; i < left.Length; i++)
            {
                int lfoPosition = (int)((slot.LfoCounter >> Scsp2FractionBits) & 1023);
                int volume = chip._scsp2Envelope[envelope >> Scsp2FractionBits] * slot.Volume >> 10;
                volume -= chip._scsp2Amplitude[slot.AmplitudeWave, lfoPosition] >> slot.AmplitudeShift;
                slot.LastEnvelope = volume;
                if (volume > 0)
                {
                    uint sampleIndex = address >> Scsp2FractionBits;
                    uint offset = slot.SampleBase + sampleIndex;
                    int sample = offset < chip._soundRam.Length ? (sbyte)T2ReadByte(chip._soundRam, offset) << 8 : 0;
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

    private static void GenerateFAsLr(Scsp chip, ref Scsp2Slot slot, Span<int> left, Span<int> right)
    {
        uint address = slot.Address;
        uint step = slot.Step;
        int envelope = slot.Envelope;
        int envelopeStep = slot.EnvelopeStep;

        unchecked
        {
            for (int i = 0; i < left.Length; i++)
            {
                int lfoPosition = (int)((slot.LfoCounter >> Scsp2FractionBits) & 1023);
                int volume = chip._scsp2Envelope[envelope >> Scsp2FractionBits] * slot.Volume >> 10;
                volume -= chip._scsp2Amplitude[slot.AmplitudeWave, lfoPosition] >> slot.AmplitudeShift;
                slot.LastEnvelope = volume;
                if (volume > 0)
                {
                    uint sampleIndex = address >> Scsp2FractionBits;
                    uint offset = slot.SampleBase + sampleIndex;
                    int sample = offset < chip._soundRam.Length ? (sbyte)T2ReadByte(chip._soundRam, offset) << 8 : 0;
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

    private static void GenerateFAsLR(Scsp chip, ref Scsp2Slot slot, Span<int> left, Span<int> right)
    {
        uint address = slot.Address;
        uint step = slot.Step;
        int envelope = slot.Envelope;
        int envelopeStep = slot.EnvelopeStep;

        unchecked
        {
            for (int i = 0; i < left.Length; i++)
            {
                int lfoPosition = (int)((slot.LfoCounter >> Scsp2FractionBits) & 1023);
                int volume = chip._scsp2Envelope[envelope >> Scsp2FractionBits] * slot.Volume >> 10;
                volume -= chip._scsp2Amplitude[slot.AmplitudeWave, lfoPosition] >> slot.AmplitudeShift;
                slot.LastEnvelope = volume;
                if (volume > 0)
                {
                    uint sampleIndex = address >> Scsp2FractionBits;
                    uint offset = slot.SampleBase + sampleIndex;
                    int sample = offset < chip._soundRam.Length ? (sbyte)T2ReadByte(chip._soundRam, offset) << 8 : 0;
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

    private static void GenerateFASlR(Scsp chip, ref Scsp2Slot slot, Span<int> left, Span<int> right)
    {
        uint address = slot.Address;
        uint step = slot.Step;
        int envelope = slot.Envelope;
        int envelopeStep = slot.EnvelopeStep;

        unchecked
        {
            for (int i = 0; i < left.Length; i++)
            {
                int lfoPosition = (int)((slot.LfoCounter >> Scsp2FractionBits) & 1023);
                int volume = chip._scsp2Envelope[envelope >> Scsp2FractionBits] * slot.Volume >> 10;
                volume -= chip._scsp2Amplitude[slot.AmplitudeWave, lfoPosition] >> slot.AmplitudeShift;
                slot.LastEnvelope = volume;
                if (volume > 0)
                {
                    uint sampleIndex = address >> Scsp2FractionBits;
                    uint offset = slot.SampleBase + sampleIndex * 2;
                    int sample = offset + 1 < chip._soundRam.Length ? (short)T2ReadWord(chip._soundRam, offset) : 0;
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

    private static void GenerateFASLr(Scsp chip, ref Scsp2Slot slot, Span<int> left, Span<int> right)
    {
        uint address = slot.Address;
        uint step = slot.Step;
        int envelope = slot.Envelope;
        int envelopeStep = slot.EnvelopeStep;

        unchecked
        {
            for (int i = 0; i < left.Length; i++)
            {
                int lfoPosition = (int)((slot.LfoCounter >> Scsp2FractionBits) & 1023);
                int volume = chip._scsp2Envelope[envelope >> Scsp2FractionBits] * slot.Volume >> 10;
                volume -= chip._scsp2Amplitude[slot.AmplitudeWave, lfoPosition] >> slot.AmplitudeShift;
                slot.LastEnvelope = volume;
                if (volume > 0)
                {
                    uint sampleIndex = address >> Scsp2FractionBits;
                    uint offset = slot.SampleBase + sampleIndex * 2;
                    int sample = offset + 1 < chip._soundRam.Length ? (short)T2ReadWord(chip._soundRam, offset) : 0;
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

    private static void GenerateFASLR(Scsp chip, ref Scsp2Slot slot, Span<int> left, Span<int> right)
    {
        uint address = slot.Address;
        uint step = slot.Step;
        int envelope = slot.Envelope;
        int envelopeStep = slot.EnvelopeStep;

        unchecked
        {
            for (int i = 0; i < left.Length; i++)
            {
                int lfoPosition = (int)((slot.LfoCounter >> Scsp2FractionBits) & 1023);
                int volume = chip._scsp2Envelope[envelope >> Scsp2FractionBits] * slot.Volume >> 10;
                volume -= chip._scsp2Amplitude[slot.AmplitudeWave, lfoPosition] >> slot.AmplitudeShift;
                slot.LastEnvelope = volume;
                if (volume > 0)
                {
                    uint sampleIndex = address >> Scsp2FractionBits;
                    uint offset = slot.SampleBase + sampleIndex * 2;
                    int sample = offset + 1 < chip._soundRam.Length ? (short)T2ReadWord(chip._soundRam, offset) : 0;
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
