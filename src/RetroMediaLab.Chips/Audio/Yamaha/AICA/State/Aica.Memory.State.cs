namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal sealed partial class AicaMemory
{
    private readonly Aica _aica;
    private readonly uint[] RegisterStorage = GC.AllocateArray<uint>(RegisterSize / sizeof(uint), pinned: true);
    private Action<byte>? _midiReceiver;
}
