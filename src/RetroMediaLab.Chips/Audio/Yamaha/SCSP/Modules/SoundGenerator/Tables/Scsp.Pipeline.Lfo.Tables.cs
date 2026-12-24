namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    private readonly sbyte[] _plfoSawTable = new sbyte[PipelineLfoPhaseCount];

    private readonly sbyte[] _plfoSquareTable = new sbyte[PipelineLfoPhaseCount];

    private readonly sbyte[] _plfoTriTable = new sbyte[PipelineLfoPhaseCount];

    private readonly sbyte[] _plfoNoiseTable = new sbyte[PipelineLfoPhaseCount];

    private readonly byte[] _alfoSawTable = new byte[PipelineLfoPhaseCount];

    private readonly byte[] _alfoSquareTable = new byte[PipelineLfoPhaseCount];

    private readonly byte[] _alfoTriTable = new byte[PipelineLfoPhaseCount];

    private readonly byte[] _alfoNoiseTable = new byte[PipelineLfoPhaseCount];
}
