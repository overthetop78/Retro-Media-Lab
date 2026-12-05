// Copyright 2004 Stephane Dallongeville
// Copyright 2004-2006 Theo Berkau
// Translated from the SCSP bus and register access routines in Yabause scsp.c.
// SPDX-License-Identifier: GPL-2.0-or-later

using RetroMediaLab.Chips.CPU.Motorola.M68000;
using static RetroMediaLab.Chips.Controllers.Sega.SaturnMemoryAccess;

namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    private struct SlotRegs
    {
        public int Kx;
        public int Kb;
        public int Sbctl;
        public int Ssctl;
        public int Lpctl;
        public int Pcm8b;
        public int Sa;
        public int Lsa;
        public int Lea;
        public int D2r;
        public int D1r;
        public int Hold;
        public int Ar;
        public int Unknown1;
        public int Ls;
        public int Krs;
        public int Dl;
        public int Rr;
        public int Unknown2;
        public int Si;
        public int Sd;
        public int Tl;
        public int Mdl;
        public int Mdxsl;
        public int Mdysl;
        public int Unknown3;
        public int Oct;
        public int Unknown4;
        public int Fns;
        public int Re;
        public int Lfof;
        public int Plfows;
        public int Plfos;
        public int Alfows;
        public int Alfos;
        public int Unknown5;
        public int Isel;
        public int Imxl;
        public int Disdl;
        public int Dipan;
        public int Efsdl;
        public int Efpan;
    }

}
