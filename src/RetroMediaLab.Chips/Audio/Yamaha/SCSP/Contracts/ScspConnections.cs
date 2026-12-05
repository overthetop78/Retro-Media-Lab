// Copyright 2004 Stephane Dallongeville
// Copyright 2004-2006 Theo Berkau
// Translated from the SCSP bus and register access routines in Yabause scsp.c.
// SPDX-License-Identifier: GPL-2.0-or-later

using RetroMediaLab.Chips.CPU.Motorola.M68000;
using static RetroMediaLab.Chips.Controllers.Sega.SaturnMemoryAccess;

namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    public delegate void AudioOutput(ReadOnlySpan<int> left, ReadOnlySpan<int> right, int length);

    public sealed record RegisterConnections(
        Action SendMainInterrupt,
        Func<int> NextRandom,
        Action<bool> SetCdAudioPlaying,
        Action<int> SetCdTiming,
        Func<int> GetAudioSpace,
        AudioOutput UpdateAudio,
        Action<int> ChangeAudioVideoFormat)
    {
        public Action<byte>? WriteMidiOutput { get; init; }
    }

}
