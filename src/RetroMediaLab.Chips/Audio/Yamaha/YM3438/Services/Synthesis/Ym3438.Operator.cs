
namespace RetroMediaLab.Chips.Audio.Yamaha.YM3438;

public sealed partial class Ym3438
{
    private void OPN2_FMPrepare(State chip)
    {
        unchecked
        {
            uint slot = ((chip.cycles + unchecked((uint)(6))) % unchecked((uint)(24)));
            uint channel = chip.channel;
            short mod = default;
            short mod1 = default;
            short mod2 = default;
            uint op = (slot / unchecked((uint)(6)));
            byte connect = chip.connect[(int)(channel)];
            uint prevslot = ((chip.cycles + unchecked((uint)(18))) % unchecked((uint)(24)));
            int feedbackIndex = (int)channel * 2;
            int algorithmIndex = (int)op * 48 + connect;
            mod1 = (mod2 = unchecked((short)(0)));
            if ((fm_algorithm[algorithmIndex + 0] != 0))
            {
                mod2 |= chip.fm_op1[feedbackIndex];
            }
            if ((fm_algorithm[algorithmIndex + 8] != 0))
            {
                mod1 |= chip.fm_op1[feedbackIndex + 1];
            }
            if ((fm_algorithm[algorithmIndex + 16] != 0))
            {
                mod1 |= chip.fm_op2[(int)(channel)];
            }
            if ((fm_algorithm[algorithmIndex + 24] != 0))
            {
                mod2 |= chip.fm_out[(int)(prevslot)];
            }
            if ((fm_algorithm[algorithmIndex + 32] != 0))
            {
                mod1 |= chip.fm_out[(int)(prevslot)];
            }
            mod = unchecked((short)((unchecked((int)(mod1)) + unchecked((int)(mod2)))));
            if ((op == unchecked((uint)(0))))
            {
                mod = unchecked((short)((unchecked((int)(mod)) >> (10 - unchecked((int)(chip.fb[(int)(channel)]))))));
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
            if (((slot / unchecked((uint)(6))) == unchecked((uint)(0))))
            {
                chip.fm_op1[feedbackIndex + 1] = chip.fm_op1[feedbackIndex];
                chip.fm_op1[feedbackIndex] = chip.fm_out[(int)(slot)];
            }
            if (((slot / unchecked((uint)(6))) == unchecked((uint)(2))))
            {
                chip.fm_op2[(int)(channel)] = chip.fm_out[(int)(slot)];
            }
        }
    }

    private void OPN2_FMGenerate(State chip)
    {
        unchecked
        {
            uint slot = ((chip.cycles + unchecked((uint)(19))) % unchecked((uint)(24)));
            ushort phase = unchecked((ushort)(((unchecked((uint)(chip.fm_mod[(int)(slot)])) + (chip.pg_phase[(int)(slot)] >> 10)) & unchecked((uint)(1023)))));
            ushort quarter = default;
            ushort level = default;
            short output = default;
            if (((unchecked((int)(phase)) & 256) != 0))
            {
                quarter = unchecked((ushort)(((unchecked((int)(phase)) ^ 255) & 255)));
            }
            else
            {
                quarter = unchecked((ushort)((unchecked((int)(phase)) & 255)));
            }
            level = logsinrom[(int)(quarter)];
            level += unchecked((ushort)((unchecked((int)(chip.eg_out[(int)(slot)])) << 2)));
            if ((unchecked((int)(level)) > 8191))
            {
                level = unchecked((ushort)(8191));
            }
            output = unchecked((short)((((unchecked((int)(exprom[(int)(((unchecked((int)(level)) & 255) ^ 255))])) | 1024) << 2) >> (unchecked((int)(level)) >> 8))));
            if (((unchecked((int)(phase)) & 512) != 0))
            {
                output = unchecked((short)((((~unchecked((int)(output))) ^ (unchecked((int)(chip.mode_test_21[(int)(4)])) << 13)) + 1)));
            }
            else
            {
                output = unchecked((short)((unchecked((int)(output)) ^ (unchecked((int)(chip.mode_test_21[(int)(4)])) << 13))));
            }
            output = unchecked((short)(((unchecked((uint)(output)) & ((1u << 13) - 1u)) - (unchecked((uint)(output)) & (1u << 13)))));
            chip.fm_out[(int)(slot)] = output;
        }
    }
}
