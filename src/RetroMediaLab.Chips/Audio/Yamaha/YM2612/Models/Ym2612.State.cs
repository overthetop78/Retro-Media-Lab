
namespace RetroMediaLab.Chips.Audio.Yamaha.YM2612;

public sealed partial class Ym2612
{
    private sealed class State
    {
        public readonly Channel.State[] CH = new Channel.State[6];
        public byte dacen;
        public int dacout;
        public readonly Opn.State OPN = new();
        public State() { for (int i = 0; i < 6; i++) CH[i] = new Channel.State(); }
    }
}
