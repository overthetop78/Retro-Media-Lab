// Copyright 2004 Stephane Dallongeville
// Copyright 2004-2006 Theo Berkau
// Translated from the SCSP bus and register access routines in Yabause scsp.c.
// SPDX-License-Identifier: GPL-2.0-or-later

using RetroMediaLab.Chips.CPU.Motorola.M68000;
using static RetroMediaLab.Chips.Controllers.Sega.SaturnMemoryAccess;

namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    private const int SoundBufferCount = 10;

    private const int MidiInputEmpty = 0x01;
    private const int MidiInputFull = 0x02;
    private const int MidiInputOverflow = 0x04;
    private const int MidiOutputEmpty = 0x08;
    private const int MidiOutputFull = 0x10;

}
