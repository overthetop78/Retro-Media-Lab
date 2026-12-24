namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal sealed partial class Aica
{
    private const uint InternalDmaRegisterEnd = 0x45C8;
    private const int InternalDmaWordShift = 2;
    private const int InternalDmaHighAddressShift = 16;
    private const string InternalDmaDiagnosticLabel = "AICA DMA";
    private const string InternalDmaGateLabel = "DGATE";
    private const string InternalDmaDirectionLabel = "DDIR";
    private const string InternalDmaCountLabel = "N";
}
