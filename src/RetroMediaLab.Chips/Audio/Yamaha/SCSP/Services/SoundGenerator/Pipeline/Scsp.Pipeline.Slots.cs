// Copyright 2004 Stephane Dallongeville
// Copyright 2004-2006 Theo Berkau
// Translated from the SCSP bus and register access routines in Yabause scsp.c.
// SPDX-License-Identifier: GPL-2.0-or-later

using RetroMediaLab.Chips.CPU.Motorola.M68000;
using static RetroMediaLab.Chips.Controllers.Sega.SaturnMemoryAccess;

namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    private int GetSlot(Slot slot, int mdsl)
    {
        unchecked
        {
            return (mdsl + slot.State.Num) & 0x1f;
        }
    }

    private void KeyOn(Slot slot)
    {
        unchecked
        {
            if (slot.State.Envelope == EnvelopeState.Release)
            {
                slot.State.Envelope = EnvelopeState.Attack;
                slot.State.Attenuation = 0x280;
                slot.State.SampleCounter = 0;
                slot.State.StepCount = 0;
                slot.State.SampleOffset = 0;
                slot.State.EnvelopeStepsTaken = 0;

            }
        }
    }

    private void KeyOff(Slot slot)
    {
        unchecked
        {
            ChangeEnvelopeState(slot, EnvelopeState.Release);
        }
    }

    private void KeyOnEx()
    {
        unchecked
        {
            int channel;
            for (channel = 0; channel < 32; channel++)
            {
                if (_slots[channel].Regs.Kb != 0)
                    KeyOn(_slots[channel]);
                else
                    KeyOff(_slots[channel]);
            }
        }
    }

    public void ResetNewScsp()
    {
        unchecked
        {
            int slotNum;
            Array.Clear(_soundStack);

            for (slotNum = 0; slotNum < 32; slotNum++)
            {
                _slots[slotNum] = new Slot();
                _slots[slotNum].State.Attenuation = 0x3FF;
                _slots[slotNum].State.Envelope = EnvelopeState.Release;
                _slots[slotNum].State.Num = slotNum;
            }

            FillPlfoTables();
            FillAlfoTables();
            _dsp.Reset();
            _legacyNewOutputPosition = 0;
            _legacyNewCycles = 0;
        }
    }

}
