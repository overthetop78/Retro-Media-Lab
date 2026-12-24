
namespace RetroMediaLab.Chips.Audio.Yamaha.YM2413;

public sealed partial class Ym2413
{
    public sealed partial class Sample
    {
        private sealed class ChannelState
        {
            public readonly OperatorState[] Operators = new OperatorState[OperatorsPerChannel];
            public uint block_fnum;
            public uint fc;
            public uint ksl_base;
            public byte kcode;
            public byte sus;
            public ChannelState()
            {
                for (int i = 0; i < OperatorsPerChannel; i++) Operators[i] = new();
            }
        }
    }
}
