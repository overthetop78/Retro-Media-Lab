namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.NewWideScreen.MariosCementFactory;

internal sealed partial class MariosCementFactoryBoard
{
    private readonly byte[] _frameSegments = new byte[32], _visibleSegments = new byte[32];
    private readonly byte[] _lcdCharge = new byte[136];
    private int _frameL, _frameX, _visibleL, _visibleX, _oscillatorPhase, _inputScan;
    private byte _rPins;
    private long _elapsedSamples;
    private uint _pad, _panel, _previousPanel;
    private bool _dirty = true, _stopped, _disposed;
    private string? _clockDirectory;
    internal int Score => DecimalValue(0);
    internal int BestA => DecimalValue(0x50);
    internal int BestB => DecimalValue(0x10);
    private int DecimalValue(int start)
    {
        var memory = _chip.CaptureDataMemory();
        return memory[start + 1] * 100 + memory[start + 2] * 10 + memory[start + 3];
    }
}
