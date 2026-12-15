using System.Runtime.InteropServices;
using RetroMediaLab.Chips.Common.Dynarec;

namespace RetroMediaLab.Chips.Controllers.Yamaha.SCU;
public sealed partial class Scu
{
    [UnmanagedFunctionPointer(System.Runtime.InteropServices.CallingConvention.Cdecl)]
    private delegate uint DspNativeEntry(nint state);
    private sealed class DspBlock : IDisposable
    {
        internal readonly uint Generation;
        internal readonly int Slots;
        private readonly SafeHandle _memory;
        private readonly IDisposable? _unwind;
        private readonly DspNativeEntry _entry;
        internal DspBlock(uint generation, DspNativeTranslation translation, byte[] code, DspX64Frame? frame)
        {
            Generation = generation;
            Slots = translation.Slots;
            SafeHandle? memory = null;
            IDisposable? unwind = null;
            bool ready = false;
            try
            {
                if (frame is not null && OperatingSystem.IsWindows())
                    memory = X64.CodeBuffer.Create(code, frame.WindowsInfo());
                else
                {
                    var allocation = Native.ExecutableMemory.Allocate(code.Length);
                    memory = allocation;
                    allocation.Write(0, code);
                    allocation.Publish();
                    if (frame is not null && OperatingSystem.IsLinux())
                        unwind = Linux.Unwind.Register(allocation, frame.LinuxInfo(allocation.Address));
                }
                _entry = Marshal.GetDelegateForFunctionPointer<DspNativeEntry>(memory.DangerousGetHandle());
                _memory = memory;
                _unwind = unwind;
                ready = true;
            }
            finally
            {
                if (!ready)
                {
                    try { unwind?.Dispose(); }
                    finally { memory?.Dispose(); }
                }
            }
        }

        internal uint Execute(nint state)
        {
            bool borrowed = false;
            try
            {
                _memory.DangerousAddRef(ref borrowed);
                return _entry(state);
            }
            finally
            {
                if (borrowed)
                    _memory.DangerousRelease();
            }
        }

        public void Dispose()
        {
            try { _unwind?.Dispose(); }
            finally { _memory.Dispose(); }
        }
    }

    private ScuDspExecutionMode _dspExecutionMode;
    private DspBlock? []? _dspBlocks;
    private long[]? _dspNativeWork;
    private uint _dspProgramGeneration = 1;
    private bool _disposed;
    public ScuDspExecutionMode DspExecutionMode
    {
        get => _dspExecutionMode;
        set
        {
            if (value is not (ScuDspExecutionMode.Interpreter or ScuDspExecutionMode.X64 or ScuDspExecutionMode.X86 or ScuDspExecutionMode.Arm64))
                throw new ArgumentOutOfRangeException(nameof(value));
            if (value != ScuDspExecutionMode.Interpreter)
            {
                Native.Architecture required = value switch
                {
                    ScuDspExecutionMode.X64 => Native.Architecture.X64,
                    ScuDspExecutionMode.X86 => Native.Architecture.X86,
                    _ => Native.Architecture.Arm64
                };
                if (Native.Platform.Architecture != required)
                    throw new PlatformNotSupportedException();
                _ = Native.Platform.CallingConvention;
            }

            _dspExecutionMode = value;
        }
    }

    private void ClearDspBlocks()
    {
        if (_dspBlocks is null)
            return;
        for (int i = 0; i < _dspBlocks.Length; i++)
        {
            _dspBlocks[i]?.Dispose();
            _dspBlocks[i] = null;
        }
    }

    private void InvalidateDspProgram()
    {
        unchecked
        {
            _dspProgramGeneration++;
        }

        if (_dspProgramGeneration == 0)
        {
            ClearDspBlocks();
            _dspProgramGeneration = 1;
        }
    }

    private void WriteDspProgramWord(byte address, uint value)
    {
        if (_dsp.ProgramRam[address] == value)
            return;
        _dsp.ProgramRam[address] = value;
        if (_dspBlocks is null)
            return;
        for (int offset = 0; offset < DspCompiledBlockLength; offset++)
        {
            byte start = unchecked((byte)(address - offset));
            _dspBlocks[start]?.Dispose();
            _dspBlocks[start] = null;
        }
        _dspBlocks[DspProgramWords + address]?.Dispose();
        _dspBlocks[DspProgramWords + address] = null;
    }

    public void Dispose()
    {
        if (_disposed)
            return;
        _disposed = true;
        ClearDspBlocks();
        _dspNativeWork = null;
    }

    private DspBlock GetDspBlock(byte pc, bool single = false)
    {
        _dspBlocks ??= new DspBlock[DspProgramWords * DspBlockVariants];
        int index = pc + (single ? DspProgramWords : 0);
        var block = _dspBlocks[index];
        if (block is not null && block.Generation == _dspProgramGeneration)
            return block;
        var replacement = CompileDspBlock(pc, single: single);
        block?.Dispose();
        _dspBlocks[index] = replacement;
        return replacement;
    }

