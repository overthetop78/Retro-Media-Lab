namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    private void WritePipelineSlotByte(uint addr, byte data)
    {
        unchecked
        {
            int slotNum = (int)((addr >> SoundSlotRegisterAddressBits) & SoundSlotMask);
            Slot slot = _slots[slotNum];
            uint offset = addr - SoundSlotRegisterBytes * (uint)slotNum;

            switch (offset)
            {
            case 0:
                slot.Regs.Kb = (data >> 3) & 1;

                if (((data >> 4) & 1) != 0)
                    KeyOnEx();

                slot.Regs.Sbctl = (data >> 1) & 3;
                slot.Regs.Ssctl = (slot.Regs.Ssctl & 1) | ((data & 1) << 1);
                break;
            case 1:
                slot.Regs.Ssctl = (slot.Regs.Ssctl & 2) | ((data >> 7) & 1);
                slot.Regs.Lpctl = (data >> 5) & 3;
                slot.Regs.Pcm8b = (data >> 4) & 1;
                slot.Regs.Sa = (slot.Regs.Sa & 0xffff) | ((data & 0xf) << 16);
                break;
            case 2:
                slot.Regs.Sa = (slot.Regs.Sa & 0xf00ff) | (data << 8);
                break;
            case 3:
                slot.Regs.Sa = (slot.Regs.Sa & 0xfff00) | data;
                break;
            case 4:
                slot.Regs.Lsa = (slot.Regs.Lsa & 0x00ff) | (data << 8);
                break;
            case 5:
                slot.Regs.Lsa = (slot.Regs.Lsa & 0xff00) | data;
                break;
            case 6:
                slot.Regs.Lea = (slot.Regs.Lea & 0x00ff) | (data << 8);
                break;
            case 7:
                slot.Regs.Lea = (slot.Regs.Lea & 0xff00) | data;
                break;
            case 8:
                slot.Regs.D2r = (data >> 3) & 0x1f;
                slot.Regs.D1r = (slot.Regs.D1r & 3) | ((data & 0x7) << 2);
                break;
            case 9:
                slot.Regs.D1r = (slot.Regs.D1r & 0x1c) | ((data >> 6) & 3);
                slot.Regs.Hold = (data >> 5) & 1;
                slot.Regs.Ar = data & 0x1f;
                break;
            case 10:
                slot.Regs.Unknown1 = (data >> 7) & 1;
                slot.Regs.Ls = (data >> 6) & 1;
                slot.Regs.Krs = (data >> 2) & 0xf;
                slot.Regs.Dl = (slot.Regs.Dl & 0x7) | ((data & 3) << 3);
                break;
            case 11:
                slot.Regs.Dl = (slot.Regs.Dl & 0x18) | ((data >> 5) & 7);
                slot.Regs.Rr = data & 0x1f;
                break;
            case 12:
                slot.Regs.Unknown2 = (data >> 2) & 3;
                slot.Regs.Si = (data >> 1) & 1;
                slot.Regs.Sd = data & 1;
                break;
            case 13:
                slot.Regs.Tl = data;
                break;
            case 14:
                slot.Regs.Mdl = (data >> 4) & 0xf;
                slot.Regs.Mdxsl = (slot.Regs.Mdxsl & 0x3) | ((data & 0xf) << 2);
                break;
            case 15:
                slot.Regs.Mdxsl = (slot.Regs.Mdxsl & 0x3C) | ((data >> 6) & 3);
                slot.Regs.Mdysl = data & 0x3f;
                break;
            case 16:
                slot.Regs.Unknown3 = (data >> 7) & 1;
                slot.Regs.Oct = (data >> 3) & 0xf;
                slot.Regs.Unknown4 = (data >> 2) & 1;
                slot.Regs.Fns = (slot.Regs.Fns & 0xff) | ((data & 3) << 8);
                break;
            case 17:
                slot.Regs.Fns = (slot.Regs.Fns & 0x300) | data;
                break;
            case 18:
                slot.Regs.LfoReset = (data >> 7) & 1;
                slot.Regs.Lfof = (data >> 2) & 0x1f;
                slot.Regs.Plfows = data & 3;
                break;
            case 19:
                slot.Regs.Plfos = (data >> 5) & 7;
                slot.Regs.Alfows = (data >> 3) & 3;
                slot.Regs.Alfos = data & 7;
                break;
            case 20:

                break;
            case 21:
                slot.Regs.Unknown5 = (data >> 7) & 1;
                slot.Regs.Isel = (data >> 3) & 0xf;
                slot.Regs.Imxl = data & 7;
                break;
            case 22:
                slot.Regs.Disdl = (data >> 5) & 7;
                slot.Regs.Dipan = data & 0x1f;
                CalculatePanGains(slot.Regs.Disdl, slot.Regs.Dipan,
                    out _panGains[slotNum].DirectGainLeft, out _panGains[slotNum].DirectGainRight);
                break;
            case 23:
                slot.Regs.Efsdl = (data >> 5) & 7;
                slot.Regs.Efpan = data & 0x1f;
                CalculatePanGains(slot.Regs.Efsdl, slot.Regs.Efpan,
                    out _panGains[slotNum].EffectGainLeft, out _panGains[slotNum].EffectGainRight);
                break;
            default:
                break;
            }
        }
    }

    private byte ReadPipelineSlotByte(uint addr)
    {
        unchecked
        {
            int slotNum = (int)((addr >> SoundSlotRegisterAddressBits) & SoundSlotMask);
            Slot slot = _slots[slotNum];
            uint offset = addr - SoundSlotRegisterBytes * (uint)slotNum;
            int data = 0;

            switch (offset)
            {
            case 0:
                data |= slot.Regs.Kb << 3;
                data |= slot.Regs.Sbctl << 1;
                data |= (slot.Regs.Ssctl >> 1) & 1;
                break;
            case 1:
                data |= (slot.Regs.Ssctl & 1) << 7;
                data |= slot.Regs.Lpctl << 5;
                data |= slot.Regs.Pcm8b << 4;
                data |= (slot.Regs.Sa & 0xf0000) >> 16;
                break;
            case 2:
                data |= (slot.Regs.Sa & 0xff00) >> 8;
                break;
            case 3:
                data |= slot.Regs.Sa & 0xff;
                break;
            case 4:
                data |= (slot.Regs.Lsa & 0xff00) >> 8;
                break;
            case 5:
                data |= slot.Regs.Lsa & 0xff;
                break;
            case 6:
                data |= (slot.Regs.Lea & 0xff00) >> 8;
                break;
            case 7:
                data |= slot.Regs.Lea & 0xff;
                break;
            case 8:
                data |= slot.Regs.D2r << 3;
                data |= slot.Regs.D1r >> 2;
                break;
            case 9:
                data |= slot.Regs.D1r << 6;
                data |= slot.Regs.Hold << 5;
                data |= slot.Regs.Ar;
                break;
            case 10:
                data |= slot.Regs.Unknown1 << 7;
                data |= slot.Regs.Ls << 6;
                data |= slot.Regs.Krs << 2;
                data |= slot.Regs.Dl >> 3;
                break;
            case 11:
                data |= slot.Regs.Dl << 5;
                data |= slot.Regs.Rr;
                break;
            case 12:
                data |= slot.Regs.Unknown2 << 2;
                data |= slot.Regs.Si << 1;
                data |= slot.Regs.Sd;
                break;
            case 13:
                data |= slot.Regs.Tl;
                break;
            case 14:
                data |= slot.Regs.Mdl << 4;
                data |= slot.Regs.Mdxsl >> 2;
                break;
            case 15:
                data |= slot.Regs.Mdxsl << 6;
                data |= slot.Regs.Mdysl;
                break;
            case 16:
                data |= slot.Regs.Unknown3 << 7;
                data |= slot.Regs.Oct << 3;
                data |= slot.Regs.Unknown4 << 2;
                data |= slot.Regs.Fns >> 8;
                break;
            case 17:
                data |= slot.Regs.Fns;
                break;
            case 18:
                data |= slot.Regs.LfoReset << 7;
                data |= slot.Regs.Lfof << 2;
                data |= slot.Regs.Plfows;
                break;
            case 19:
                data |= slot.Regs.Plfos << 5;
                data |= slot.Regs.Alfows << 3;
                data |= slot.Regs.Alfos;
                break;
            case 20:

                break;
            case 21:
                data |= slot.Regs.Unknown5 << 7;
                data |= slot.Regs.Isel << 3;
                data |= slot.Regs.Imxl;
                break;
            case 22:
                data |= slot.Regs.Disdl << 5;
                data |= slot.Regs.Dipan;
                break;
            case 23:
                data |= slot.Regs.Efsdl << 5;
                data |= slot.Regs.Efpan;
                break;
            }

            return (byte)data;
        }
    }

    private void WritePipelineSlotWord(uint addr, ushort data)
    {
        unchecked
        {
            int slotNum = (int)((addr >> SoundSlotRegisterAddressBits) & SoundSlotMask);
            Slot slot = _slots[slotNum];
            uint offset = addr - SoundSlotRegisterBytes * (uint)slotNum;

            switch (offset >> 1)
            {
            case 0:
                slot.Regs.Kb = (data >> 11) & 1;

                if ((data & (1 << 12)) != 0)
                    KeyOnEx();

                slot.Regs.Sbctl = (data >> 9) & 3;
                slot.Regs.Ssctl = (data >> 7) & 3;
                slot.Regs.Lpctl = (data >> 5) & 3;
                slot.Regs.Pcm8b = (data >> 4) & 1;
                slot.Regs.Sa = (slot.Regs.Sa & 0xffff) | ((data & 0xf) << 16);
                break;
            case 1:
                slot.Regs.Sa = (slot.Regs.Sa & 0xf0000) | data;
                break;
            case 2:
                slot.Regs.Lsa = data;
                break;
            case 3:
                slot.Regs.Lea = data;
                break;
            case 4:
                slot.Regs.D2r = data >> 11;
                slot.Regs.D1r = (data >> 6) & 0x1f;
                slot.Regs.Hold = (data >> 5) & 1;
                slot.Regs.Ar = data & 0x1f;
                break;
            case 5:
                slot.Regs.Unknown1 = (data >> 15) & 1;
                slot.Regs.Ls = (data >> 14) & 1;
                slot.Regs.Krs = (data >> 10) & 0xf;
                slot.Regs.Dl = (data >> 5) & 0x1f;
                slot.Regs.Rr = data & 0x1f;
                break;
            case 6:
                slot.Regs.Unknown2 = (data >> 10) & 3;
                slot.Regs.Si = (data >> 9) & 1;
                slot.Regs.Sd = (data >> 8) & 1;
                slot.Regs.Tl = data & 0xff;
                break;
            case 7:
                slot.Regs.Mdl = (data >> 12) & 0xf;
                slot.Regs.Mdxsl = (data >> 6) & 0x3f;
                slot.Regs.Mdysl = data & 0x3f;
                break;
            case 8:
                slot.Regs.Unknown3 = (data >> 15) & 1;
                slot.Regs.Unknown4 = (data >> 10) & 1;
                slot.Regs.Oct = (data >> 11) & 0xf;
                slot.Regs.Fns = data & 0x3ff;
                break;
            case 9:
                slot.Regs.LfoReset = (data >> 15) & 1;
                slot.Regs.Lfof = (data >> 10) & 0x1f;
                slot.Regs.Plfows = (data >> 8) & 3;
                slot.Regs.Plfos = (data >> 5) & 7;
                slot.Regs.Alfows = (data >> 3) & 3;
                slot.Regs.Alfos = data & 7;
                break;
            case 10:
                slot.Regs.Unknown5 = (data >> 7) & 1;
                slot.Regs.Isel = (data >> 3) & 0xf;
                slot.Regs.Imxl = data & 7;
                break;
            case 11:
                slot.Regs.Disdl = (data >> 13) & 7;
                slot.Regs.Dipan = (data >> 8) & 0x1f;
                CalculatePanGains(slot.Regs.Disdl, slot.Regs.Dipan,
                    out _panGains[slotNum].DirectGainLeft, out _panGains[slotNum].DirectGainRight);
                slot.Regs.Efsdl = (data >> 5) & 7;
                slot.Regs.Efpan = data & 0x1f;
                CalculatePanGains(slot.Regs.Efsdl, slot.Regs.Efpan,
                    out _panGains[slotNum].EffectGainLeft, out _panGains[slotNum].EffectGainRight);
                break;
            default:
                break;
            }
        }
    }

    private ushort ReadPipelineSlotWord(uint addr)
    {
        unchecked
        {
            int slotNum = (int)((addr >> SoundSlotRegisterAddressBits) & SoundSlotMask);
            Slot slot = _slots[slotNum];
            uint offset = addr - SoundSlotRegisterBytes * (uint)slotNum;
            int data = 0;

            switch (offset >> 1)
            {
            case 0:

                data |= slot.Regs.Kb << 11;
                data |= slot.Regs.Sbctl << 9;
                data |= slot.Regs.Ssctl << 7;
                data |= slot.Regs.Lpctl << 5;
                data |= slot.Regs.Pcm8b << 4;
                data |= (slot.Regs.Sa >> 16) & 0xf;
                break;
            case 1:
                data = slot.Regs.Sa & 0xffff;
                break;
            case 2:
                data = slot.Regs.Lsa;
                break;
            case 3:
                data = slot.Regs.Lea;
                break;
            case 4:
                data |= slot.Regs.D2r << 11;
                data |= slot.Regs.D1r << 6;
                data |= slot.Regs.Hold << 5;
                data |= slot.Regs.Ar;
                break;
            case 5:
                data |= slot.Regs.Unknown1 << 15;
                data |= slot.Regs.Ls << 14;
                data |= slot.Regs.Krs << 10;
                data |= slot.Regs.Dl << 5;
                data |= slot.Regs.Rr;
                break;
            case 6:
                data |= slot.Regs.Unknown2 << 10;
                data |= slot.Regs.Si << 9;
                data |= slot.Regs.Sd << 8;
                data |= slot.Regs.Tl;
                break;
            case 7:
                data |= slot.Regs.Mdl << 12;
                data |= slot.Regs.Mdxsl << 6;
                data |= slot.Regs.Mdysl;
                break;
            case 8:
                data |= slot.Regs.Unknown3 << 15;
                data |= slot.Regs.Oct << 11;
                data |= slot.Regs.Unknown4 << 10;
                data |= slot.Regs.Fns;
                break;
            case 9:
                data |= slot.Regs.LfoReset << 15;
                data |= slot.Regs.Lfof << 10;
                data |= slot.Regs.Plfows << 8;
                data |= slot.Regs.Plfos << 5;
                data |= slot.Regs.Alfows << 3;
                data |= slot.Regs.Alfos;
                break;
            case 10:
                data |= slot.Regs.Unknown5 << 7;
                data |= slot.Regs.Isel << 3;
                data |= slot.Regs.Imxl;
                break;
            case 11:
                data |= slot.Regs.Disdl << 13;
                data |= slot.Regs.Dipan << 8;
                data |= slot.Regs.Efsdl << 5;
                data |= slot.Regs.Efpan;
                break;
            }
            return (ushort)data;
        }
    }

}
