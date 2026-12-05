// Copyright 2004 Stephane Dallongeville
// Copyright 2004-2006 Theo Berkau
// Translated from the SCSP bus and register access routines in Yabause scsp.c.
// SPDX-License-Identifier: GPL-2.0-or-later

using RetroMediaLab.Chips.CPU.Motorola.M68000;
using static RetroMediaLab.Chips.Controllers.Sega.SaturnMemoryAccess;

namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    private enum LegacyEnvelopePhase : uint { Attack, Decay, Sustain, Release }
    private enum LegacyEnvelopeStep { None, Attack, Decay, Sustain, Release }
    private delegate void LegacyEnvelopeEvent(ref LegacySlot slot);

    private readonly record struct LegacyRatePointer(int[]? Table, int Offset);

    private readonly int[] _legacyStack = new int[32 * 2];
    private readonly LegacySlot[] _legacySlots = new LegacySlot[32];

}
