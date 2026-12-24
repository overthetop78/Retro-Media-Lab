using System.IO;
using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Audio.Yamaha.YM2612;

public sealed partial class Ym2612
{
    public int SaveContext(Span<byte> state)
    {
        if (state.Length < ContextSize) throw new ArgumentException(null, nameof(state));
        state[..ContextSize].Clear();
        WriteStateContext(_state, state);
        int offset = NativeContextSize;
        for (int c = 0; c < ChannelCount; c++)
            for (int s = 0; s < OperatorsPerChannel; s++, offset += DetuneContextStride)
                state[offset] = (byte)_state.CH[c].Operators[s].DetuneIndex;
        return ContextSize;
    }

    public int LoadContext(ReadOnlySpan<byte> state)
    {
        if (state.Length < ContextSize) throw new ArgumentException(null, nameof(state));
        ValidateTimerContext(state);
        ReadStateContext(_state, state);
        RestoreRuntimeState(state);
        return ContextSize;
    }

    private static void ValidateTimerContext(ReadOnlySpan<byte> state)
    {
        ReadOnlySpan<byte> control = state.Slice(ContextLayout.Chip.Opn + ContextLayout.Opn.Control, ContextLayout.Control.Size);
        int ta = BinaryPrimitives.ReadInt32LittleEndian(control[ContextLayout.Control.TimerA..]);
        int tal = BinaryPrimitives.ReadInt32LittleEndian(control[ContextLayout.Control.TimerAPeriod..]);
        int tac = BinaryPrimitives.ReadInt32LittleEndian(control[ContextLayout.Control.TimerACounter..]);
        int tb = BinaryPrimitives.ReadInt32LittleEndian(control[ContextLayout.Control.TimerB..]);
        int tbl = BinaryPrimitives.ReadInt32LittleEndian(control[ContextLayout.Control.TimerBPeriod..]);
        int tbc = BinaryPrimitives.ReadInt32LittleEndian(control[ContextLayout.Control.TimerBCounter..]);
        if ((uint)ta > TimerAMaximumRegister || tal is < TimerAMinimumPeriod or > TimerAMaximumPeriod || (uint)tac > TimerAMaximumPeriod ||
            (uint)tb > TimerBMaximumRegister || tbl is < TimerBMinimumPeriod or > TimerBMaximumPeriod || (tbl & TimerBPeriodMask) != 0 || (uint)tbc > TimerBMaximumPeriod)
            throw new InvalidDataException();
        // A running counter can retain the previous period after a register write.
    }

    private void RestoreRuntimeState(ReadOnlySpan<byte> state)
    {
        _state.OPN.LFO_PM &= LfoPhaseMask;
        _state.OPN.Control.fn_h &= FrequencyHighLatchMask;
        _state.OPN.SL3.fn_h &= FrequencyHighLatchMask;
        for (int s = 0; s < SpecialFrequencyCount; s++) _state.OPN.SL3.kcode[s] &= KeyCodeMask;
        int offset = NativeContextSize;
        for (int c = 0; c < ChannelCount; c++)
        {
            ChannelState ch = _state.CH[c];
            ch.ALGO &= AlgorithmMask;
            ch.pms &= PhaseModulationSensitivityMask;
            ch.kcode &= KeyCodeMask;
            for (int s = 0; s < OperatorsPerChannel; s++, offset += DetuneContextStride)
            {
                OperatorState slot = ch.Operators[s];
                slot.DetuneIndex = state[offset] & DetuneIndexMask;
                slot.KSR &= KeyScaleRateShiftMask;
                slot.d1r = Math.Min(slot.d1r, MaximumEnvelopeRegisterRate);
                slot.d2r = Math.Min(slot.d2r, MaximumEnvelopeRegisterRate);
                slot.rr = Math.Min(slot.rr, MaximumEnvelopeRegisterRate);
                slot.ksr &= EffectiveKeyScaleRateMask;
                slot.eg_sel_ar = Math.Min(slot.eg_sel_ar, MaximumEnvelopeStepSelector);
                slot.eg_sel_d1r = Math.Min(slot.eg_sel_d1r, MaximumEnvelopeStepSelector);
                slot.eg_sel_d2r = Math.Min(slot.eg_sel_d2r, MaximumEnvelopeStepSelector);
                slot.eg_sel_rr = Math.Min(slot.eg_sel_rr, MaximumEnvelopeStepSelector);
            }
            setup_connection(_state.CH[c], c);
        }
    }
}