    private DspBlock CompileDspBlock(byte pc, uint? fetchedWord = null, bool single = false)
    {
        var translation = DspNativeTranslator.Translate(this, pc, fetchedWord, single);
        Native.Abi abi = Native.Platform.CallingConvention switch
        {
            Native.CallingConvention.WindowsX64 => Windows.X64.Abi,
            Native.CallingConvention.LinuxX64SystemV => Linux.X64.Abi,
            Native.CallingConvention.WindowsX86Cdecl => Windows.X86.Abi,
            Native.CallingConvention.LinuxX86Cdecl => Linux.X86.Abi,
            Native.CallingConvention.WindowsArm64 => Windows.Arm64.Abi,
            Native.CallingConvention.LinuxArm64 => Linux.Arm64.Abi,
            _ => throw new PlatformNotSupportedException()};
        DspX64Frame? frame = null;
        byte[] code = Native.Platform.Architecture switch
        {
            Native.Architecture.X64 => DspX64Compiler.Compile(translation, abi, out frame),
            Native.Architecture.X86 => DspX86Compiler.Compile(translation, abi),
            Native.Architecture.Arm64 => DspArm64Compiler.Compile(translation, abi),
            _ => throw new PlatformNotSupportedException()};
        if (_dspNativeWork is null || _dspNativeWork.Length < translation.Slots - (int)DspSlot.Md)
            _dspNativeWork = new long[translation.Slots - (int)DspSlot.Md];
        return new DspBlock(_dspProgramGeneration, translation, code, frame);
    }

    private unsafe void ExecuteDspCompiled(uint timing, ref int dmaCycles)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        while (timing > 0 && _dspHardware.ProgControlPort.EX != 0)
        {
            CheckDspBreakpoints();
            byte pc = _dspHardware.PC;
            uint instruction = _dsp.ProgramRam[pc];
            bool active = _dmaQueue[0].Status == DmaStatusActive;
            if (active)
            {
                ScuDmaTick(ref _dmaQueue[0]);
                dmaCycles -= (int)DspClockDivider;
            }

            bool changed = instruction != _dsp.ProgramRam[pc];
            bool single = changed || active || _breakpoints.NumberOfCodeBreakpoints != 0 || timing < DspBudgetGroupInstructions;
            using var fetchedBlock = changed ? CompileDspBlock(pc, instruction, single: true) : null;
            var block = fetchedBlock ?? GetDspBlock(pc, single);
            var state = _dspNativeWork!;
            state[DspWorkIndex(DspSlot.Budget)] = single ? 1 : timing;
            state[DspWorkIndex(DspSlot.Used)] = 0;
            state[DspWorkIndex(DspSlot.Reason)] = 0;
            uint used;
            fixed (long* registers = state)
            fixed (uint* md = &_dsp.MD[0, 0])
            fixed (DspHardwareState* hardware = &_dspHardware)
            {
                state[DspWorkIndex(DspSlot.Md)] = (nint)md;
                state[DspWorkIndex(DspSlot.Hardware)] = (nint)hardware;
                used = block.Execute((nint)registers);
            }

            long reason = state[DspWorkIndex(DspSlot.Reason)];
            if (reason is DspNativeEndInterrupt or DspNativeEnd)
            {
                if (reason == DspNativeEndInterrupt)
                    SendDspEnd();
                _dspHardware.ProgControlPort.P = unchecked((byte)(_dspHardware.PC + 1));
                FinishCompiledDspStep();
                timing = 0;
                continue;
            }
            else if (reason >= DspNativeDmaBase)
            {
                ExecuteCompiledDspDma((int)reason - DspNativeDmaBase, (uint)state[DspWorkIndex(DspSlot.DmaInstruction)]);
                FinishCompiledDspStep();
                used++;
            }

            timing -= used;
        }
    }

    private void CheckDspBreakpoints()
    {
        for (int i = 0; i < _breakpoints.NumberOfCodeBreakpoints; i++)
            if (_dspHardware.PC == _breakpoints.CodeBreakpoints[i].Address && _breakpoints.InBreakpoint == 0)
            {
                _breakpoints.InBreakpoint = 1;
                try
                {
                    _breakpoints.BreakpointCallback?.Invoke(_breakpoints.CodeBreakpoints[i].Address);
                }
                finally
                {
                    _breakpoints.InBreakpoint = 0;
                }
            }
    }

    private void FinishCompiledDspStep()
    {
        _dspHardware.Multiply = ((long)_dspHardware.RX * _dspHardware.RY) & DspValueMask;
        _dspHardware.PC = unchecked((byte)(_dspHardware.PC + 1));
        if (_dspHardware.JumpAddress == uint.MaxValue)
            return;
        if (_dspHardware.JumpDelayed != 0)
        {
            _dspHardware.PC = unchecked((byte)_dspHardware.JumpAddress);
            _dspHardware.JumpAddress = uint.MaxValue;
        }
        else
            _dspHardware.JumpDelayed = 1;
    }

    private void ExecuteCompiledDspDma(int kind, uint instruction)
    {
        switch (kind)
        {
            case 0:
                DspDma01(instruction);
                break;
            case 1:
                DspDma02(instruction);
                break;
            case 2:
                DspDma03(instruction);
                break;
            case 3:
                DspDma04(instruction);
                break;
            case 4:
                DspDma05(instruction);
                break;
            case 5:
                DspDma06(instruction);
                break;
            case 6:
                DspDma07(instruction);
                break;
            case 7:
                DspDma08(instruction);
                break;
        }
    }
}
