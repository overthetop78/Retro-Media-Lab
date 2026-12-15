using System.Runtime.InteropServices;
using RetroMediaLab.Chips.Common.Dynarec;

namespace RetroMediaLab.Chips.Controllers.Sega.SCU;
public sealed partial class Scu
{
    [UnmanagedFunctionPointer(System.Runtime.InteropServices.CallingConvention.Cdecl)]
    private delegate uint DspNativeEntry(nint state);
    private sealed class DspBlock : IDisposable
    {
        internal readonly uint Generation;
        internal readonly int Slots;
        private readonly Native.ExecutableMemory _memory;
        private readonly DspNativeEntry _entry;
        internal DspBlock(uint generation, DspNativeTranslation translation, byte[] code)
        {
            Generation = generation;
            Slots = translation.Slots;
            var memory = Native.ExecutableMemory.Allocate(code.Length);
            bool ready = false;
            try
            {
                memory.Write(0, code);
                memory.Publish();
                _entry = Marshal.GetDelegateForFunctionPointer<DspNativeEntry>(memory.Address);
                _memory = memory;
                ready = true;
            }
            finally
            {
                if (!ready)
                    memory.Dispose();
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

        public void Dispose() => _memory.Dispose();
    }

    private ScuDspExecutionMode _dspExecutionMode;
    private DspBlock? []? _dspBlocks;
    private long[]? _dspNativeState;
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

    public void Dispose()
    {
        if (_disposed)
            return;
        _disposed = true;
        ClearDspBlocks();
        _dspNativeState = null;
    }

    private DspBlock GetDspBlock(byte pc)
    {
        _dspBlocks ??= new DspBlock[_dsp.ProgramRam.Length];
        var block = _dspBlocks[pc];
        if (block is not null && block.Generation == _dspProgramGeneration)
            return block;
        var replacement = CompileDspBlock(pc);
        block?.Dispose();
        _dspBlocks[pc] = replacement;
        return replacement;
    }

    private DspBlock CompileDspBlock(byte pc, uint? fetchedWord = null)
    {
        var translation = DspNativeTranslator.Translate(this, pc, fetchedWord);
        Native.Abi abi = Native.Platform.CallingConvention switch
        {
            Native.CallingConvention.WindowsX64 => Windows.X64.Abi,
            Native.CallingConvention.LinuxX64SystemV => Linux.X64.Abi,
            Native.CallingConvention.WindowsX86Cdecl => Windows.X86.Abi,
            Native.CallingConvention.LinuxX86Cdecl => Linux.X86.Abi,
            Native.CallingConvention.WindowsArm64 => Windows.Arm64.Abi,
            Native.CallingConvention.LinuxArm64 => Linux.Arm64.Abi,
            _ => throw new PlatformNotSupportedException()};
        byte[] code = Native.Platform.Architecture switch
        {
            Native.Architecture.X64 => DspX64Compiler.Compile(translation, abi),
            Native.Architecture.X86 => DspX86Compiler.Compile(translation, abi),
            Native.Architecture.Arm64 => DspArm64Compiler.Compile(translation, abi),
            _ => throw new PlatformNotSupportedException()};
        if (_dspNativeState is null || _dspNativeState.Length < translation.Slots)
            _dspNativeState = new long[translation.Slots];
        return new DspBlock(_dspProgramGeneration, translation, code);
    }

    private void ExportDspNativeState(long[] state)
    {
        state[(int)DspSlot.AC] = _dsp.AC.All;
        state[(int)DspSlot.P] = _dsp.P.All;
        state[(int)DspSlot.ALU] = _dsp.ALU.All;
        state[(int)DspSlot.Multiply] = _dsp.Multiply;
        state[(int)DspSlot.RX] = _dsp.RX;
        state[(int)DspSlot.RY] = _dsp.RY;
        state[(int)DspSlot.RA0] = _dsp.RA0;
        state[(int)DspSlot.WA0] = _dsp.WA0;
        state[(int)DspSlot.PC] = _dsp.PC;
        state[(int)DspSlot.TOP] = _dsp.TOP;
        state[(int)DspSlot.LOP] = _dsp.LOP;
        state[(int)DspSlot.Control] = _dsp.ProgControlPort.All;
        state[(int)DspSlot.Jump] = _dsp.JumpAddress;
        state[(int)DspSlot.Delayed] = _dsp.JumpDelayed ? 1 : 0;
        for (int i = 0; i < 4; i++)
            state[(int)DspSlot.CT0 + i] = _dsp.CT[i];
    }

    private void ImportDspNativeState(long[] state)
    {
        _dsp.AC.All = state[(int)DspSlot.AC];
        _dsp.P.All = state[(int)DspSlot.P];
        _dsp.ALU.All = state[(int)DspSlot.ALU];
        _dsp.Multiply = state[(int)DspSlot.Multiply];
        _dsp.RX = unchecked((int)state[(int)DspSlot.RX]);
        _dsp.RY = unchecked((int)state[(int)DspSlot.RY]);
        _dsp.RA0 = unchecked((uint)state[(int)DspSlot.RA0]);
        _dsp.WA0 = unchecked((uint)state[(int)DspSlot.WA0]);
        _dsp.PC = (byte)state[(int)DspSlot.PC];
        _dsp.TOP = (byte)state[(int)DspSlot.TOP];
        _dsp.LOP = (ushort)state[(int)DspSlot.LOP];
        _dsp.ProgControlPort.All = (uint)state[(int)DspSlot.Control];
        _dsp.JumpAddress = (uint)state[(int)DspSlot.Jump];
        _dsp.JumpDelayed = state[(int)DspSlot.Delayed] != 0;
        for (int i = 0; i < 4; i++)
            _dsp.CT[i] = (byte)state[(int)DspSlot.CT0 + i];
    }

    private unsafe void ExecuteDspCompiled(uint timing, ref int dmaCycles)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        while (timing > 0 && _dsp.ProgControlPort.EX != 0)
        {
            CheckDspBreakpoints();
            byte pc = _dsp.PC;
            uint instruction = _dsp.ProgramRam[pc];
            bool active = _dmaQueue[0].Status == DmaStatusActive;
            if (active)
            {
                ScuDmaTick(ref _dmaQueue[0]);
                dmaCycles -= (int)DspClockDivider;
            }

            bool changed = instruction != _dsp.ProgramRam[pc];
            using var fetchedBlock = changed ? CompileDspBlock(pc, instruction) : null;
            var block = fetchedBlock ?? GetDspBlock(pc);
            var state = _dspNativeState!;
            ExportDspNativeState(state);
            state[(int)DspSlot.Budget] = active || _breakpoints.NumberOfCodeBreakpoints != 0 ? 1 : timing;
            state[(int)DspSlot.Used] = 0;
            state[(int)DspSlot.Reason] = 0;
            uint used;
            fixed (long* registers = state)
            fixed (uint* md = &_dsp.MD[0, 0])
            fixed (uint* program = _dsp.ProgramRam)
            {
                state[(int)DspSlot.Md] = (nint)md;
                state[(int)DspSlot.Program] = (nint)program;
                try
                {
                    used = block.Execute((nint)registers);
                }
                finally
                {
                    ImportDspNativeState(state);
                }
            }

            long reason = state[(int)DspSlot.Reason];
            if (reason is DspNativeEndInterrupt or DspNativeEnd)
            {
                if (reason == DspNativeEndInterrupt)
                    SendDspEnd();
                _dsp.ProgControlPort.P = unchecked((byte)(_dsp.PC + 1));
                FinishCompiledDspStep();
                timing = 0;
                continue;
            }
            else if (reason >= DspNativeDmaBase)
            {
                ExecuteCompiledDspDma((int)reason - DspNativeDmaBase, (uint)state[(int)DspSlot.DmaInstruction]);
                FinishCompiledDspStep();
                used++;
            }

            timing -= used;
        }
    }

    private void CheckDspBreakpoints()
    {
        for (int i = 0; i < _breakpoints.NumberOfCodeBreakpoints; i++)
            if (_dsp.PC == _breakpoints.CodeBreakpoints[i].Address && _breakpoints.InBreakpoint == 0)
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
        _dsp.Multiply = ((long)_dsp.RX * _dsp.RY) & DspValueMask;
        _dsp.PC = unchecked((byte)(_dsp.PC + 1));
        if (_dsp.JumpAddress == uint.MaxValue)
            return;
        if (_dsp.JumpDelayed)
        {
            _dsp.PC = unchecked((byte)_dsp.JumpAddress);
            _dsp.JumpAddress = uint.MaxValue;
        }
        else
            _dsp.JumpDelayed = true;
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
