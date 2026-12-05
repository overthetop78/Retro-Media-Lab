// Copyright 2004 Stephane Dallongeville
// Copyright 2004-2006 Theo Berkau
// Translated from the SCSP bus and register access routines in Yabause scsp.c.
// SPDX-License-Identifier: GPL-2.0-or-later

using RetroMediaLab.Chips.CPU.Motorola.M68000;
using static RetroMediaLab.Chips.Controllers.Sega.SaturnMemoryAccess;

namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    private readonly byte[] _registerRam = new byte[0x1000];
    private uint _mem4b;
    private int _masterVolume;
    private int _ringLength;
    private int _ringBase;
    private int _monitorSlot;
    private int _callAddress;
    private int _dmaMemoryAddress;
    private int _dmaRegisterAddress;
    private int _dmaFlags;
    private int _dmaLength;
    private int _mainInterruptEnable;
    private int _mainInterruptPending;
    private int _soundInterruptEnable;
    private int _soundInterruptPending;
    private int _soundInterruptLevel0;
    private int _soundInterruptLevel1;
    private int _soundInterruptLevel2;
    private int _midiFlags;
    private int _envelopePhase;
    private int _envelopeLevel;

}
