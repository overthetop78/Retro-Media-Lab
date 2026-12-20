namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaCd;

internal sealed partial class MegaCdThirtyTwoXMachine
{
    private struct MainCpuTiming
    {
        public int Cycles;
        public int RefreshDeadline;
        public uint RunDeadline;
        public uint SuspensionMask;
        public uint AddressErrorControl;
        public uint PollingProgramCounter;
        public uint PollingDeadline;
        public uint PollingFlags;
    }

    private int MainCycles
    {
        get => _mainCpuComponent is { } processor ? processor.Cycles : _eightBitMainTiming.Cycles;
        set
        {
            if (_mainCpuComponent is { } processor) processor.Cycles = value;
            else _eightBitMainTiming.Cycles = value;
        }
    }
    private int SubCycles { get => _cd.Cpu.Cycles; set => _cd.Cpu.Cycles = value; }

    private int MainRefreshDeadline
    {
        get => _mainCpuComponent is { } processor ? processor.RefreshDeadline : _eightBitMainTiming.RefreshDeadline;
        set
        {
            if (_mainCpuComponent is { } processor) processor.RefreshDeadline = value;
            else _eightBitMainTiming.RefreshDeadline = value;
        }
    }
    private int SubRefreshDeadline { get => _cd.Cpu.RefreshDeadline; set => _cd.Cpu.RefreshDeadline = value; }

    private uint MainRunDeadline
    {
        get => _mainCpuComponent is { } processor ? processor.RunDeadline : _eightBitMainTiming.RunDeadline;
        set
        {
            if (_mainCpuComponent is { } processor) processor.RunDeadline = value;
            else _eightBitMainTiming.RunDeadline = value;
        }
    }
    private uint SubRunDeadline { get => _cd.Cpu.RunDeadline; set => _cd.Cpu.RunDeadline = value; }

    private uint MainProgramCounter => _mainCpuComponent?.ProgramCounter ?? 0;
    private uint SubProgramCounter => _cd.Cpu.ProgramCounter;
    private uint MainSuspensionMask
    {
        get => _mainCpuComponent is { } processor ? processor.SuspensionMask : _eightBitMainTiming.SuspensionMask;
        set
        {
            if (_mainCpuComponent is { } processor) processor.SuspensionMask = value;
            else _eightBitMainTiming.SuspensionMask = value;
        }
    }
    private uint SubSuspensionMask { get => _cd.Cpu.SuspensionMask; set => _cd.Cpu.SuspensionMask = value; }

    private uint MainAddressErrorControl
    {
        get => _mainCpuComponent is { } processor ? processor.AddressErrorControl : _eightBitMainTiming.AddressErrorControl;
        set
        {
            if (_mainCpuComponent is { } processor) processor.AddressErrorControl = value;
            else _eightBitMainTiming.AddressErrorControl = value;
        }
    }
    private uint SubAddressErrorControl { get => _cd.Cpu.AddressErrorControl; set => _cd.Cpu.AddressErrorControl = value; }

    private uint MainPollingProgramCounter
    {
        get => _mainCpuComponent is { } processor ? processor.PollingProgramCounter : _eightBitMainTiming.PollingProgramCounter;
        set
        {
            if (_mainCpuComponent is { } processor) processor.PollingProgramCounter = value;
            else _eightBitMainTiming.PollingProgramCounter = value;
        }
    }
    private uint SubPollingProgramCounter { get => _cd.Cpu.PollingProgramCounter; set => _cd.Cpu.PollingProgramCounter = value; }

    private uint MainPollingDeadline
    {
        get => _mainCpuComponent is { } processor ? processor.PollingDeadline : _eightBitMainTiming.PollingDeadline;
        set
        {
            if (_mainCpuComponent is { } processor) processor.PollingDeadline = value;
            else _eightBitMainTiming.PollingDeadline = value;
        }
    }
    private uint SubPollingDeadline { get => _cd.Cpu.PollingDeadline; set => _cd.Cpu.PollingDeadline = value; }

    private uint MainPollingFlags
    {
        get => _mainCpuComponent is { } processor ? processor.PollingFlags : _eightBitMainTiming.PollingFlags;
        set
        {
            if (_mainCpuComponent is { } processor) processor.PollingFlags = value;
            else _eightBitMainTiming.PollingFlags = value;
        }
    }
    private uint SubPollingFlags { get => _cd.Cpu.PollingFlags; set => _cd.Cpu.PollingFlags = value; }

}
