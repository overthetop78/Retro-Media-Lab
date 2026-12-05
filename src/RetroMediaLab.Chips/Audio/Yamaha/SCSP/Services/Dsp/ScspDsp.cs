// Copyright 2015 Theo Berkau
// Translated from the audio interpreter in Yabause scspdsp.c.
// SPDX-License-Identifier: GPL-2.0-or-later

using System.Numerics;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

internal sealed partial class ScspDsp
{
    private DspState _dsp = new();
    private readonly Memory<byte> _soundRam;

    public ScspDsp(Memory<byte> soundRam)
    {
        _soundRam = soundRam;
        Interface = new ScspDspInterface(
            SetRblRbp, SetExternalInputs, SetMix, GetEffectOut,
            SetMpro, GetMpro, SetCoefficient, SetMemoryAddress,
            GetCoefficient, GetExternalInput, GetMemoryAddress, GetMems, Execute);
    }

    public ScspDspInterface Interface { get; }

}
