namespace RetroMediaLab.Chips.Audio.Yamaha.YM3438;

public sealed partial class Ym3438
{
    public int SaveContext(Span<byte> state)
    {
        if (state.Length < ContextSize) throw new ArgumentException(null, nameof(state));
        state[..ContextSize].Clear();
        WriteState(_state, state);
        return ContextSize;
    }

    public int LoadContext(ReadOnlySpan<byte> state)
    {
        if (state.Length < ContextSize) throw new ArgumentException(null, nameof(state));
        ReadState(_state, state);
        OPN2_Restore(_state);
        return ContextSize;
    }

    private void OPN2_Restore(State chip)
    {
        unchecked
        {
            uint i = default;
            chip.cycles %= unchecked((uint)(24));
            chip.channel = (chip.cycles % unchecked((uint)(6)));
            chip.eg_timer_low_lock &= unchecked((byte)(3));
            chip.lfo_freq &= unchecked((byte)(7));
            chip.mode_test_21[(int)(0)] &= unchecked((byte)(1));
            for (i = unchecked((uint)(0)); (i < unchecked((uint)(6))); i++)
            {
                chip.connect[(int)(i)] &= unchecked((byte)(7));
                chip.ams[(int)(i)] &= unchecked((byte)(3));
                chip.pms[(int)(i)] &= unchecked((byte)(7));
            }
        }
    }
}
