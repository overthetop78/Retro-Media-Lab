namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal sealed unsafe partial class Aica
{
    internal Aica()
    {
        Port = new(this);
        Memory = new(this);
        ArmMemory = new(this);
        Dsp = new(this);
        SoundGenerator = new(this);
        Arm = new(this);
        Rtc = new(() => Configuration.Host.RollbackEnabled());
    }

}
