using M68000NativeConstants = RetroMediaLab.Chips.CPU.Motorola.M68000.Execution.M68000NativeConstants;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000.Execution;

public sealed partial class Cpu68000<TBus> where TBus : class, ICpu68000Bus
{
    private readonly TBus _bus;
    private readonly bool _prefetch;
    private readonly ushort[] _instructionCycles;
    public Cpu68000Configuration Configuration { get; }
    private readonly bool _addressErrors;
    private readonly uint[] _registers;
    private int JitStateBytes => _registers.Length * sizeof(uint);
    private readonly uint[] _stackPointers = new uint[5];
    private readonly uint[] _previousData = new uint[8];
    private readonly uint[] _previousAddress = new uint[8];
    private readonly ushort[] _exceptionCycles = new ushort[256];
    private readonly uint[] _interruptCycles = new uint[10];
    private ref Cpu68000State _state
        => ref Unsafe.As<uint, Cpu68000State>(ref _registers[M68000NativeConstants.RegisterCount]);
    private bool _irqLatency;
    private int _cycleRatio = 1;
    private int _cycleShift;
    private int MUL { get; }
    private const uint CPU_ADDRESS_MASK = 0x00ffffff;
    private ReadOnlySpan<ushort> CYC_INSTRUCTION => _instructionCycles;
    private ReadOnlySpan<ushort> CYC_EXCEPTION => _exceptionCycles;
    private ReadOnlySpan<uint> m68ki_cycle_interrupts => _interruptCycles;
    private uint[] REG_SP_BASE => _stackPointers;
    internal ref Cpu68000State State => ref _state;
    internal Span<uint> Registers => _registers.AsSpan(0, M68000NativeConstants.RegisterCount);
    internal Span<uint> StackPointers => _stackPointers;
    internal Span<uint> PreviousData => _previousData;
    internal Span<uint> PreviousAddress => _previousAddress;
    public int InstructionCycles => CYC_INSTRUCTION[(int)REG_IR];
    public static int ContextSize => Unsafe.SizeOf<Cpu68000State>() + (16 + 5 + 8 + 8) * sizeof(uint) + 1;

    public int SaveContext(Span<byte> destination)
    {
        if (destination.Length < ContextSize) throw new ArgumentException("The CPU context buffer is too short.", nameof(destination));
        int offset = 0;
        CopyContext(MemoryMarshal.AsBytes(MemoryMarshal.CreateReadOnlySpan(ref _state,1)), destination, ref offset);
        CopyContext(MemoryMarshal.AsBytes(_registers.AsSpan(0, M68000NativeConstants.RegisterCount)), destination, ref offset);
        CopyContext(MemoryMarshal.AsBytes(_stackPointers.AsSpan()), destination, ref offset);
        CopyContext(MemoryMarshal.AsBytes(_previousData.AsSpan()), destination, ref offset);
        CopyContext(MemoryMarshal.AsBytes(_previousAddress.AsSpan()), destination, ref offset);
        destination[offset++] = _irqLatency ? (byte)1 : (byte)0;
        return offset;
    }

    public int LoadContext(ReadOnlySpan<byte> source)
    {
        if (source.Length < ContextSize) throw new ArgumentException("The CPU context buffer is too short.", nameof(source));
        int offset = 0;
        RestoreContext(source, MemoryMarshal.AsBytes(MemoryMarshal.CreateSpan(ref _state,1)), ref offset);
        RestoreContext(source, MemoryMarshal.AsBytes(_registers.AsSpan(0, M68000NativeConstants.RegisterCount)), ref offset);
        RestoreContext(source, MemoryMarshal.AsBytes(_stackPointers.AsSpan()), ref offset);
        RestoreContext(source, MemoryMarshal.AsBytes(_previousData.AsSpan()), ref offset);
        RestoreContext(source, MemoryMarshal.AsBytes(_previousAddress.AsSpan()), ref offset);
        _irqLatency = source[offset++] != 0;
        return offset;
    }

    private static void CopyContext(ReadOnlySpan<byte> source, Span<byte> destination, ref int offset)
    {
        source.CopyTo(destination[offset..]); offset += source.Length;
    }
    private static void RestoreContext(ReadOnlySpan<byte> source, Span<byte> destination, ref int offset)
    {
        source.Slice(offset,destination.Length).CopyTo(destination); offset += destination.Length;
    }

