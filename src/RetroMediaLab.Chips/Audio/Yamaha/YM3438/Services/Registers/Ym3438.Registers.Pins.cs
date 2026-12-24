
namespace RetroMediaLab.Chips.Audio.Yamaha.YM3438;

public sealed partial class Ym3438
{
    public void SetTestPin(uint value)
    {
        State chip = _state;
        unchecked
        {
            chip.pin_test_in = unchecked((byte)((value & unchecked((uint)(1)))));
        }
    }

    public uint ReadTestPin()
    {
        State chip = _state;
        unchecked
        {
            if ((!(chip.mode_test_2c[TestPinDirectionBit] != 0)))
            {
                return unchecked((uint)(0));
            }
            return ((chip.cycles == FinalPipelineCycle) ? (uint)1 : (uint)0);
        }
    }

}
