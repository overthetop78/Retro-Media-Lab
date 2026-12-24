namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal sealed partial class AicaMemory
{
    private const int RegisterSize = 0x8000;
    private const uint DspOutputVolumeAddress = 0x2000;
    private const uint CommonDataAddress = 0x2800;
    private const uint DspDataAddress = 0x3000;
}
