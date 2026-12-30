namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.Squish;

internal sealed partial class SquishBoard
{
    // État des routines fixes MG-61. Il n'existe ni mémoire programme ni CPU
    // interchangeable : les continuations désignent les branches C# compilées.
    private readonly byte[] _memory = new byte[128];
    private readonly byte[] _frameSegments = new byte[32];
    private readonly byte[] _visibleSegments = new byte[32];
    private int _continuation, _accumulator, _bank, _cell, _bankOverride, _carry;
    private int _return0, _return1, _clockDivisor, _pendingInstructionTicks, _remainingTicks;
    private int _dividerTicks, _shiftLatch, _inputScan, _backplate, _lcdL, _lcdX, _lcdBlink;
    private int _frameL, _frameX, _visibleL, _visibleX;
    private readonly byte[] _lcdCharge = new byte[136];
    private int _lcdPhase;
    private int _oscillatorPhase, _cueTicks, _tonePhase;
    private long _elapsedSamples;
    private uint _pad, _panel, _previousPanel;
    private bool _skipInstruction, _previousWasLoad, _halted, _secondPending, _bleeder;
    private bool _cueEnabled, _cueEnd, _cueStarted, _dirty = true, _stopped, _disposed;
    private string? _clockDirectory;

    internal int Score => DecimalValue(0);
    internal int BestA => DecimalValue(0x10);
    internal int BestB => DecimalValue(0x50);
    private int DecimalValue(int start) => _memory[start + 1] * 100
        + _memory[start + 2] * 10 + _memory[start + 3];
}
