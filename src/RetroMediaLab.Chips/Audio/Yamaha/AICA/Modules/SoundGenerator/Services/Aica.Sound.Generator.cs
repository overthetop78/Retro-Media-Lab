namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.SoundGenerator;

internal sealed unsafe partial class AicaSoundGenerator
{
    internal AicaSoundGenerator(Aica aica)
    {
        _aica = aica;
        for (int index = 0; index < Channels.Length; index++)
            Channels[index] = new Channel(this, index);
    }

    internal void Init()
    {
        Channel.InitAll(this);
    }

    internal void WriteChannelReg(uint channel, uint register, int size) => Channels[channel].RegWrite(register, size);

}
