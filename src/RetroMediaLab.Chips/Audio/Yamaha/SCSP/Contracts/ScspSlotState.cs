// Copyright 2004 Stephane Dallongeville
// Copyright 2004-2006 Theo Berkau
// Translated from the SCSP bus and register access routines in Yabause scsp.c.
// SPDX-License-Identifier: GPL-2.0-or-later

using RetroMediaLab.Chips.CPU.Motorola.M68000;
using static RetroMediaLab.Chips.Controllers.Sega.SaturnMemoryAccess;

namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    private struct LegacySlot
    {
        public byte StackWriteEnable;
        public byte SoundDirect;
        public byte Pcm8Bit;
        public byte SourceBitControl;
        public byte SoundSourceControl;
        public byte LoopControl;
        public byte Key;
        public byte KeyExtended;
        public uint SampleByteBase;
        public uint SampleWordBase;
        public uint FrequencyCounter;
        public uint FrequencyIncrement;
        public uint UnadjustedFrequencyIncrement;
        public int EnvelopeCounter;
        public LegacyEnvelopeStep EnvelopeStep;
        public int AttackIncrement;
        public int DecayIncrement;
        public int SustainIncrement;
        public int ReleaseIncrement;
        public int EnvelopeCompare;
        public LegacyEnvelopePhase EnvelopePhase;
        public int Envelope;
        public LegacyEnvelopeEvent? NextEnvelopeEvent;
        public uint LfoCounter;
        public int LfoIncrement;
        public uint StartAddress;
        public uint LoopStart;
        public uint LoopEnd;
        public int TotalLevel;
        public int SustainLevel;
        public int AttackRate;
        public int DecayRate;
        public int SustainRate;
        public int ReleaseRate;
        public LegacyRatePointer AttackRatePointer;
        public LegacyRatePointer DecayRatePointer;
        public LegacyRatePointer SustainRatePointer;
        public LegacyRatePointer ReleaseRatePointer;
        public uint KeyRateScale;
        public int[]? LfoFrequencyWave;
        public int[]? LfoEnvelopeWave;
        public byte LfoFrequencySensitivity;
        public byte LfoEnvelopeSensitivity;
        public byte FrequencyShift;
        public byte ModulationLevel;
        public byte ModulationSourceX;
        public byte ModulationSourceY;
        public byte InputMixLevel;
        public byte DirectLevelLeft;
        public byte DirectLevelRight;
        public byte EffectLevelLeft;
        public byte EffectLevelRight;
        public byte EnvelopeHold;
        public byte LoopStartLink;
    }

    private struct SlotState
    {
        public ushort Wave;
        public int Backwards;
        public EnvelopeState Envelope;
        public short Output;
        public ushort Attenuation;
        public int StepCount;
        public uint SampleCounter;
        public uint EnvelopeStepsTaken;
        public int WaveformPhaseValue;
        public int SampleOffset;
        public uint AddressPointer;
        public uint LfoCounter;
        public uint LfoPos;
        public int Num;
    }

    private sealed class Slot
    {
        public SlotRegs Regs;
        public SlotState State;
    }

    private struct Scsp2Slot
    {
        public Scsp2AudioGenerator Generate;
        public bool Key, Pcm8;
        public uint Source, LoopControl, Start, LoopStart, LoopEnd;
        public uint SampleBase, Address, Step, ShiftedLoopStart, ShiftedLoopEnd, ShiftedLoopLength;
        public int OctaveShift, KeyRateShift, Attack, Decay, Sustain, Release;
        public int AttackStep, DecayStep, SustainStep, ReleaseStep, SustainTarget;
        public Scsp2EnvelopePhase Phase;
        public int Envelope, EnvelopeStep, EnvelopeTarget, LastEnvelope, Volume;
        public int LfoStep, FrequencyWave, AmplitudeWave, FrequencyShift, AmplitudeShift;
        public uint LfoCounter;
        public int LeftShift, RightShift;
    }

}
