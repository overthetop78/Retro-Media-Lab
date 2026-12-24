
namespace RetroMediaLab.Chips.Audio.Yamaha.YM3438;

public sealed partial class Ym3438
{
    private void OPN2_FMPrepare(State chip)
    {
        unchecked
        {
            uint slot = ((chip.cycles + ChannelCount) % OperatorCount);
            uint channel = chip.channel;
            short mod = default;
            short mod1 = default;
            short mod2 = default;
            uint op = (slot / ChannelCount);
            byte connect = chip.connect[(int)(channel)];
            uint prevslot = ((chip.cycles + FmPreviousOperatorDelay) % OperatorCount);
            int feedbackIndex = (int)channel * 2;
            int algorithmIndex = (int)op * RoutingOperatorStride + connect;
            mod1 = (mod2 = unchecked((short)(0)));
            if ((AlgorithmRoutingTable[algorithmIndex + RoutingFeedbackCurrentOffset] != 0))
            {
                mod2 |= chip.fm_op1[feedbackIndex];
            }
            if ((AlgorithmRoutingTable[algorithmIndex + RoutingFeedbackPreviousOffset] != 0))
            {
                mod1 |= chip.fm_op1[feedbackIndex + 1];
            }
            if ((AlgorithmRoutingTable[algorithmIndex + RoutingOperator2Offset] != 0))
            {
                mod1 |= chip.fm_op2[(int)(channel)];
            }
            if ((AlgorithmRoutingTable[algorithmIndex + RoutingPreviousToSecondOffset] != 0))
            {
                mod2 |= chip.fm_out[(int)(prevslot)];
            }
            if ((AlgorithmRoutingTable[algorithmIndex + RoutingPreviousToFirstOffset] != 0))
            {
                mod1 |= chip.fm_out[(int)(prevslot)];
            }
            mod = unchecked((short)((unchecked((int)(mod1)) + unchecked((int)(mod2)))));
            if ((op == unchecked((uint)(0))))
            {
                mod = unchecked((short)((unchecked((int)(mod)) >> (FeedbackShiftBase - unchecked((int)(chip.fb[(int)(channel)]))))));
                if ((!(chip.fb[(int)(channel)] != 0)))
                {
                    mod = unchecked((short)(0));
                }
            }
            else
            {
                mod >>= 1;
            }
            chip.fm_mod[(int)(slot)] = unchecked((ushort)(mod));
            slot = prevslot;
            if (((slot / ChannelCount) == unchecked((uint)(0))))
            {
                chip.fm_op1[feedbackIndex + 1] = chip.fm_op1[feedbackIndex];
                chip.fm_op1[feedbackIndex] = chip.fm_out[(int)(slot)];
            }
            if (((slot / ChannelCount) == Operator2PipelineGroup))
            {
                chip.fm_op2[(int)(channel)] = chip.fm_out[(int)(slot)];
            }
        }
    }

    private void OPN2_FMGenerate(State chip)
    {
        unchecked
        {
            uint slot = ((chip.cycles + FmGenerateDelay) % OperatorCount);
            ushort phase = unchecked((ushort)(((unchecked((uint)(chip.fm_mod[(int)(slot)])) + (chip.pg_phase[(int)(slot)] >> WaveformPhaseShift)) & WaveformPhaseMask)));
            ushort quarter = default;
            ushort level = default;
            short output = default;
            if (((unchecked((int)(phase)) & WaveformMirrorMask) != 0))
            {
                quarter = unchecked((ushort)(((unchecked((int)(phase)) ^ RomIndexMask) & RomIndexMask)));
            }
            else
            {
                quarter = unchecked((ushort)((unchecked((int)(phase)) & RomIndexMask)));
            }
            level = LogSineTable[(int)(quarter)];
            level += unchecked((ushort)((unchecked((int)(chip.eg_out[(int)(slot)])) << OperatorEnvelopeShift)));
            if ((unchecked((int)(level)) > OperatorLevelMaximum))
            {
                level = unchecked((ushort)(OperatorLevelMaximum));
            }
            output = unchecked((short)((((unchecked((int)(ExponentialTable[(int)(((unchecked((int)(level)) & RomIndexMask) ^ RomIndexMask))])) | ExponentialHiddenBit) << ExponentialOutputShift) >> (unchecked((int)(level)) >> ExponentialFractionBits))));
            if (((unchecked((int)(phase)) & WaveformNegativeMask) != 0))
            {
                output = unchecked((short)((((~unchecked((int)(output))) ^ (unchecked((int)(chip.mode_test_21[FmSignTestBit])) << OperatorSignShift)) + 1)));
            }
            else
            {
                output = unchecked((short)((unchecked((int)(output)) ^ (unchecked((int)(chip.mode_test_21[FmSignTestBit])) << OperatorSignShift))));
            }
            output = unchecked((short)(((unchecked((uint)(output)) & OperatorMagnitudeMask) - (unchecked((uint)(output)) & OperatorSignMask))));
            chip.fm_out[(int)(slot)] = output;
        }
    }
}
