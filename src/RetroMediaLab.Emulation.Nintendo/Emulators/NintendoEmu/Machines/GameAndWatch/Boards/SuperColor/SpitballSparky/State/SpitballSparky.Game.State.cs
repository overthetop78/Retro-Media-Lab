namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.SuperColor.SpitballSparky;

internal sealed partial class SpitballSparkyBoard
{
    private readonly byte[] _frameSegments = new byte[32], _visibleSegments = new byte[32];
    private readonly byte[] _lcdCharge = new byte[136];
    private int _frameL, _frameX, _visibleL, _visibleX, _oscillatorPhase, _inputScan;
    private byte _rPins;
    private long _elapsedSamples;
    private uint _pad, _panel, _previousPanel;
    private bool _dirty = true, _stopped, _disposed;
    private string? _clockDirectory;
    internal bool IsPlaying => (_chip.CaptureDataMemory()[0x11] & 1) != 0 && (_chip.CaptureDataMemory()[0] is 2 or 4);
    internal bool IsGameB => _chip.CaptureDataMemory()[0] == 4;
}
