using RetroMediaLab.Chips.Audio.Common.Resampling;

namespace RetroMediaLab.Chips.Audio.Sega.PWM32X;

/// <summary>32X PWM; timestamps are Mega Drive master clocks. Borrows the output buffer.</summary>
public sealed partial class Pwm32X
{
    private readonly BandLimitedBuffer _output;
    private readonly ushort[] _fifo = new ushort[6];
    private readonly int[] _head = new int[2], _count = new int[2], _sample = new int[2];
    private ushort _control, _cycle;
    private long _nextTick, _lastTime;
    private readonly ushort[] _writeLatch = new ushort[3];
    private uint _tick;
    private int _periods, _lastLeft, _lastRight;
    public bool InterruptPending { get; private set; }
    private bool _dmaRequest, _updating;
    public bool DmaRequest => _dmaRequest;
    public Action? InterruptChanged { get; set; }
    public Pwm32X(BandLimitedBuffer output) { _output = output; Reset(); }
    public void Reset()
    {
        Array.Clear(_fifo); Array.Clear(_head); Array.Clear(_count); Array.Clear(_sample);
        Array.Clear(_writeLatch);
        _lastTime = 0;
        _control = _cycle = 0; _nextTick = 4095 * 7; _tick = 0; _periods = _lastLeft = _lastRight = 0;
        _dmaRequest = false;
        InterruptPending = false; InterruptChanged?.Invoke();
    }
}
