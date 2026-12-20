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
    internal readonly AicaDiagnostics Diagnostics;
    internal readonly Queue<byte> MidiSendBuffer = new();
    internal readonly AicaTimer[] Timers = [new(), new(), new()];
    internal AicaMachine.ExternalAudioReader? ReadExternalAudio;

    internal Aica()
    {
        Port = new(this);
        Memory = new(this);
        ArmMemory = new(this);
        Dsp = new(this);
        SoundGenerator = new(this);
        Arm = new(this);
        Rtc = new(() => Configuration.Host.RollbackEnabled());
        Diagnostics = new(this);
    }

}

internal sealed partial class AicaInterface
{
    internal void TimeStep() => _aica.TimeStep();
}
