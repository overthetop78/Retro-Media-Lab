using System.Numerics;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    internal sealed partial class Dsp
    {
        private DspState _dsp = new();
        private readonly Scsp.Dsp.Instruction[] _decodedProgram = new Scsp.Dsp.Instruction[128];
        private readonly Memory<byte> _soundRam;

        public Dsp(Memory<byte> soundRam)
        {
            _soundRam = soundRam;
        }
    }
}
