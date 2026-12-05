using RetroMediaLab.Chips.CPU.Motorola.M68000;
using static RetroMediaLab.Chips.Controllers.Sega.SaturnMemoryAccess;

namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    private uint _timerSampleCounter;

    private struct Timer
    {
        public int Control;
        public byte Counter;
        public int Reload;
    }

}
