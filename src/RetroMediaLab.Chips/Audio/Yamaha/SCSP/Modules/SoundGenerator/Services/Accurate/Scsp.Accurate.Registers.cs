using System.Numerics;

namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    internal sealed partial class Accurate
    {
        internal ushort ReadStackWord(uint address) => _soundStack[(address & 0x7F) >> 1];
        internal byte ReadStackByte(uint address) => unchecked((byte)(ReadStackWord(address) >> ((int)((address & 1) ^ 1) * 8)));
        internal void WriteStackWord(uint address, ushort value) => _soundStack[(address & 0x7F) >> 1] = value;
        internal void WriteStackByte(uint address, byte value)
        {
            int shift = (int)((address & 1) ^ 1) * 8;
            WriteStackWord(address, (ushort)((ReadStackWord(address) & ~(255 << shift)) | (value << shift)));
        }


        internal ushort ReadSlotWord(uint address) => _slotRegisters[(address >> 5) & 31, (address >> 1) & 15];
        internal byte ReadSlotByte(uint address) => unchecked((byte)(ReadSlotWord(address) >> ((int)((address & 1) ^ 1) * 8)));

        internal void WriteSlotByte(uint address, byte value)
        {
            int shift = (int)((address & 1) ^ 1) * 8;
            ushort word = (ushort)((ReadSlotWord(address) & ~(255 << shift)) | (value << shift));
            WriteSlotWord(address, word);
        }

        internal void WriteSlotWord(uint address, ushort value)
        {
            unchecked
            {
                int index = (int)((address >> 5) & 31);
                int reg = (int)((address >> 1) & 15);
                Slot slot = _slots[index];
                ref ushort data = ref _slotRegisters[index, reg];
                data = value;
                switch (reg)
                {
                    case 0:
                        _keyExecute |= (data & 0x1000) != 0;
                        data &= 0x0FFF;
                        slot.KeyBit = ((data >> 11) & 1) != 0;
                        slot.SBXOR = SourceBitXorTable[(data >> 9) & 3];
                        slot.SourceControl = (byte)((data >> 7) & 3);
                        slot.LoopMode = (byte)((data >> 5) & 3);
                        slot.WF8Bit = ((data >> 4) & 1) != 0;
                        slot.StartAddr = (slot.StartAddr & 0xFFFF) | ((uint)(data & 15) << 16);
                        break;
                    case 1: slot.StartAddr = (slot.StartAddr & ~0xFFFFu) | data; break;
                    case 2: slot.LoopStart = data; break;
                    case 3: slot.LoopEnd = data; RecalcShortWaveMask(slot); break;
                    case 4:
                        slot.EnvRates[(int)EnvelopePhase.Attack] = (byte)(data & 31);
                        slot.AttackHold = ((data >> 5) & 1) != 0;
                        slot.EnvRates[(int)EnvelopePhase.Decay1] = (byte)((data >> 6) & 31);
                        slot.EnvRates[(int)EnvelopePhase.Decay2] = (byte)((data >> 11) & 31);
                        break;
                    case 5:
                        slot.EnvRates[(int)EnvelopePhase.Release] = (byte)(data & 31);
                        slot.DecayLevel = (byte)((data >> 5) & 31);
                        slot.KRS = (byte)((data >> 10) & 15);
                        slot.AttackLoopLink = ((data >> 14) & 1) != 0;
                        slot.EGBypass = ((data >> 15) & 1) != 0;
                        break;
                    case 6:
                        data &= 0x0FFF;
                        slot.TotalLevel = (byte)data;
                        slot.SoundDirect = ((data >> 8) & 1) != 0;
                        slot.StackWriteInhibit = ((data >> 9) & 1) != 0;
                        break;
                    case 7:
                        slot.ModInputY = (byte)(data & 63);
                        slot.ModInputX = (byte)((data >> 6) & 63);
                        slot.ModLevel = (byte)((data >> 12) & 15);
                        break;
                    case 8:
                        slot.FreqNum = (ushort)(data & 0x7FF);
                        slot.Octave = (byte)((data >> 11) & 15);
                        slot.ShortWave = ((data >> 15) & 1) != 0;
                        RecalcShortWaveMask(slot);
                        break;
                    case 9:
                        slot.ALFOModLevel = (byte)(data & 7);
                        slot.ALFOWaveform = (LfoWaveform)((data >> 3) & 3);
                        slot.PLFOModLevel = (byte)((data >> 5) & 7);
                        slot.PLFOWaveform = (LfoWaveform)((data >> 8) & 3);
                        slot.LFOFreq = (byte)((data >> 10) & 31);
                        slot.LFOReset = ((data >> 15) & 1) != 0;
                        break;
                    case 10:
                        data &= 0x00FF;
                        slot.ToDSPLevel = (byte)(data & 7);
                        slot.ToDSPSelect = (byte)((data >> 3) & 15);
                        break;
                    case 11:
                        Pan(slot.DirectVolume, (uint)((data >> 13) & 7), (uint)((data >> 8) & 31));
                        Pan(slot.EffectVolume, (uint)((data >> 5) & 7), (uint)(data & 31));
                        break;
                    default: data = 0; break;
                }
            }
        }

        private static void Pan(short[] output, uint level, uint pan)
        {
            bool which = (pan & 16) != 0;
            uint baseValue = 0x80u << (int)level;
            if (level == 0) baseValue = 0;
            uint panValue = baseValue >> (int)((pan & 15) >> 1);
            if ((pan & 1) != 0) panValue -= panValue >> 2;
            if ((pan & 15) == 15) panValue = 0;
            output[which ? 1 : 0] = (short)panValue;
            output[which ? 0 : 1] = (short)baseValue;
        }
        private static void RecalcShortWaveMask(Slot slot)
        {
            uint level = (uint)(slot.LoopEnd & ShortWaveLevelMask);
            slot.ShortWaveMask = uint.MaxValue;
            if (slot.ShortWave && level != 0)
                slot.ShortWaveMask = (1u << BitOperations.TrailingZeroCount(level)) - 1;
        }
    }
}
