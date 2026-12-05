// Copyright 2004 Stephane Dallongeville
// Copyright 2004-2006 Theo Berkau
// Translated from the SCSP bus and register access routines in Yabause scsp.c.
// SPDX-License-Identifier: GPL-2.0-or-later

using RetroMediaLab.Chips.CPU.Motorola.M68000;
using static RetroMediaLab.Chips.Controllers.Sega.SaturnMemoryAccess;

namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp : IDisposable
{
    private readonly RegisterConnections _registers;
    private readonly bool _useNewScsp;
    private readonly bool _useScsp2;
    private readonly byte[] _soundRam = new byte[0x80000];
    private readonly ScspDsp _dsp;
    private readonly SaturnC68kInterface _soundCpu = new();
    private bool _soundCpuRunning;
    private int _savedSoundCpuCycles;

    private readonly int[] _legacyNewOutputLeft = new int[900];
    private readonly int[] _legacyNewOutputRight = new int[900];
    private int _legacyNewOutputPosition;
    private int _legacyNewCycles;
    private int _soundLength = 44100 / 60;
    private int _soundLines = 263;
    private int[] _soundLeft = new int[(44100 / 60) * SoundBufferCount];
    private int[] _soundRight = new int[(44100 / 60) * SoundBufferCount];
    private int _soundGeneratePosition;
    private int _soundOutputLeft;
    private int _soundTimingLines;
    private int _soundTimingFraction;

    private readonly byte[] _cdda = new byte[2 * 75 * 2352];
    private int _cddaNextIn;
    private int _cddaBytesLeft;

    private readonly byte[] _midiInput = new byte[4];
    private readonly byte[] _midiOutput = new byte[4];
    private int _midiInputCount;
    private int _midiOutputCount;

    private readonly Timer[] _timers = new Timer[3];

    internal ScspDspInterface Dsp => _dsp.Interface;

}
