namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.BombSweeper;

internal sealed partial class BombSweeperBoard
{
    private readonly byte[] _frameSegments = new byte[48], _visibleSegments = new byte[48];
    private int _frameL, _frameX, _visibleL, _visibleX, _oscillatorPhase, _inputScan;
    private byte _rPins;
    private long _elapsedSamples;
    private uint _pad, _panel, _previousPanel;
    private bool _dirty = true, _stopped, _disposed;
    private string? _clockDirectory;

    internal int Score => DecimalValue(0x40);
    internal int BestA => DecimalValue(0x20);
    internal int BestB => DecimalValue(0x30);
    private int DecimalValue(int start)
    {
        var memory = _chip.CaptureDataMemory();
        var value = 0;
        for (var index = 0; index < 4; index++)
            value = value * 10 + (memory[start + index] <= 9 ? memory[start + index] : 0);
        return value;
    }
}
