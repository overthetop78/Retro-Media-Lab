namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    internal sealed partial class Dsp
    {
        private sealed unsafe partial class PortableFrontend
        {
            private readonly record struct View(Memory<byte> Memory, bool Word, bool Writable);
        }
    }
}
