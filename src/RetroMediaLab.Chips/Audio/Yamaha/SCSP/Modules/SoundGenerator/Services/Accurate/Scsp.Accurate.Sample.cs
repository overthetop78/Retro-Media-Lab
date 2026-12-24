using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    internal sealed partial class Accurate
    {
        internal void RunSample(int ringBase, int ringLength, short externalLeft, short externalRight,
            int monitorSlot, out short outputLeft, out short outputRight)
        {
            unchecked
            {
                uint sampleCounter = _globalCounter >> 5;
                uint counterXc = (sampleCounter ^ (sampleCounter - 1)) & (sampleCounter ^ 1);
                int left = 0, right = 0;

                // The common SCSP has already clocked MIDI/timers for this sample.
                // Voice sends below belong to the NEXT execution of the shared DSP.
                _dsp.SetExternalInputs((uint)externalLeft, (uint)externalRight);
                _dsp.SetRblRbp((uint)ringLength, (uint)ringBase);
                _dsp.Execute();

                for (int i = 0; i < SoundSlotCount; i++)
                {
                    Slot slot = _slots[i];
                    slot.WFAllowAccess &= slot.EnvLevel < 0x3C0 || slot.EGBypass;
                    uint keyScale = slot.KRS == 15 ? 0u
                        : (uint)Math.Clamp(slot.KRS + (slot.Octave ^ 8) - 8, 0, 15);
                    RunEnvelope(slot, keyScale, sampleCounter, counterXc);
                    if (_keyExecute && (slot.EnvPhase == EnvelopePhase.Release) == slot.KeyBit)
                    {
                        if (slot.KeyBit)
                        {
                            slot.PhaseWhacker = 0;
                            slot.CurrentAddr = 0;
                            slot.InLoop = false;
                            slot.LoopSub = false;
                            slot.WFAllowAccess = true;
                            slot.EnvPhase = EnvelopePhase.Attack;
                            slot.EnvLevel = slot.EnvRates[(int)EnvelopePhase.Attack] + keyScale >= EnvelopeRateCount ? 0u : 0x280u;
                        }
                        else slot.EnvPhase = EnvelopePhase.Release;
                    }
                    if (!slot.InLoop)
                    {
                        if ((ushort)(slot.CurrentAddr + 1) > slot.LoopStart)
                        {
                            if (slot.LoopMode == 2)
                            {
                                slot.CurrentAddr = (ushort)(slot.CurrentAddr - (slot.LoopStart + slot.LoopEnd));
                                slot.LoopSub = true;
                            }
                            slot.InLoop = true;
                        }
                    }
                    else
                    {
                        ushort current = (ushort)(1 + (slot.LoopSub ? ~slot.CurrentAddr : slot.CurrentAddr));
                        ushort compare = slot.LoopSub && (slot.LoopMode & 2) != 0 ? slot.LoopStart : slot.LoopEnd;
                        if (slot.LoopSub ^ (current > compare))
                        {
                            if (slot.LoopMode == 0) slot.WFAllowAccess = false;
                            if (slot.LoopMode == 3)
                            {
                                slot.LoopSub = !slot.LoopSub;
                                slot.CurrentAddr = slot.LoopSub
                                    ? (ushort)(slot.CurrentAddr - (slot.LoopEnd << 1))
                                    : (ushort)(slot.CurrentAddr + (slot.LoopStart << 1));
                            }
                            else
                            {
                                slot.CurrentAddr = slot.LoopSub && (slot.LoopMode & 2) == 0
                                    ? (ushort)(slot.CurrentAddr + slot.LoopEnd - slot.LoopStart)
                                    : (ushort)(slot.CurrentAddr + slot.LoopStart - slot.LoopEnd);
                            }
                        }
                    }
                }

                for (int i = 0; i < SoundSlotCount; i++)
                {
                    Slot slot = _slots[i];
                    uint monitor = 0;
                    ushort sample = slot.SourceControl == 1 ? (ushort)(_lfsr << 8) : (ushort)0;
                    sample ^= slot.SBXOR;
                    if (slot.WFAllowAccess)
                    {
                        uint phase = slot.PhaseWhacker;
                        ushort address = slot.CurrentAddr;
                        if (slot.LoopSub) { phase = ~phase; address = (ushort)~address; }
                        monitor |= (uint)(address >> 12) << 7;
                        if (slot.SourceControl == 0)
                        {
                            Slot next = _slots[(i + 1) & (SoundSlotCount - 1)];
                            int x = (short)_soundStack[(_globalCounter + slot.ModInputX) & (SoundStackCount - 1)];
                            int y = (short)_soundStack[(_globalCounter + slot.ModInputY) & (SoundStackCount - 1)];
                            uint modulation = (uint)(((x + y) << 6) >> (16 - slot.ModLevel)) & ~1u;
                            if (slot.ModLevel <= 4) modulation = 0;
                            uint fraction = modulation + ((phase >> 8) & 63);
                            uint nextFraction = modulation + (((next.PhaseWhacker >> 8) ^ (next.LoopSub ? 63u : 0u)) & 63);
                            uint mod0 = (uint)((int)((fraction >> 6) << 21) >> 21);
                            uint mod1 = (uint)((int)((nextFraction >> 6) << 21) >> 21);
                            fraction &= 63;
                            short sample0, sample1;
                            if (slot.WF8Bit)
                            {
                                uint address0 = (slot.StartAddr + ((mod0 + (ushort)(address + 0)) & slot.ShortWaveMask)) & 0xFFFFF;
                                uint address1 = (slot.StartAddr + ((mod1 + (ushort)(address + 1)) & slot.ShortWaveMask)) & 0xFFFFF;
                                sample0 = (short)(ReadByte(address0) << 8);
                                sample1 = (short)(ReadByte(address1) << 8);
                            }
                            else
                            {
                                uint address0 = ((slot.StartAddr >> 1) + ((mod0 + (ushort)(address + 0)) & slot.ShortWaveMask)) & 0x7FFFF;
                                uint address1 = ((slot.StartAddr >> 1) + ((mod1 + (ushort)(address + 1)) & slot.ShortWaveMask)) & 0x7FFFF;
                                sample0 = (short)ReadWord(address0);
                                sample1 = (short)ReadWord(address1);
                            }
                            sample0 = (short)(sample0 ^ slot.SBXOR);
                            sample1 = (short)(sample1 ^ slot.SBXOR);
                            sample = (ushort)((sample0 * (64 - (int)fraction) + sample1 * (int)fraction) >> 6);
                        }
                        // Preserve Mednafen's documented slot 31->0 reverse-FM limitation.
                        slot.PhaseWhacker += (uint)(((0x400 ^ slot.FreqNum) + (slot.PLFOModLevel == 0 ? 0 : GetPitchLfo(slot))) << (slot.Octave ^ 8) >> 4);
                        slot.CurrentAddr = (ushort)(slot.CurrentAddr + (slot.PhaseWhacker >> 14));
                        slot.PhaseWhacker &= (1u << 14) - 1;
                    }

                    RunLfo(slot);
                    _lfsr = (_lfsr >> 1) | (((_lfsr >> 5) ^ _lfsr) & 1u) << 16;
                    int level = (slot.EnvPhase == EnvelopePhase.Attack && slot.AttackHold) || slot.EGBypass ? 0 : (int)slot.EnvLevel;
                    monitor |= (uint)(((int)slot.EnvPhase << 5) | (level >> 5));
                    if (!slot.SoundDirect)
                    {
                        level += slot.TotalLevel << 2;
                        level += slot.ALFOModLevel == 0 ? (byte)0 : GetAmplitudeLfo(slot);
                        if (level > EnvelopeMaximum) level = EnvelopeMaximum;
                        sample = (ushort)(((short)sample * ((level & 63) ^ 127)) >> ((level >> 6) + 7));
                    }

                    uint delayed = _globalCounter - (uint)SoundStackDelayCount;
                    if (!_slots[delayed & (SoundSlotCount - 1)].StackWriteInhibit)
                        _soundStack[delayed & (SoundStackCount - 1)] = _soundStackDelayer[3];
                    _soundStackDelayer[3] = _soundStackDelayer[2];
                    _soundStackDelayer[2] = _soundStackDelayer[1];
                    _soundStackDelayer[1] = _soundStackDelayer[0];
                    _soundStackDelayer[0] = sample;
                    if (monitorSlot == i) _monitorData = (ushort)monitor;
                    if (slot.ToDSPLevel != 0)
                        _dsp.AccumulateMix20(slot.ToDSPSelect, ((uint)(short)sample << 4) >> (7 - slot.ToDSPLevel));
                    left += ((short)sample * slot.DirectVolume[0]) >> 14;
                    right += ((short)sample * slot.DirectVolume[1]) >> 14;
                    ushort effect = (i & 16) != 0
                        ? (i & 14) != 0 ? (ushort)0 : (ushort)((i & 1) == 0 ? externalLeft : externalRight)
                        : (ushort)_dsp.GetEffectOut(i);
                    left += ((short)effect * slot.EffectVolume[0]) >> 14;
                    right += ((short)effect * slot.EffectVolume[1]) >> 14;
                    _globalCounter++;
                }
                _keyExecute = false;
                left = (left * _masterVolume) >> 8;
                right = (right * _masterVolume) >> 8;
                left = Math.Clamp(left, short.MinValue, short.MaxValue);
                right = Math.Clamp(right, short.MinValue, short.MaxValue);
                // This API feeds a PCM16 sink. Mednafen's DAC18 extension adds
                // two zero bits; normalizing that 18-bit value back to PCM16
                // yields these clamped values, without a wrapping short cast.
                outputLeft = (short)left;
                outputRight = (short)right;
            }
        }
        // Mednafen's upper half is a zero-filled dummy allocation, not physical RAM.
        private byte ReadByte(uint address)
        {
            uint index = address ^ 1u;
            return index < _ram.Length ? _ram.Span[(int)index] : (byte)0;
        }

        private ushort ReadWord(uint index)
        {
            Span<ushort> words = MemoryMarshal.Cast<byte, ushort>(_ram.Span);
            return index < words.Length ? words[(int)index] : (ushort)0;
        }
    }
}
