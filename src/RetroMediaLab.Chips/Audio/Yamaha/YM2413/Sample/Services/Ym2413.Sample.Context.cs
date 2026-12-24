using System.IO;
using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Audio.Yamaha.YM2413;

public sealed partial class Ym2413
{
    public sealed partial class Sample
    {
        private static void WriteOperatorState(OperatorState value, Span<byte> state)
        {
            BinaryPrimitives.WriteUInt32LittleEndian(state.Slice(0), value.ar);
            BinaryPrimitives.WriteUInt32LittleEndian(state.Slice(4), value.dr);
            BinaryPrimitives.WriteUInt32LittleEndian(state.Slice(8), value.rr);
            state[12] = unchecked((byte)value.KSR);
            state[13] = unchecked((byte)value.ksl);
            state[14] = unchecked((byte)value.ksr);
            state[15] = unchecked((byte)value.mul);
            BinaryPrimitives.WriteUInt32LittleEndian(state.Slice(16), value.phase);
            BinaryPrimitives.WriteUInt32LittleEndian(state.Slice(20), value.freq);
            state[24] = unchecked((byte)value.fb_shift);
            for (int i = 0; i < FeedbackHistoryCount; i++)
            {
                BinaryPrimitives.WriteInt32LittleEndian(state.Slice(28 + i * 4), value.FeedbackHistory[i]);
            }
            state[36] = unchecked((byte)value.eg_type);
            state[37] = unchecked((byte)value.state);
            BinaryPrimitives.WriteUInt32LittleEndian(state.Slice(40), value.TL);
            BinaryPrimitives.WriteInt32LittleEndian(state.Slice(44), value.TLL);
            BinaryPrimitives.WriteInt32LittleEndian(state.Slice(48), value.volume);
            BinaryPrimitives.WriteUInt32LittleEndian(state.Slice(52), value.sl);
            state[56] = unchecked((byte)value.eg_sh_dp);
            state[57] = unchecked((byte)value.eg_sel_dp);
            state[58] = unchecked((byte)value.eg_sh_ar);
            BinaryPrimitives.WriteUInt16LittleEndian(state.Slice(60), value.eg_sel_ar);
            state[62] = unchecked((byte)value.eg_sh_dr);
            state[63] = unchecked((byte)value.eg_sel_dr);
            state[64] = unchecked((byte)value.eg_sh_rr);
            state[65] = unchecked((byte)value.eg_sel_rr);
            state[66] = unchecked((byte)value.eg_sh_rs);
            state[67] = unchecked((byte)value.eg_sel_rs);
            BinaryPrimitives.WriteUInt32LittleEndian(state.Slice(68), value.key);
            BinaryPrimitives.WriteUInt32LittleEndian(state.Slice(72), value.AMmask);
            state[76] = unchecked((byte)value.vib);
            BinaryPrimitives.WriteUInt32LittleEndian(state.Slice(80), value.wavetable);
        }
        private static void ReadOperatorState(OperatorState value, ReadOnlySpan<byte> state)
        {
            value.ar = BinaryPrimitives.ReadUInt32LittleEndian(state.Slice(0));
            value.dr = BinaryPrimitives.ReadUInt32LittleEndian(state.Slice(4));
            value.rr = BinaryPrimitives.ReadUInt32LittleEndian(state.Slice(8));
            value.KSR = unchecked((byte)state[12]);
            value.ksl = unchecked((byte)state[13]);
            value.ksr = unchecked((byte)state[14]);
            value.mul = unchecked((byte)state[15]);
            value.phase = BinaryPrimitives.ReadUInt32LittleEndian(state.Slice(16));
            value.freq = BinaryPrimitives.ReadUInt32LittleEndian(state.Slice(20));
            value.fb_shift = unchecked((byte)state[24]);
            for (int i = 0; i < FeedbackHistoryCount; i++)
            {
                value.FeedbackHistory[i] = BinaryPrimitives.ReadInt32LittleEndian(state.Slice(28 + i * 4));
            }
            value.eg_type = unchecked((byte)state[36]);
            value.state = unchecked((byte)state[37]);
            value.TL = BinaryPrimitives.ReadUInt32LittleEndian(state.Slice(40));
            value.TLL = BinaryPrimitives.ReadInt32LittleEndian(state.Slice(44));
            value.volume = BinaryPrimitives.ReadInt32LittleEndian(state.Slice(48));
            value.sl = BinaryPrimitives.ReadUInt32LittleEndian(state.Slice(52));
            value.eg_sh_dp = unchecked((byte)state[56]);
            value.eg_sel_dp = unchecked((byte)state[57]);
            value.eg_sh_ar = unchecked((byte)state[58]);
            value.eg_sel_ar = BinaryPrimitives.ReadUInt16LittleEndian(state.Slice(60));
            value.eg_sh_dr = unchecked((byte)state[62]);
            value.eg_sel_dr = unchecked((byte)state[63]);
            value.eg_sh_rr = unchecked((byte)state[64]);
            value.eg_sel_rr = unchecked((byte)state[65]);
            value.eg_sh_rs = unchecked((byte)state[66]);
            value.eg_sel_rs = unchecked((byte)state[67]);
            value.key = BinaryPrimitives.ReadUInt32LittleEndian(state.Slice(68));
            value.AMmask = BinaryPrimitives.ReadUInt32LittleEndian(state.Slice(72));
            value.vib = unchecked((byte)state[76]);
            value.wavetable = BinaryPrimitives.ReadUInt32LittleEndian(state.Slice(80));
        }
        private static void WriteChannelState(ChannelState value, Span<byte> state)
        {
            for (int i = 0; i < OperatorsPerChannel; i++)
            {
                WriteOperatorState(value.Operators[i], state.Slice(i * OperatorContextSize, OperatorContextSize));
            }
            BinaryPrimitives.WriteUInt32LittleEndian(state.Slice(168), value.block_fnum);
            BinaryPrimitives.WriteUInt32LittleEndian(state.Slice(172), value.fc);
            BinaryPrimitives.WriteUInt32LittleEndian(state.Slice(176), value.ksl_base);
            state[180] = unchecked((byte)value.kcode);
            state[181] = unchecked((byte)value.sus);
        }
        private static void ReadChannelState(ChannelState value, ReadOnlySpan<byte> state)
        {
            for (int i = 0; i < OperatorsPerChannel; i++)
            {
                ReadOperatorState(value.Operators[i], state.Slice(i * OperatorContextSize, OperatorContextSize));
            }
            value.block_fnum = BinaryPrimitives.ReadUInt32LittleEndian(state.Slice(168));
            value.fc = BinaryPrimitives.ReadUInt32LittleEndian(state.Slice(172));
            value.ksl_base = BinaryPrimitives.ReadUInt32LittleEndian(state.Slice(176));
            value.kcode = unchecked((byte)state[180]);
            value.sus = unchecked((byte)state[181]);
        }
        private static void WriteStateContext(State value, Span<byte> state)
        {
            for (int i = 0; i < SampleChannelCount; i++)
            {
                WriteChannelState(value.Channels[i], state.Slice(i * ChannelContextSize, ChannelContextSize));
            }
            for (int i = 0; i < SampleChannelCount; i++)
            {
                state[1656 + i * 1] = unchecked((byte)value.instvol_r[i]);
            }
            BinaryPrimitives.WriteUInt32LittleEndian(state.Slice(1668), value.eg_cnt);
            BinaryPrimitives.WriteUInt32LittleEndian(state.Slice(1672), value.eg_timer);
            BinaryPrimitives.WriteUInt32LittleEndian(state.Slice(1676), value.eg_timer_add);
            BinaryPrimitives.WriteUInt32LittleEndian(state.Slice(1680), value.eg_timer_overflow);
            state[1684] = unchecked((byte)value.rhythm);
            BinaryPrimitives.WriteUInt32LittleEndian(state.Slice(1688), value.lfo_am_cnt);
            BinaryPrimitives.WriteUInt32LittleEndian(state.Slice(1692), value.lfo_am_inc);
            BinaryPrimitives.WriteUInt32LittleEndian(state.Slice(1696), value.lfo_pm_cnt);
            BinaryPrimitives.WriteUInt32LittleEndian(state.Slice(1700), value.lfo_pm_inc);
            BinaryPrimitives.WriteUInt32LittleEndian(state.Slice(1704), value.noise_rng);
            BinaryPrimitives.WriteUInt32LittleEndian(state.Slice(1708), value.noise_p);
            BinaryPrimitives.WriteUInt32LittleEndian(state.Slice(1712), value.noise_f);
            for (int i = 0; i < InstrumentRom.Length; i++)
            {
                state[1716 + i * 1] = unchecked((byte)value.inst_tab[i]);
            }
            for (int i = 0; i < CanonicalFrequencyTableCount; i++)
            {
                BinaryPrimitives.WriteUInt32LittleEndian(state.Slice(CanonicalFrequencyTableOffset + i * sizeof(uint)), (uint)i << CanonicalFrequencyFractionBits);
            }
            state[5964] = unchecked((byte)value.address);
            // Byte 5965 is reserved; the FM enable latch belongs to the machine.
        }
        private static void ReadStateContext(State value, ReadOnlySpan<byte> state)
        {
            for (int i = 0; i < SampleChannelCount; i++)
            {
                ReadChannelState(value.Channels[i], state.Slice(i * ChannelContextSize, ChannelContextSize));
            }
            for (int i = 0; i < SampleChannelCount; i++)
            {
                value.instvol_r[i] = unchecked((byte)state[1656 + i * 1]);
            }
            value.eg_cnt = BinaryPrimitives.ReadUInt32LittleEndian(state.Slice(1668));
            value.eg_timer = BinaryPrimitives.ReadUInt32LittleEndian(state.Slice(1672));
            value.eg_timer_add = BinaryPrimitives.ReadUInt32LittleEndian(state.Slice(1676));
            value.eg_timer_overflow = BinaryPrimitives.ReadUInt32LittleEndian(state.Slice(1680));
            value.rhythm = unchecked((byte)state[1684]);
            value.lfo_am_cnt = BinaryPrimitives.ReadUInt32LittleEndian(state.Slice(1688));
            value.lfo_am_inc = BinaryPrimitives.ReadUInt32LittleEndian(state.Slice(1692));
            value.lfo_pm_cnt = BinaryPrimitives.ReadUInt32LittleEndian(state.Slice(1696));
            value.lfo_pm_inc = BinaryPrimitives.ReadUInt32LittleEndian(state.Slice(1700));
            value.noise_rng = BinaryPrimitives.ReadUInt32LittleEndian(state.Slice(1704));
            value.noise_p = BinaryPrimitives.ReadUInt32LittleEndian(state.Slice(1708));
            value.noise_f = BinaryPrimitives.ReadUInt32LittleEndian(state.Slice(1712));
            for (int i = 0; i < InstrumentRom.Length; i++)
            {
                value.inst_tab[i] = unchecked((byte)state[1716 + i * 1]);
            }
            // Bytes 1868..5963 retain the old frequency-table layout. Synthesis
            // computes the canonical values directly and ignores this legacy region.
            value.address = unchecked((byte)state[5964]);

        }
        public int SaveContext(Span<byte> state)
        {
            if (state.Length < ContextSize) throw new ArgumentException(null, nameof(state));
            state[..ContextSize].Clear();
            WriteStateContext(_state, state);
            return ContextSize;
        }
        private static void ValidateContext(ReadOnlySpan<byte> state)
        {
            // These increments are fixed by InitializeTimingState, not configurable clocks.
            if (BinaryPrimitives.ReadUInt32LittleEndian(state[1672..]) >= (1u << 16) ||
                BinaryPrimitives.ReadUInt32LittleEndian(state[1676..]) != (1u << 16) ||
                BinaryPrimitives.ReadUInt32LittleEndian(state[1680..]) != (1u << 16) ||
                BinaryPrimitives.ReadUInt32LittleEndian(state[1688..]) >= LfoAmplitudePeriod ||
                BinaryPrimitives.ReadUInt32LittleEndian(state[1692..]) != LfoAmplitudeIncrement ||
                BinaryPrimitives.ReadUInt32LittleEndian(state[1700..]) != LfoPhaseIncrement ||
                BinaryPrimitives.ReadUInt32LittleEndian(state[1708..]) >= NoiseIncrement ||
                BinaryPrimitives.ReadUInt32LittleEndian(state[1712..]) != NoiseIncrement)
                throw new InvalidDataException();

            for (int channel = 0; channel < SampleChannelCount; channel++)
            {
                ReadOnlySpan<byte> channelState = state.Slice(channel * ChannelContextSize, ChannelContextSize);
                if (BinaryPrimitives.ReadUInt32LittleEndian(channelState[168..]) > 0xfff ||
                    channelState[180] > 15)
                    throw new InvalidDataException();
                for (int slot = 0; slot < OperatorsPerChannel; slot++)
                {
                    ReadOnlySpan<byte> op = channelState.Slice(slot * OperatorContextSize, OperatorContextSize);
                    uint ksr = op[14];
                    uint wave = BinaryPrimitives.ReadUInt32LittleEndian(op[80..]);
                    int volume = BinaryPrimitives.ReadInt32LittleEndian(op[48..]);
                    if (ksr > 15 || op[37] > (byte)EnvelopePhase.Damp || volume < 0 || volume > EnvelopeMaximum ||
                        (wave != 0 && wave != 1024) || op[12] > 31 || op[13] > 31 ||
                        op[24] > 31 || op[56] > 31 || op[58] > 31 ||
                        op[62] > 31 || op[64] > 31 || op[66] > 31 ||
                        BinaryPrimitives.ReadUInt32LittleEndian(op) >= (uint)EnvelopeRateSelectTable.Length - ksr ||
                        BinaryPrimitives.ReadUInt32LittleEndian(op[4..]) >= (uint)EnvelopeRateSelectTable.Length - ksr ||
                        BinaryPrimitives.ReadUInt32LittleEndian(op[8..]) >= (uint)EnvelopeRateSelectTable.Length - ksr ||
                        ksr >= (uint)EnvelopeRateSelectTable.Length ||
                        op[57] + 15 >= EnvelopeIncrementTable.Length ||
                        BinaryPrimitives.ReadUInt16LittleEndian(op[60..]) + 15 >= EnvelopeAttackMultiplierTable.Length ||
                        op[63] + 15 >= EnvelopeIncrementTable.Length || op[65] + 15 >= EnvelopeIncrementTable.Length ||
                        op[67] + 15 >= EnvelopeIncrementTable.Length)
                        throw new InvalidDataException();
                }
            }
        }
        public int LoadContext(ReadOnlySpan<byte> state)
        {
            if (state.Length < ContextSize) throw new ArgumentException(null, nameof(state));
            ValidateContext(state);
            ReadStateContext(_state, state);
            return ContextSize;
        }
    }
}