    public Cpu68000(TBus bus, Cpu68000Configuration? configuration = null)
    {
        ArgumentNullException.ThrowIfNull(bus);
        Configuration = configuration ?? new();
        ArgumentOutOfRangeException.ThrowIfLessThan(Configuration.ClockMultiplier, 1);
        ArgumentOutOfRangeException.ThrowIfNegative(Configuration.RefreshPeriod);
        ArgumentOutOfRangeException.ThrowIfNegative(Configuration.RefreshStall);
        ArgumentOutOfRangeException.ThrowIfNegative(Configuration.RefreshSkipAdvance);
        ArgumentOutOfRangeException.ThrowIfNegative(Configuration.ResetRefreshAdvance);
        if (Configuration.RefreshPeriod == 0 && Configuration.RefreshStall != 0)
            throw new ArgumentException("A refresh stall requires a refresh period.", nameof(configuration));
        _bus = bus;
        int storage = M68000NativeConstants.StorageWords;
        if (bus is ICpu68000ProtectedMemoryBus) storage += M68000NativeConstants.BankCount;
        _registers = GC.AllocateArray<uint>(storage, pinned: true);
        _prefetch = Configuration.Prefetch;
        _addressErrors = Configuration.AddressErrors;
        MUL = Configuration.ClockMultiplier;
        _instructionCycles = Cpu68000Timing.GetInstructionCycles(MUL, InstructionClockCycles);
        var exceptions = m68ki_exception_cycle_table_base;
        for (int i = 0; i < exceptions.Length; i++) _exceptionCycles[i] = checked((ushort)(exceptions[i] * MUL));
        var interrupts = m68ki_cycle_interrupts_base;
        for (int i = 0; i < interrupts.Length; i++) _interruptCycles[i] = checked(interrupts[i] * (uint)MUL);
    }
    public void SetCycleRatio(int ratio, int shift)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(shift);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(shift, 31);
        _cycleRatio = ratio;
        _cycleShift = shift;
        JitScratch(M68000NativeConstants.Temporary.ScaledClock) = ratio == 1L << shift ? 0u : 1u;
    }

    public uint GetRegister(Cpu68000Register register)
    {
        int index = (int)register;
        if ((uint)index < 16) return _registers[index];
        return register switch
        {
            Cpu68000Register.PC => REG_PC,
            Cpu68000Register.SR => m68ki_get_sr(),
            Cpu68000Register.SP => REG_SP,
            Cpu68000Register.USP => FLAG_S != 0 ? REG_USP : REG_SP,
            Cpu68000Register.ISP => FLAG_S != 0 ? REG_SP : REG_ISP,
            Cpu68000Register.PrefetchAddress => CPU_PREF_ADDR,
            Cpu68000Register.PrefetchData => CPU_PREF_DATA,
            Cpu68000Register.IR => REG_IR,
            _ => 0
        };
    }

    public void SetRegister(Cpu68000Register register, uint value)
    {
        int index = (int)register;
        if ((uint)index < 16) { _registers[index] = value; return; }
        switch (register)
        {
            case Cpu68000Register.PC: m68ki_jump(value); break;
            case Cpu68000Register.SR: m68ki_set_sr(value); break;
            case Cpu68000Register.SP: REG_SP = value; break;
            case Cpu68000Register.USP: if (FLAG_S != 0) REG_USP = value; else REG_SP = value; break;
            case Cpu68000Register.ISP: if (FLAG_S != 0) REG_SP = value; else REG_ISP = value; break;
            case Cpu68000Register.IR: REG_IR = value & 0xffff; break;
            case Cpu68000Register.PrefetchAddress: CPU_PREF_ADDR = value; break;
        }
    }

    public void SetIrq(uint level) => CPU_INT_LEVEL = level << 8;

    private void SetIrqDelayCore(uint level)
    {
        if (!_irqLatency)
        {
            if ((REG_IR & 0xf000) != 0x2000)
            {
                USE_CYCLES(CYC_INSTRUCTION[(int)REG_IR]);
                _irqLatency = true;
                try { REG_IR = m68ki_read_imm_16(); ExecuteInstruction(); }
                finally { _irqLatency = false; }
            }
            CPU_INT_LEVEL = level << 8;
        }
        m68ki_check_interrupts();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void FetchInstruction(bool track, int period, int stall)
    {
        if (track) _state.prev_pc = REG_PC;
        REG_IR = m68ki_read_imm_16();
        if (period > 0 && _state.cycles >= _state.refresh_cycles)
        {
            _state.refresh_cycles = unchecked(_state.cycles + period);
            _state.cycles = unchecked(_state.cycles + stall);
        }
    }

    private void RunToDeadline(uint cycles)
    {
        ref int exitRequested = ref _executionExitRequested;
        if (Volatile.Read(ref exitRequested) != 0) return;
        if (unchecked((uint)_state.cycles) >= cycles) return;
        m68ki_check_interrupts();
        if (CPU_STOPPED != 0) { _state.cycles = unchecked((int)cycles); return; }
        _state.cycle_end = cycles;
        bool addressFault = false;
        bool track = Configuration.TrackInstructionAddress;
        int period = Configuration.RefreshPeriod, stall = Configuration.RefreshStall;
        ReadOnlySpan<ushort> instructionCycles = _instructionCycles;
        try
        {
            while (true)
            {
                try
                {
                    if (addressFault) { addressFault = false; m68ki_exception_address_error(); }
                    while (unchecked((uint)_state.cycles) < cycles)
                    {
                        FetchInstruction(track, period, stall);
                        ExecuteInstruction();
                        // The caller accounts for the last completed instruction in both modes.
                        USE_CYCLES(instructionCycles[(int)REG_IR]);
                        if (_portableDisposePending || Volatile.Read(ref exitRequested) != 0) break;
                    }
                    break;
                }
                catch (AddressFault) { addressFault = true; }
            }
        }
        finally { _state.cycle_end = 0; }
    }

    public void Reset()
    {
        Interlocked.Exchange(ref _executionExitRequested, 0);
        CPU_STOPPED = 0;
        if (_addressErrors) CPU_RUN_MODE = RUN_MODE_BERR_AERR_RESET;
        FLAG_T1 = 0;
        FLAG_INT_MASK = 0x0700;
        CPU_INT_LEVEL = 0;
        _irqLatency = false;
        m68ki_set_s_flag(SFLAG_SET);
        if (Configuration.PrefetchResetAddress is uint resetAddress) CPU_PREF_ADDR = resetAddress;
        m68ki_jump(0);
        REG_SP = m68ki_read_imm_32();
        REG_PC = m68ki_read_imm_32();
        m68ki_jump(REG_PC);
        if (_addressErrors) CPU_RUN_MODE = RUN_MODE_NORMAL;
        USE_CYCLES(CYC_EXCEPTION[(int)EXCEPTION_RESET]);
        if (Configuration.RefreshPeriod is > 0 and var refresh) _state.refresh_cycles = unchecked(_state.cycles / refresh * refresh + refresh);
    }

    public void Halt() => CPU_STOPPED |= STOP_LEVEL_HALT;
    public void ClearHalt() => CPU_STOPPED &= ~STOP_LEVEL_HALT;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private int ScaledCycles(long value)
        => unchecked((int)((long)(int)value * _cycleRatio >> _cycleShift));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void USE_CYCLES(long value) { unchecked { _state.cycles += ScaledCycles(value); } }
    private void SET_CYCLES(uint value) => _state.cycles = unchecked((int)value);
    private void SKIP_BUS_REFRESH()
    {
        int advance = Configuration.RefreshSkipAdvance;
        if (advance != 0 && _bus.IsRefreshWindowElapsed(_state.cycles, _state.refresh_cycles))
            _state.refresh_cycles = unchecked(_state.refresh_cycles + advance);
    }
    private static int abs(int value) => value < 0 ? unchecked(-value) : value;
    private static int MAKE_INT_8(uint value) => unchecked((sbyte)value);
    private static int MAKE_INT_16(uint value) => unchecked((short)value);
    private static int MAKE_INT_32(uint value) => unchecked((int)value);
    private uint m68ki_tas_callback() => Configuration.WriteTasMemory ? 1u : 0u;
    private void m68ki_int_ack(uint level) => _bus.AcknowledgeInterrupt(level);

    private uint m68ki_read_imm_16()
    {
        unchecked
        {
            if (!_prefetch) { uint pc = REG_PC; REG_PC += 2; return m68k_read_immediate_16(pc); }
            if (REG_PC != CPU_PREF_ADDR) { CPU_PREF_ADDR = REG_PC; CPU_PREF_DATA = m68k_read_immediate_16(REG_PC); }
            uint value = CPU_PREF_DATA;
            REG_PC += 2;
            CPU_PREF_ADDR = REG_PC;
            CPU_PREF_DATA = m68k_read_immediate_16(REG_PC);
            return value;
        }
    }
    private uint m68ki_read_imm_32()
    {
        unchecked
        {
            if (!_prefetch) { uint pc = REG_PC; REG_PC += 4; return m68k_read_immediate_32(pc); }
            if (REG_PC != CPU_PREF_ADDR) { CPU_PREF_ADDR = REG_PC; CPU_PREF_DATA = m68k_read_immediate_16(REG_PC); }
            uint value = CPU_PREF_DATA;
            REG_PC += 2;
            value = (value << 16) | m68k_read_immediate_16(REG_PC);
            REG_PC += 2;
            CPU_PREF_ADDR = REG_PC;
            CPU_PREF_DATA = m68k_read_immediate_16(REG_PC);
            return value;
        }
    }

    private uint m68k_read_immediate_16(uint address)
    {
        if (_portableRequested && _useNativeStableCode && _portableFrontend is { } frontend &&
            frontend.TryReadCertifiedWord(address, out uint value)) return value;
        return _bus.ReadMapped16(address & CPU_ADDRESS_MASK);
    }
    private uint m68k_read_immediate_32(uint address) => (m68k_read_immediate_16(address) << 16) | m68k_read_immediate_16(unchecked(address + 2));
    private uint m68ki_read_pcrel_8(uint address) => _bus.ReadMapped8(address & CPU_ADDRESS_MASK);
    private uint m68ki_read_pcrel_16(uint address) => m68k_read_immediate_16(address);
    private uint m68ki_read_pcrel_32(uint address) => m68k_read_immediate_32(address);
    private uint m68ki_read_8(uint address) => _bus.Read8(address & CPU_ADDRESS_MASK);
    private uint m68ki_read_16(uint address)
    {
        m68ki_check_address_error(address, MODE_READ, FLAG_S | FUNCTION_CODE_USER_DATA);
        return _bus.Read16(address & CPU_ADDRESS_MASK);
    }
    private uint m68ki_read_32(uint address)
    {
        m68ki_check_address_error(address, MODE_READ, FLAG_S | FUNCTION_CODE_USER_DATA);
        uint value = _bus.Read16(address & CPU_ADDRESS_MASK) << 16;
        return value | _bus.Read16(unchecked(address + 2) & CPU_ADDRESS_MASK);
    }
    private void m68ki_write_8(uint address, uint value) => _bus.Write8(address & CPU_ADDRESS_MASK, value);
    private void m68ki_write_16(uint address, uint value)
    {
        m68ki_check_address_error(address, MODE_WRITE, FLAG_S | FUNCTION_CODE_USER_DATA);
        _bus.Write16(address & CPU_ADDRESS_MASK, value);
    }
    private void m68ki_write_32(uint address, uint value)
    {
        m68ki_check_address_error(address, MODE_WRITE, FLAG_S | FUNCTION_CODE_USER_DATA);
        _bus.Write16(address & CPU_ADDRESS_MASK, value >> 16);
        _bus.Write16(unchecked(address + 2) & CPU_ADDRESS_MASK, value & 0xffff);
    }
    private void m68ki_check_address_error(uint address, uint writeMode, uint functionCode)
    {
        if (_addressErrors && (address & 1) != 0 && _state.aerr_enabled != 0)
        {
            _state.aerr_address = address;
            _state.aerr_write_mode = writeMode;
            _state.aerr_fc = functionCode;
            throw new AddressFault();
        }
    }
    private sealed class AddressFault : Exception { }

    private ref uint DX => ref _registers[(REG_IR >> 9) & 7];
    private ref uint DY => ref _registers[REG_IR & 7];
    private ref uint AX => ref _registers[8 + ((REG_IR >> 9) & 7)];
    private ref uint AY => ref _registers[8 + (REG_IR & 7)];
    private ref uint REG_SP => ref _registers[15];
    private ref uint REG_USP => ref _stackPointers[0];
    private ref uint REG_ISP => ref _stackPointers[4];
    private ref uint REG_PC => ref _state.pc;
    private ref uint REG_IR => ref _state.ir;
    private ref uint FLAG_T1 => ref _state.t1_flag;
    private ref uint FLAG_S => ref _state.s_flag;
    private ref uint FLAG_X => ref _state.x_flag;
    private ref uint FLAG_N => ref _state.n_flag;
    private ref uint FLAG_Z => ref _state.not_z_flag;
    private ref uint FLAG_V => ref _state.v_flag;
    private ref uint FLAG_C => ref _state.c_flag;
    private ref uint FLAG_INT_MASK => ref _state.int_mask;
    private ref uint CPU_INT_LEVEL => ref _state.int_level;
    private ref uint CPU_STOPPED => ref _state.stopped;
    private ref uint CPU_PREF_ADDR => ref _state.pref_addr;
    private ref uint CPU_PREF_DATA => ref _state.pref_data;
    private ref uint CPU_INSTR_MODE => ref _state.instr_mode;
    private ref uint CPU_RUN_MODE => ref _state.run_mode;
}
