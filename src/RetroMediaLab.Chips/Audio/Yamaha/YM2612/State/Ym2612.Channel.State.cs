namespace RetroMediaLab.Chips.Audio.Yamaha.YM2612;

public sealed partial class Ym2612
{
    private sealed class ChannelState
    {
        public readonly OperatorState[] Operators = new OperatorState[OperatorsPerChannel];
        public byte ALGO;
        public byte FB;
        public readonly int[] FeedbackHistory = new int[FeedbackHistoryCount];
        public int connect1Index;
        public int connect3Index;
        public int connect2Index;
        public int connect4Index;
        public int mem_connectIndex;
        public int mem_value;
        public int pms;
        public byte ams;
        public uint fc;
        public byte kcode;
        public uint block_fnum;

        public ChannelState()
        {
            for (int i = 0; i < OperatorsPerChannel; i++) Operators[i] = new OperatorState();
        }
    }
}
