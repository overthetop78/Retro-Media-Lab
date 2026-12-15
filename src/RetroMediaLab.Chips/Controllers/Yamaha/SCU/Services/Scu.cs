using System;

namespace RetroMediaLab.Chips.Controllers.Yamaha.SCU;
public sealed partial class Scu : IDisposable
{
    private readonly ScuRegisters _registers = new();
    private readonly DspRegisters _dsp = new();
    private readonly int[] _incrementFlags = new int[4];
    private readonly BreakpointState _breakpoints = new();
    private readonly DspInterface _dspInterface;
    private readonly IScuBus _bus;
    private readonly bool _useDmaTiming;
    public ScuDmaMemory? DmaMemory { get; set; }

    public Scu(IScuBus bus, bool useDmaTiming)
    {
        ArgumentNullException.ThrowIfNull(bus);
        _bus = bus;
        _useDmaTiming = useDmaTiming;
        for (int i = 0; i < MaxBreakpoints; i++)
            _breakpoints.CodeBreakpoints[i].Address = uint.MaxValue;
        _breakpoints.NumberOfCodeBreakpoints = 0;
        _breakpoints.BreakpointCallback = null;
        _breakpoints.InBreakpoint = 0;
        _dspInterface = InitializeDspInterface();
    }
}
