
namespace RetroMediaLab.Chips.Audio.Yamaha.YM2413;

public sealed partial class Ym2413
{
    public sealed partial class Sample
    {
        private void UpdateOperatorFrequency(ChannelState channelState, OperatorState operatorState)
        {
            unchecked
            {
                int ksr = default;
                uint dampRate = default;
                operatorState.freq = (channelState.fc * unchecked((uint)(operatorState.mul)));
                ksr = (unchecked((int)(channelState.kcode)) >> unchecked((int)(operatorState.KSR)));
                if ((unchecked((int)(operatorState.ksr)) != ksr))
                {
                    operatorState.ksr = unchecked((byte)(ksr));
                    UpdateAttackRate(operatorState);
                    operatorState.eg_sh_dr = EnvelopeRateShiftTable[(int)((operatorState.dr + unchecked((uint)(operatorState.ksr))))];
                    operatorState.eg_sel_dr = EnvelopeRateSelectTable[(int)((operatorState.dr + unchecked((uint)(operatorState.ksr))))];
                    operatorState.eg_sh_rr = EnvelopeRateShiftTable[(int)((operatorState.rr + unchecked((uint)(operatorState.ksr))))];
                    operatorState.eg_sel_rr = EnvelopeRateSelectTable[(int)((operatorState.rr + unchecked((uint)(operatorState.ksr))))];
                }
                UpdateSustainReleaseRate(channelState, operatorState);
                dampRate = DampRate;
                operatorState.eg_sh_dp = EnvelopeRateShiftTable[(int)((dampRate + unchecked((uint)(operatorState.ksr))))];
                operatorState.eg_sel_dp = EnvelopeRateSelectTable[(int)((dampRate + unchecked((uint)(operatorState.ksr))))];
            }
        }
        private static void UpdateSustainReleaseRate(ChannelState channelState, OperatorState operatorState)
        {
            uint releaseRate = channelState.sus != 0 ? SustainedReleaseRate : NormalReleaseRate;
            operatorState.eg_sh_rs = EnvelopeRateShiftTable[(int)(releaseRate + operatorState.ksr)];
            operatorState.eg_sel_rs = EnvelopeRateSelectTable[(int)(releaseRate + operatorState.ksr)];
        }
        private static void UpdateAttackRate(OperatorState operatorState)
        {
            unchecked
            {
                if (((operatorState.ar + unchecked((uint)(operatorState.ksr))) >= ImmediateAttackRate))
                {
                    operatorState.eg_sh_ar = ImmediateAttackShift;
                    operatorState.eg_sel_ar = unchecked((ushort)((0 * 16)));
                }
                else if (((operatorState.ar + unchecked((uint)(operatorState.ksr))) >= FastAttackRate))
                {
                    operatorState.eg_sh_ar = 0;
                    operatorState.eg_sel_ar = unchecked((ushort)((unchecked((int)(EnvelopeRateSelectTable[(int)((operatorState.ar + unchecked((uint)(operatorState.ksr))))])) + FastAttackTableOffset)));
                }
                else
                {
                    operatorState.eg_sh_ar = EnvelopeRateShiftTable[(int)((operatorState.ar + unchecked((uint)(operatorState.ksr))))];
                    operatorState.eg_sel_ar = unchecked((ushort)(EnvelopeRateSelectTable[(int)((operatorState.ar + unchecked((uint)(operatorState.ksr))))]));
                }
            }
        }
    }
}
