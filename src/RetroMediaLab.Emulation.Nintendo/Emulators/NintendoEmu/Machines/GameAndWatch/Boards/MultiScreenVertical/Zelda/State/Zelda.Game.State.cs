namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.Zelda;

internal sealed partial class ZeldaBoard
{
    // État des routines fixes ZL-65. Il n'existe ni mémoire programme ni CPU
    // interchangeable : les continuations désignent les branches C# compilées.
    private readonly byte[] _memory = new byte[128];
    private readonly byte[] _frameSegments = new byte[48];
    private readonly byte[] _visibleSegments = new byte[48];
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

    internal int Score => DecimalValue(0x30);
    internal int Best => DecimalValue(0x20);
    private int DecimalValue(int start)
    {
        var value = 0;
        for (var index = 0; index < 4; index++)
            value += (_memory[start + index] <= 9 ? _memory[start + index] : 0) * (index == 0 ? 1 : index == 1 ? 10 : index == 2 ? 100 : 1000);
        return value;
    }
}
