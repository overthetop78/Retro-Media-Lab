// Copyright 2015 Theo Berkau
// Translated from the audio interpreter in Yabause scspdsp.c.
// SPDX-License-Identifier: GPL-2.0-or-later

using System.Numerics;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

internal sealed partial class ScspDsp
{
    public void Reset() => _dsp = new DspState();

}
