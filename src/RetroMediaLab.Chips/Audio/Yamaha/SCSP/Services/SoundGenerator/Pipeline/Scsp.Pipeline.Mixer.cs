// Copyright 2004 Stephane Dallongeville
// Copyright 2004-2006 Theo Berkau
// Translated from the SCSP bus and register access routines in Yabause scsp.c.
// SPDX-License-Identifier: GPL-2.0-or-later

using RetroMediaLab.Chips.CPU.Motorola.M68000;
using static RetroMediaLab.Chips.Controllers.Sega.SaturnMemoryAccess;

namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    private void GetPanning(int pan, out int panValL, out int panValR)
    {
        unchecked
        {
            if ((pan & 0x10) != 0)
            {

                panValL = 0;
                panValR = pan & 0xf;
            }
            else
            {
                panValL = pan & 0xf;
                panValR = 0;
            }
        }
    }

    private int GetSdlShift(int sdl)
    {
        unchecked
        {
            if (sdl == 0)
                return 16;
            else return (7 - sdl);
        }
    }

    public void GenerateSample(int rbp, int rbl, ref short outL, ref short outR, int mvol, short cdInL, short cdInR)
    {
        unchecked
        {
            int left = 0;
            int right = 0;

            for (int stepNum = 0; stepNum < 32; stepNum++)
            {
                int lastStep = (stepNum - 6) & 0x1f;

                Op1(_slots[stepNum]);
                Op2(_slots[(stepNum - 1) & 0x1f]);
                Op3(_slots[(stepNum - 2) & 0x1f]);
                Op4(_slots[(stepNum - 3) & 0x1f]);
                Op5(_slots[(stepNum - 4) & 0x1f]);
                Op6(_slots[(stepNum - 5) & 0x1f]);
                Op7(_slots[(stepNum - 6) & 0x1f]);

                int disdl = GetSdlShift(_slots[lastStep].Regs.Disdl);

                short disdlApplied = (short)(_slots[lastStep].State.Output >> disdl);

                short mixsInput = (short)(_slots[lastStep].State.Output >>
                    GetSdlShift(_slots[lastStep].Regs.Imxl));

                GetPanning(_slots[lastStep].Regs.Dipan, out int panValL, out int panValR);
                left += disdlApplied >> panValL;
                right += disdlApplied >> panValR;

                Dsp.SetMix((uint)_slots[lastStep].Regs.Isel, (uint)mixsInput);

            }

            Dsp.SetRblRbp((uint)rbl, (uint)rbp);
            Dsp.SetExternalInputs((uint)cdInL, (uint)cdInR);

            Dsp.Execute();

            for (int i = 0; i < 18; i++)
            {
                int efsdl = GetSdlShift(_slots[i].Regs.Efsdl);
                int efsdlApplied = (short)Dsp.GetEffectOut(i) >> efsdl;
                GetPanning(_slots[i].Regs.Efpan, out int panValL, out int panValR);
                left += efsdlApplied >> panValL;
                right += efsdlApplied >> panValR;
            }

            int mvolShift = 0xF - mvol;
            outL = (short)Math.Clamp(left >> mvolShift, short.MinValue, short.MaxValue);
            outR = (short)Math.Clamp(right >> mvolShift, short.MinValue, short.MaxValue);
        }
    }

}
