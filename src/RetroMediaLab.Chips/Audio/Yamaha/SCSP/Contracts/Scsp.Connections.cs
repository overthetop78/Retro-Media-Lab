namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    public delegate void AudioOutput(ReadOnlySpan<int> left, ReadOnlySpan<int> right, int length);

    public delegate void ExternalSampleInput(out short left, out short right);
    public delegate void ExternalBlockInput(int samples, out ReadOnlySpan<byte> first, out ReadOnlySpan<byte> second);

    public sealed record RegisterConnections(
        Action SendMainInterrupt,
        Func<int> NextRandom)
    {
        public ExternalSampleInput? ReadExternalSample { get; init; }
        public ExternalBlockInput? ReadExternalBlock { get; init; }
        public Action? ReleaseExternalBlock { get; init; }
        public Action<byte>? WriteMidiOutput { get; init; }
        public Action<int>? SoundInterruptChanged { get; init; }
        public Action? SoundMemoryMappingChanged { get; init; }
        public Action<uint, uint>? SoundMemoryWritten { get; init; }
    }

}
