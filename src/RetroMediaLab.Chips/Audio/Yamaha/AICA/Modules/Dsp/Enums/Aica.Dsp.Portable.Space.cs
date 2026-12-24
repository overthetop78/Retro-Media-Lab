namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.Dsp;

internal sealed unsafe partial class AicaDsp
{
    private enum PortableSpace : ulong { Temporary = 1, Data, Ram, Program, SampleUnpack }
}
