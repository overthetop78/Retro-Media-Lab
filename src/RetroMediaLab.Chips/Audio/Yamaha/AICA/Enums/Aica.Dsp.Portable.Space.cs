namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal sealed unsafe partial class AicaDsp
{
    private enum PortableSpace : ulong { State = 1, Data, Ram, Program, SampleUnpack }
}
