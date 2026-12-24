namespace RetroMediaLab.Chips.Audio.Common.Resampling;

public sealed partial class BandLimitedBuffer
{
    private const int TimeBits = 52;
    private const ulong TimeUnit = 1UL << TimeBits;
    private const ulong DefaultRateFactor = TimeUnit / (1 << 20);
    private const int BufferExtra = 18;
    private const int DeltaBits = 15;
    private const int DeltaUnit = 1 << DeltaBits;
    private const uint ContextSignature = 0x31424c42;
    private const int ContextHeaderSize = 32;
}
