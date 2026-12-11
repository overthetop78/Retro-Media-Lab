using RetroMediaLab.Chips.CPU.Hitachi.SH2;
#if OPTIMIZED_DMA
using System.Buffers.Binary;
using System.Runtime.InteropServices;
#endif

namespace RetroMediaLab.Chips.Controllers.Sega.SCU;

public sealed partial class ScuInterpreter
{

    private readonly ScuRegisters _registers = new();
    private readonly DspRegisters _dsp = new();
    private readonly int[] _incrementFlags = new int[4];
    private readonly BreakpointState _breakpoints = new();
    private readonly DspInterface _dspInterface;
    private readonly Sh2Bus _masterMemory;
    private readonly Action<uint, uint> _writeNotify;
    private readonly Action<int, int> _sendMasterInterrupt;
    private readonly bool _useDmaTiming;
    public ScuDmaMemory? DmaMemory { get; set; }

    public ScuInterpreter(
        Sh2Bus masterMemory,
        Action<uint, uint> writeNotify,
        Action<int, int> sendMasterInterrupt,
        bool useDmaTiming)
    {
        _masterMemory = masterMemory;
        _writeNotify = writeNotify;
        _sendMasterInterrupt = sendMasterInterrupt;
        _useDmaTiming = useDmaTiming;
        for (int i = 0; i < MaxBreakpoints; i++)
            _breakpoints.CodeBreakpoints[i].Address = uint.MaxValue;
        _breakpoints.NumberOfCodeBreakpoints = 0;
        _breakpoints.BreakpointCallback = null;
        _breakpoints.InBreakpoint = 0;

        _dspInterface = InitializeDspInterface();
    }

}
