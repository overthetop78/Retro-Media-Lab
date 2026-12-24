namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    internal sealed partial class Dsp
    {
        public void Reset()
        {
            EnsureNativeIdle();
            CloseNative();
            _dsp = new DspState();
            Array.Clear(_decodedProgram);
        }

    }
}
