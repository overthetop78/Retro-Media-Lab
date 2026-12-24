using RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.Timers;
using RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.Rtc;
using RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.Dsp;
using RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.SoundGenerator;
using RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal sealed unsafe partial class Aica
{
    internal readonly AicaInterface Port;
    internal readonly Arm7Di Arm;
    internal readonly AicaSoundGenerator SoundGenerator;
    internal readonly AicaDsp Dsp;
    internal readonly AicaArmMemory ArmMemory;
    internal readonly AicaMemory Memory;
    internal readonly AicaConfiguration Configuration = new();
    internal readonly AicaRtc Rtc;
    private readonly Queue<byte> _midiInputFifo = new();
    internal readonly AicaTimer[] Timers = [new(), new(), new()];
    internal AicaChip.ExternalAudioReader? ReadExternalAudio;
    private bool _internalDmaActive;
    internal Action<bool>? MainInterruptChanged;
    private bool _mainInterruptAsserted;
}
