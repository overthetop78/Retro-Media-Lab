namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.Safebuster;

internal sealed partial class SafebusterBoard
{
    // État des routines fixes JB-63. Il n'existe ni mémoire programme ni CPU
    // interchangeable : les continuations désignent les branches C# compilées.
    private readonly byte[] _memory = new byte[128];
    private readonly byte[] _frameSegments = new byte[32];
    private readonly byte[] _visibleSegments = new byte[32];
    private int _continuation, _accumulator, _bank, _cell, _bankOverride, _carry;
    private int _return0, _return1, _clockDivisor, _pendingInstructionTicks, _remainingTicks;
    private int _dividerTicks, _shiftLatch, _inputScan, _backplate, _lcdL, _lcdX, _lcdBlink;
    private int _frameL, _frameX, _visibleL, _visibleX;
    private int _oscillatorPhase, _cueTicks, _tonePhase;
    private long _elapsedSamples;
    private uint _pad, _panel, _previousPanel;
    private bool _skipInstruction, _previousWasLoad, _halted, _secondPending, _bleeder;
    private bool _cueEnabled, _cueEnd, _cueStarted, _dirty = true, _stopped, _disposed;
    private string? _clockDirectory;

    internal int Score => DecimalValue(0x41);
    internal int BestA => DecimalValue(0x21);
    internal int BestB => DecimalValue(0x31);
    private int DecimalValue(int start) => _memory[start] * 100 + _memory[start + 1] * 10 + _memory[start + 2];
}
