namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.SoundGenerator;

internal sealed unsafe partial class AicaSoundGenerator
{
    private static int FPs(int a, int bits) => a >> bits;

    private static int FPMul(int a, int b, int bits) => (a * b) >> bits;

    private static uint FPMul(uint a, uint b, int bits) => (a * b) >> bits;

    private static long FPMul(long a, long b, int bits) => (a * b) >> bits;
}
