using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Audio.Yamaha.YM2612;

public sealed partial class Ym2612
{
    private static void WriteOperatorContext(OperatorState value, Span<byte> state)
    {
        state[ContextLayout.Operator.KeyScaleRate] = unchecked((byte)value.KSR);
        BinaryPrimitives.WriteUInt32LittleEndian(state.Slice(ContextLayout.Operator.AttackRate), value.ar);
        BinaryPrimitives.WriteUInt32LittleEndian(state.Slice(ContextLayout.Operator.DecayRate), value.d1r);
        BinaryPrimitives.WriteUInt32LittleEndian(state.Slice(ContextLayout.Operator.SustainRate), value.d2r);
        BinaryPrimitives.WriteUInt32LittleEndian(state.Slice(ContextLayout.Operator.ReleaseRate), value.rr);
        state[ContextLayout.Operator.EffectiveKeyScaleRate] = unchecked((byte)value.ksr);
        BinaryPrimitives.WriteUInt32LittleEndian(state.Slice(ContextLayout.Operator.Multiplier), value.mul);
        BinaryPrimitives.WriteUInt32LittleEndian(state.Slice(ContextLayout.Operator.Phase), value.phase);
        BinaryPrimitives.WriteInt32LittleEndian(state.Slice(ContextLayout.Operator.PhaseIncrement), value.Incr);
        state[ContextLayout.Operator.EnvelopePhase] = unchecked((byte)value.state);
        BinaryPrimitives.WriteUInt32LittleEndian(state.Slice(ContextLayout.Operator.TotalLevel), value.tl);
        BinaryPrimitives.WriteInt32LittleEndian(state.Slice(ContextLayout.Operator.EnvelopeVolume), value.volume);
        BinaryPrimitives.WriteUInt32LittleEndian(state.Slice(ContextLayout.Operator.SustainLevel), value.sl);
        BinaryPrimitives.WriteUInt32LittleEndian(state.Slice(ContextLayout.Operator.OutputVolume), value.vol_out);
        state[ContextLayout.Operator.AttackShift] = unchecked((byte)value.eg_sh_ar);
        state[ContextLayout.Operator.AttackSelect] = unchecked((byte)value.eg_sel_ar);
        state[ContextLayout.Operator.DecayShift] = unchecked((byte)value.eg_sh_d1r);
        state[ContextLayout.Operator.DecaySelect] = unchecked((byte)value.eg_sel_d1r);
        state[ContextLayout.Operator.SustainShift] = unchecked((byte)value.eg_sh_d2r);
        state[ContextLayout.Operator.SustainSelect] = unchecked((byte)value.eg_sel_d2r);
        state[ContextLayout.Operator.ReleaseShift] = unchecked((byte)value.eg_sh_rr);
        state[ContextLayout.Operator.ReleaseSelect] = unchecked((byte)value.eg_sel_rr);
        state[ContextLayout.Operator.SsgMode] = unchecked((byte)value.ssg);
        state[ContextLayout.Operator.SsgInversion] = unchecked((byte)value.ssgn);
        state[ContextLayout.Operator.Key] = unchecked((byte)value.key);
        BinaryPrimitives.WriteUInt32LittleEndian(state.Slice(ContextLayout.Operator.AmplitudeMask), value.AMmask);
    }
    private static void ReadOperatorContext(OperatorState value, ReadOnlySpan<byte> state)
    {
        value.KSR = unchecked((byte)state[ContextLayout.Operator.KeyScaleRate]);
        value.ar = BinaryPrimitives.ReadUInt32LittleEndian(state.Slice(ContextLayout.Operator.AttackRate));
        value.d1r = BinaryPrimitives.ReadUInt32LittleEndian(state.Slice(ContextLayout.Operator.DecayRate));
        value.d2r = BinaryPrimitives.ReadUInt32LittleEndian(state.Slice(ContextLayout.Operator.SustainRate));
        value.rr = BinaryPrimitives.ReadUInt32LittleEndian(state.Slice(ContextLayout.Operator.ReleaseRate));
        value.ksr = unchecked((byte)state[ContextLayout.Operator.EffectiveKeyScaleRate]);
        value.mul = BinaryPrimitives.ReadUInt32LittleEndian(state.Slice(ContextLayout.Operator.Multiplier));
        value.phase = BinaryPrimitives.ReadUInt32LittleEndian(state.Slice(ContextLayout.Operator.Phase));
        value.Incr = BinaryPrimitives.ReadInt32LittleEndian(state.Slice(ContextLayout.Operator.PhaseIncrement));
        value.state = unchecked((byte)state[ContextLayout.Operator.EnvelopePhase]);
        value.tl = BinaryPrimitives.ReadUInt32LittleEndian(state.Slice(ContextLayout.Operator.TotalLevel));
        value.volume = BinaryPrimitives.ReadInt32LittleEndian(state.Slice(ContextLayout.Operator.EnvelopeVolume));
        value.sl = BinaryPrimitives.ReadUInt32LittleEndian(state.Slice(ContextLayout.Operator.SustainLevel));
        value.vol_out = BinaryPrimitives.ReadUInt32LittleEndian(state.Slice(ContextLayout.Operator.OutputVolume));
        value.eg_sh_ar = unchecked((byte)state[ContextLayout.Operator.AttackShift]);
        value.eg_sel_ar = unchecked((byte)state[ContextLayout.Operator.AttackSelect]);
        value.eg_sh_d1r = unchecked((byte)state[ContextLayout.Operator.DecayShift]);
        value.eg_sel_d1r = unchecked((byte)state[ContextLayout.Operator.DecaySelect]);
        value.eg_sh_d2r = unchecked((byte)state[ContextLayout.Operator.SustainShift]);
        value.eg_sel_d2r = unchecked((byte)state[ContextLayout.Operator.SustainSelect]);
        value.eg_sh_rr = unchecked((byte)state[ContextLayout.Operator.ReleaseShift]);
        value.eg_sel_rr = unchecked((byte)state[ContextLayout.Operator.ReleaseSelect]);
        value.ssg = unchecked((byte)state[ContextLayout.Operator.SsgMode]);
        value.ssgn = unchecked((byte)state[ContextLayout.Operator.SsgInversion]);
        value.key = unchecked((byte)state[ContextLayout.Operator.Key]);
        value.AMmask = BinaryPrimitives.ReadUInt32LittleEndian(state.Slice(ContextLayout.Operator.AmplitudeMask));
    }
    private static void WriteChannelContext(ChannelState value, Span<byte> state)
    {
        for (int i = 0; i < OperatorsPerChannel; i++)
        {
            WriteOperatorContext(value.Operators[i], state.Slice(ContextLayout.Channel.Operators + i * ContextLayout.Operator.Size, ContextLayout.Operator.Size));
        }
        state[ContextLayout.Channel.Algorithm] = unchecked((byte)value.ALGO);
        state[ContextLayout.Channel.FeedbackShift] = unchecked((byte)value.FB);
        for (int i = 0; i < FeedbackHistoryCount; i++)
        {
            BinaryPrimitives.WriteInt32LittleEndian(state.Slice(ContextLayout.Channel.FeedbackHistory + i * sizeof(int)), value.FeedbackHistory[i]);
        }
        BinaryPrimitives.WriteInt32LittleEndian(state.Slice(ContextLayout.Channel.DelayedModulation), value.mem_value);
        BinaryPrimitives.WriteInt32LittleEndian(state.Slice(ContextLayout.Channel.PhaseModulationSensitivity), value.pms);
        state[ContextLayout.Channel.AmplitudeModulationShift] = unchecked((byte)value.ams);
        BinaryPrimitives.WriteUInt32LittleEndian(state.Slice(ContextLayout.Channel.Frequency), value.fc);
        state[ContextLayout.Channel.KeyCode] = unchecked((byte)value.kcode);
        BinaryPrimitives.WriteUInt32LittleEndian(state.Slice(ContextLayout.Channel.PackedFrequency), value.block_fnum);
    }
    private static void ReadChannelContext(ChannelState value, ReadOnlySpan<byte> state)
    {
        for (int i = 0; i < OperatorsPerChannel; i++)
        {
            ReadOperatorContext(value.Operators[i], state.Slice(ContextLayout.Channel.Operators + i * ContextLayout.Operator.Size, ContextLayout.Operator.Size));
        }
        value.ALGO = unchecked((byte)state[ContextLayout.Channel.Algorithm]);
        value.FB = unchecked((byte)state[ContextLayout.Channel.FeedbackShift]);
        for (int i = 0; i < FeedbackHistoryCount; i++)
        {
            value.FeedbackHistory[i] = BinaryPrimitives.ReadInt32LittleEndian(state.Slice(ContextLayout.Channel.FeedbackHistory + i * sizeof(int)));
        }
        value.mem_value = BinaryPrimitives.ReadInt32LittleEndian(state.Slice(ContextLayout.Channel.DelayedModulation));
        value.pms = BinaryPrimitives.ReadInt32LittleEndian(state.Slice(ContextLayout.Channel.PhaseModulationSensitivity));
        value.ams = unchecked((byte)state[ContextLayout.Channel.AmplitudeModulationShift]);
        value.fc = BinaryPrimitives.ReadUInt32LittleEndian(state.Slice(ContextLayout.Channel.Frequency));
        value.kcode = unchecked((byte)state[ContextLayout.Channel.KeyCode]);
        value.block_fnum = BinaryPrimitives.ReadUInt32LittleEndian(state.Slice(ContextLayout.Channel.PackedFrequency));
    }
    private static void WriteControlContext(ControlState value, Span<byte> state)
    {
        BinaryPrimitives.WriteUInt16LittleEndian(state.Slice(ContextLayout.Control.Address), value.address);
        state[ContextLayout.Control.Status] = unchecked((byte)value.status);
        BinaryPrimitives.WriteUInt32LittleEndian(state.Slice(ContextLayout.Control.Mode), value.mode);
        state[ContextLayout.Control.FrequencyHigh] = unchecked((byte)value.fn_h);
        BinaryPrimitives.WriteInt32LittleEndian(state.Slice(ContextLayout.Control.TimerA), value.TA);
        BinaryPrimitives.WriteInt32LittleEndian(state.Slice(ContextLayout.Control.TimerAPeriod), value.TAL);
        BinaryPrimitives.WriteInt32LittleEndian(state.Slice(ContextLayout.Control.TimerACounter), value.TAC);
        BinaryPrimitives.WriteInt32LittleEndian(state.Slice(ContextLayout.Control.TimerB), value.TB);
        BinaryPrimitives.WriteInt32LittleEndian(state.Slice(ContextLayout.Control.TimerBPeriod), value.TBL);
        BinaryPrimitives.WriteInt32LittleEndian(state.Slice(ContextLayout.Control.TimerBCounter), value.TBC);
        for (int i = 0; i < ContextLayout.Control.CanonicalDetuneEntryCount; i++)
        {
            BinaryPrimitives.WriteInt32LittleEndian(state.Slice(ContextLayout.Control.Detune + i * sizeof(int)), DetuneTable[i]);
        }
    }
    private static void ReadControlContext(ControlState value, ReadOnlySpan<byte> state)
    {
        value.address = BinaryPrimitives.ReadUInt16LittleEndian(state.Slice(ContextLayout.Control.Address));
        value.status = unchecked((byte)state[ContextLayout.Control.Status]);
        value.mode = BinaryPrimitives.ReadUInt32LittleEndian(state.Slice(ContextLayout.Control.Mode));
        value.fn_h = unchecked((byte)state[ContextLayout.Control.FrequencyHigh]);
        value.TA = BinaryPrimitives.ReadInt32LittleEndian(state.Slice(ContextLayout.Control.TimerA));
        value.TAL = BinaryPrimitives.ReadInt32LittleEndian(state.Slice(ContextLayout.Control.TimerAPeriod));
        value.TAC = BinaryPrimitives.ReadInt32LittleEndian(state.Slice(ContextLayout.Control.TimerACounter));
        value.TB = BinaryPrimitives.ReadInt32LittleEndian(state.Slice(ContextLayout.Control.TimerB));
        value.TBL = BinaryPrimitives.ReadInt32LittleEndian(state.Slice(ContextLayout.Control.TimerBPeriod));
        value.TBC = BinaryPrimitives.ReadInt32LittleEndian(state.Slice(ContextLayout.Control.TimerBCounter));
        // Bytes 36..1059 hold the legacy hardware table; never restore it.
    }
    private static void WriteSpecialChannelContext(SpecialChannelState value, Span<byte> state)
    {
        for (int i = 0; i < SpecialFrequencyCount; i++)
        {
            BinaryPrimitives.WriteUInt32LittleEndian(state.Slice(ContextLayout.SpecialChannel.Frequencies + i * sizeof(uint)), value.fc[i]);
        }
        state[ContextLayout.SpecialChannel.FrequencyHigh] = unchecked((byte)value.fn_h);
        for (int i = 0; i < SpecialFrequencyCount; i++)
        {
            state[ContextLayout.SpecialChannel.KeyCodes + i * 1] = unchecked((byte)value.kcode[i]);
        }
        for (int i = 0; i < SpecialFrequencyCount; i++)
        {
            BinaryPrimitives.WriteUInt32LittleEndian(state.Slice(ContextLayout.SpecialChannel.PackedFrequencies + i * sizeof(uint)), value.block_fnum[i]);
        }
        state[ContextLayout.SpecialChannel.CsmKey] = unchecked((byte)value.key_csm);
    }
    private static void ReadSpecialChannelContext(SpecialChannelState value, ReadOnlySpan<byte> state)
    {
        for (int i = 0; i < SpecialFrequencyCount; i++)
        {
            value.fc[i] = BinaryPrimitives.ReadUInt32LittleEndian(state.Slice(ContextLayout.SpecialChannel.Frequencies + i * sizeof(uint)));
        }
        value.fn_h = unchecked((byte)state[ContextLayout.SpecialChannel.FrequencyHigh]);
        for (int i = 0; i < SpecialFrequencyCount; i++)
        {
            value.kcode[i] = unchecked((byte)state[ContextLayout.SpecialChannel.KeyCodes + i * 1]);
        }
        for (int i = 0; i < SpecialFrequencyCount; i++)
        {
            value.block_fnum[i] = BinaryPrimitives.ReadUInt32LittleEndian(state.Slice(ContextLayout.SpecialChannel.PackedFrequencies + i * sizeof(uint)));
        }
        value.key_csm = unchecked((byte)state[ContextLayout.SpecialChannel.CsmKey]);
    }
    private static void WriteOpnContext(OpnState value, Span<byte> state)
    {
        WriteControlContext(value.Control, state.Slice(ContextLayout.Opn.Control, ContextLayout.Control.Size));
        WriteSpecialChannelContext(value.SL3, state.Slice(ContextLayout.Opn.SpecialChannel, ContextLayout.SpecialChannel.Size));
        for (int i = 0; i < PanningEntryCount; i++)
        {
            BinaryPrimitives.WriteUInt32LittleEndian(state.Slice(ContextLayout.Opn.Pan + i * sizeof(uint)), value.pan[i]);
        }
        BinaryPrimitives.WriteUInt32LittleEndian(state.Slice(ContextLayout.Opn.EnvelopeCounter), value.eg_cnt);
        BinaryPrimitives.WriteUInt32LittleEndian(state.Slice(ContextLayout.Opn.EnvelopeTimer), value.eg_timer);
        state[ContextLayout.Opn.LfoCounter] = unchecked((byte)value.lfo_cnt);
        BinaryPrimitives.WriteUInt32LittleEndian(state.Slice(ContextLayout.Opn.LfoTimer), value.lfo_timer);
        BinaryPrimitives.WriteUInt32LittleEndian(state.Slice(ContextLayout.Opn.LfoPeriod), value.lfo_timer_overflow);
        BinaryPrimitives.WriteUInt32LittleEndian(state.Slice(ContextLayout.Opn.LfoAmplitude), value.LFO_AM);
        BinaryPrimitives.WriteUInt32LittleEndian(state.Slice(ContextLayout.Opn.LfoPhase), value.LFO_PM);
    }
    private static void ReadOpnContext(OpnState value, ReadOnlySpan<byte> state)
    {
        ReadControlContext(value.Control, state.Slice(ContextLayout.Opn.Control, ContextLayout.Control.Size));
        ReadSpecialChannelContext(value.SL3, state.Slice(ContextLayout.Opn.SpecialChannel, ContextLayout.SpecialChannel.Size));
        for (int i = 0; i < PanningEntryCount; i++)
        {
            value.pan[i] = BinaryPrimitives.ReadUInt32LittleEndian(state.Slice(ContextLayout.Opn.Pan + i * sizeof(uint)));
        }
        value.eg_cnt = BinaryPrimitives.ReadUInt32LittleEndian(state.Slice(ContextLayout.Opn.EnvelopeCounter));
        value.eg_timer = BinaryPrimitives.ReadUInt32LittleEndian(state.Slice(ContextLayout.Opn.EnvelopeTimer));
        value.lfo_cnt = unchecked((byte)state[ContextLayout.Opn.LfoCounter]);
        value.lfo_timer = BinaryPrimitives.ReadUInt32LittleEndian(state.Slice(ContextLayout.Opn.LfoTimer));
        value.lfo_timer_overflow = BinaryPrimitives.ReadUInt32LittleEndian(state.Slice(ContextLayout.Opn.LfoPeriod));
        value.LFO_AM = BinaryPrimitives.ReadUInt32LittleEndian(state.Slice(ContextLayout.Opn.LfoAmplitude));
        value.LFO_PM = BinaryPrimitives.ReadUInt32LittleEndian(state.Slice(ContextLayout.Opn.LfoPhase));
    }
    private static void WriteStateContext(State value, Span<byte> state)
    {
        for (int i = 0; i < ChannelCount; i++)
        {
            WriteChannelContext(value.CH[i], state.Slice(ContextLayout.Chip.Channels + i * ContextLayout.Channel.Size, ContextLayout.Channel.Size));
        }
        state[ContextLayout.Chip.DacEnabled] = unchecked((byte)value.dacen);
        BinaryPrimitives.WriteInt32LittleEndian(state.Slice(ContextLayout.Chip.DacOutput), value.dacout);
        WriteOpnContext(value.OPN, state.Slice(ContextLayout.Chip.Opn, ContextLayout.Opn.Size));
    }
    private static void ReadStateContext(State value, ReadOnlySpan<byte> state)
    {
        for (int i = 0; i < ChannelCount; i++)
        {
            ReadChannelContext(value.CH[i], state.Slice(ContextLayout.Chip.Channels + i * ContextLayout.Channel.Size, ContextLayout.Channel.Size));
        }
        value.dacen = unchecked((byte)state[ContextLayout.Chip.DacEnabled]);
        value.dacout = BinaryPrimitives.ReadInt32LittleEndian(state.Slice(ContextLayout.Chip.DacOutput));
        ReadOpnContext(value.OPN, state.Slice(ContextLayout.Chip.Opn, ContextLayout.Opn.Size));
    }
}
