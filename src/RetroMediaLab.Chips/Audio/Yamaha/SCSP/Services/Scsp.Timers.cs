// Copyright 2004 Stephane Dallongeville
// Copyright 2004-2006 Theo Berkau
// Translated from the SCSP bus and register access routines in Yabause scsp.c.
// SPDX-License-Identifier: GPL-2.0-or-later

using RetroMediaLab.Chips.CPU.Motorola.M68000;
using static RetroMediaLab.Chips.Controllers.Sega.SaturnMemoryAccess;

namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    public void UpdateTimers(uint length)
    {
        if (_useScsp2)
        {
            UpdateNewTimer(length, ref _timers[0], 0x40);
            UpdateNewTimer(length, ref _timers[1], 0x80);
            UpdateNewTimer(length, ref _timers[2], 0x100);
            return;
        }

        UpdateLegacyTimer(length, ref _timers[0], 0x40);
        UpdateLegacyTimer(length, ref _timers[1], 0x80);
        UpdateLegacyTimer(length, ref _timers[2], 0x100);
        if (length != 0)
        {
            if ((_soundInterruptPending & 0x400) == 0)
                SoundInterrupt(0x400);
            if ((_mainInterruptPending & 0x400) == 0)
                MainInterrupt(0x400);
        }
    }

    // scsp.c, scsp_update_timer.
    private void UpdateLegacyTimer(uint length, ref Timer timer, int id)
    {
        timer.Counter += length << (8 - timer.Control);
        if (timer.Counter >= 0xFF00)
        {
            if ((_soundInterruptPending & id) == 0)
                SoundInterrupt(id);
            if ((_mainInterruptPending & id) == 0)
                MainInterrupt(id);
            timer.Counter -= 0xFF00;
        }
    }

    private static uint TimerCyclesLeft(Timer timer) => unchecked((0xFF00u - timer.Counter) << timer.Control);

    // scsp2.c, ScspUpdateTimer.
    private void UpdateNewTimer(uint samples, ref Timer timer, int id)
    {
        uint next = timer.Counter + (samples << (8 - timer.Control));
        if (next >= 0xFF00)
        {
            MainInterrupt(id);
            SoundInterrupt(id);
            next -= 0xFF00;
        }
        timer.Counter = unchecked((ushort)next);
    }

}
