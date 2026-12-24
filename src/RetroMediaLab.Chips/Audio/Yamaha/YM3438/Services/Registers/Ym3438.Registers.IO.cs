
namespace RetroMediaLab.Chips.Audio.Yamaha.YM3438;

public sealed partial class Ym3438
{
    private void OPN2_DoIO(State chip)
    {
        unchecked
        {
            chip.write_a_en = (((unchecked((int)(chip.write_a)) & RegisterTwoBitMask) == 1) ? (byte)1 : (byte)0);
            chip.write_d_en = (((unchecked((int)(chip.write_d)) & RegisterTwoBitMask) == 1) ? (byte)1 : (byte)0);
            chip.write_a <<= 1;
            chip.write_d <<= 1;
            chip.busy = chip.write_busy;
            chip.write_busy_cnt += chip.write_busy;
            chip.write_busy = ((((chip.write_busy != 0) && (!((unchecked((int)(chip.write_busy_cnt)) >> BusyCounterShift) != 0))) || (chip.write_d_en != 0)) ? (byte)1 : (byte)0);
            chip.write_busy_cnt &= BusyCounterMask;
        }
    }

    public void Write(uint port, byte data)
    {
        State chip = _state;
        unchecked
        {
            port &= PortMask;
            chip.write_data = unchecked((ushort)((((port << PortBankShift) & RegisterBankBit) | unchecked((uint)(data)))));
            if (((port & DataPortBit) != 0))
            {
                chip.write_d |= unchecked((byte)(1));
            }
            else
            {
                chip.write_a |= unchecked((byte)(1));
            }
        }
    }

    public byte Read(uint port)
    {
        State chip = _state;
        unchecked
        {
            if ((((port & PortMask) == unchecked((uint)(0))) || ((chip_type & ReadMode) != 0)))
            {
                if ((chip.mode_test_21[TestReadEnableBit] != 0))
                {
                    uint slot = ((chip.cycles + TestOperatorReadDelay) % OperatorCount);
                    ushort testdata = unchecked((ushort)((((chip.pg_read & unchecked((uint)(1))) << TestPhaseReadShift) | ((chip.eg_read[(int)(chip.mode_test_21[TestEnvelopeReadSelectBit])] & unchecked((uint)(1))) << TestEnvelopeReadShift))));
                    if ((chip.mode_test_2c[TestChannelReadBit] != 0))
                    {
                        testdata |= unchecked((ushort)((unchecked((int)(chip.ch_read)) & TestChannelReadMask)));
                    }
                    else
                    {
                        testdata |= unchecked((ushort)((unchecked((int)(chip.fm_out[(int)(slot)])) & TestOperatorReadMask)));
                    }
                    if ((chip.mode_test_21[TestLowByteReadBit] != 0))
                    {
                        chip.status = unchecked((byte)((unchecked((int)(testdata)) & RegisterByteMask)));
                    }
                    else
                    {
                        chip.status = unchecked((byte)((unchecked((int)(testdata)) >> StatusByteShift)));
                    }
                }
                else
                {
                    chip.status = unchecked((byte)((((unchecked((int)(chip.busy)) << BusyStatusShift) | (unchecked((int)(chip.timer_b_overflow_flag)) << TimerBStatusShift)) | unchecked((int)(chip.timer_a_overflow_flag)))));
                }
                if (((chip_type & Ym2612Mode) != 0))
                {
                    chip.status_time = Ym2612StatusHoldTicks;
                }
                else
                {
                    chip.status_time = Ym3438StatusHoldTicks;
                }
            }
            if ((chip.status_time != 0))
            {
                return chip.status;
            }
            return unchecked((byte)(0));
        }
    }
}
