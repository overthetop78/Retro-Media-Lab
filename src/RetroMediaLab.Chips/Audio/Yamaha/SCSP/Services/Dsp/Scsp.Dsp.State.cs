using System.Numerics;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    internal sealed partial class Dsp
    {
        public void Reset()
        {
            _dsp = new DspState();
            Array.Clear(_decodedProgram);
        }

    }
}
