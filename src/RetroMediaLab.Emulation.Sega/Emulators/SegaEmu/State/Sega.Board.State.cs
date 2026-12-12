using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Buses;

using RetroMediaLab.Chips.CPU.Motorola.M68000.Execution;
using RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction;

using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;
using RetroMediaLab.Chips.Video.Sega.VDP;

using System.Buffers.Binary;
using System.Text;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Boards;

internal abstract partial class SegaBoard
{
    public const string StateVersion = "SEGAEMU 00000005";
    protected virtual ReadOnlySpan<byte> StateSignature => "SEGAEMU 00000005"u8;
    protected virtual int MachineContextSize => _mega32X is null ? 0 : Machines.ThirtyTwoX.Hardware.Mega32X.ContextSize;
    protected virtual void SaveMachineContext(Span<byte> state) { _mega32X?.SaveContext(state); }
    protected virtual bool CanLoadMachineContext(ReadOnlySpan<byte> state) => _mega32X is null ? state.IsEmpty : Machines.ThirtyTwoX.Hardware.Mega32X.CanLoadContext(state);
    protected virtual void LoadMachineContext(ReadOnlySpan<byte> state) { _mega32X?.LoadContext(state); }
    protected virtual int ReadMachineContextLength(ReadOnlySpan<byte> state) => MachineContextSize;
    protected virtual void RestoreMachineContextMapping() { }
    protected virtual void ResetMachineContext() { _mega32X?.Reset(); }
    private static int Z80ContextSize => IntPtr.Size == 8 ? 88 : 76;
    public int StateSize => LegacyStateSize + SegaInput.ContextSize + MachineContextSize;
    private int LegacyStateSize => 17 + (SystemHardware.IsSixteenBit(system_hw) ? 0x12000 + 5 + Cpu68000<MegaDriveCpuBus>.ContextSize : 0x2000) +
        16 + Vdp.ContextSize + _sound.ContextSize + Z80ContextSize +
        (system_hw == SystemHardware.MegaCd ? 4 + _cd.ContextSize : SystemHardware.IsSixteenBit(system_hw) ? _md.ContextSize : _sms.ContextSize);

    public int SaveState(Span<byte> state)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (state.Length < StateSize) throw new ArgumentException("State buffer is too short.", nameof(state));
        int offset = 0;
        WriteStateBytes(state, ref offset, StateSignature); state[offset++] = system_hw;
        bool md = SystemHardware.IsSixteenBit(system_hw);
        WriteStateBytes(state, ref offset, work_ram.AsSpan(0, md ? 65536 : 8192));
        if (md)
        {
            WriteStateBytes(state, ref offset, zram); state[offset++] = zstate;
            PutState32(state, ref offset, zbank);
        }
        WriteStateBytes(state, ref offset, _input.IoRegisters.Span);
        offset += _vdp.SaveContext(state[offset..]);
        offset += _sound.SaveContext(state[offset..]);
        if (md)
        {
            offset += _mainCpu.SaveContext(state[offset..]);
        }
        SaveZ80(state.Slice(offset, Z80ContextSize)); offset += Z80ContextSize;
        if (system_hw == SystemHardware.MegaCd)
        {
            WriteStateBytes(state, ref offset, "SCD!"u8);
            offset += _cd.SaveContext(state[offset..]);
        }
        else offset += md ? _md.SaveContext(state[offset..]) : _sms.SaveContext(state[offset..]);
        offset += _input.SaveContext(state[offset..]);
        SaveMachineContext(state.Slice(offset, MachineContextSize)); offset += MachineContextSize;
        return offset;
    }

    public int LoadState(Span<byte> state)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (state.Length < 17 || state[16] != system_hw) return 0;
        if (!state[..16].SequenceEqual(StateSignature)) return 0;
        const bool withInput = true;
        int legacyLength = LegacyStateSize;
        int machineOffset = legacyLength + (withInput ? SegaInput.ContextSize : 0);
        if (state.Length < machineOffset) return 0;
        int machineLength = ReadMachineContextLength(state[machineOffset..]);
        if (machineLength < 0 || machineLength > state.Length - machineOffset) return 0;
        bool withMachine = machineLength != 0;
        if (withMachine && !CanLoadMachineContext(state.Slice(machineOffset, machineLength))) return 0;
        bool md = SystemHardware.IsSixteenBit(system_hw);
        int soundOffset = 17 + (md ? 0x12000 + 5 : 0x2000) + 16 + Vdp.ContextSize;
        if (!_sound.CanLoadContext(state[soundOffset..])) return 0;
        if (system_hw == SystemHardware.MegaCd)
        {
            int marker = soundOffset + _sound.ContextSize + Cpu68000<MegaDriveCpuBus>.ContextSize + Z80ContextSize;
            if (!state.Slice(marker, 4).SequenceEqual("SCD!"u8) ||
                !_cd.CanLoadContext(state.Slice(marker + 4, legacyLength - marker - 4))) return 0;
        }
        if (withInput && (!SegaInput.CanLoadContext(state[legacyLength..]) || state[legacyLength + 1] != system_hw)) return 0;
        string version = Encoding.ASCII.GetString(state[..16]);
        byte hardwareVersion = _input.IoRegisters.Span[0];
        int offset = 17;
        bool completed = false;
        try
        {
            Reset();
            if (withInput) _input.LoadContext(state[legacyLength..]);
            if (withMachine) LoadMachineContext(state.Slice(machineOffset, machineLength));
            else ResetMachineContext();
            for (int i = 0xc0; md && i < 0xe0; i += 8)
            {
                memory_map[i].read8 = vdp_read_byte; memory_map[i].read16 = vdp_read_word;
                memory_map[i].write8 = vdp_write_byte; memory_map[i].write16 = vdp_write_word;
                zbank_memory_map[i].read = zbank_read_vdp; zbank_memory_map[i].write = zbank_write_vdp;
            }

            ReadStateBytes(state, ref offset, work_ram.AsSpan(0, md ? 65536 : 8192));
            if (md)
            {
                ReadStateBytes(state, ref offset, zram); zstate = state[offset++];
                zbank = GetState32(state, ref offset);
                memory_map[0xa0].read8 = zstate == 3 ? z80_read_byte : m68k_read_bus_8;
                memory_map[0xa0].read16 = zstate == 3 ? z80_read_word : m68k_read_bus_16;
                memory_map[0xa0].write8 = zstate == 3 ? z80_write_byte : m68k_unused_8_w;
                memory_map[0xa0].write16 = zstate == 3 ? z80_write_word : m68k_unused_16_w;
            }
            ReadStateBytes(state, ref offset, _input.IoRegisters.Span);
            _input.IoRegisters.Span[0] = hardwareVersion;
            offset += _vdp.LoadContext(state[offset..]);
            offset += _sound.LoadContext(state[offset..], restoreOutput: false);
            psg_config(0, psg_preamp, md ? 0xffu : _input.IoRegisters.Span[6]);
            if (md)
            {
                offset += _mainCpu.LoadContext(state[offset..]);
            }
            LoadZ80(state.Slice(offset, Z80ContextSize)); offset += Z80ContextSize;
            if (system_hw == SystemHardware.MegaCd)
            {
                // The complete block boundary and marker were checked before Reset.
                offset += 4;
                offset += _cd.LoadContext(state[offset..], version);
            }
            else if (md) offset += _md.LoadContext(state[offset..]);
            else
            {
                offset += _sms.LoadContext(state[offset..]);
                _sms.Switch(unchecked((byte)~_input.IoRegisters.Span[14]));
            }
            // Nothing may clear or inject an amplitude after this owner restores its buffers.
            RestoreMachineContextMapping();
            _sound.RestoreOutputContext(state[soundOffset..]);
            completed = true;
            return offset + (withInput ? SegaInput.ContextSize : 0) + (withMachine ? machineLength : 0);
        }
        finally { if (!completed) Dispose(); }
    }

    private void SaveZ80(Span<byte> state)
    {
        state.Clear();
        int offset = 0;
        PutPair(state, ref offset, z80.pc); PutPair(state, ref offset, z80.sp); PutPair(state, ref offset, z80.af);
        PutPair(state, ref offset, z80.bc); PutPair(state, ref offset, z80.de); PutPair(state, ref offset, z80.hl);
        PutPair(state, ref offset, z80.ix); PutPair(state, ref offset, z80.iy); PutPair(state, ref offset, z80.wz);
        PutPair(state, ref offset, z80.af2); PutPair(state, ref offset, z80.bc2); PutPair(state, ref offset, z80.de2); PutPair(state, ref offset, z80.hl2);
        state[offset++] = (byte)z80.r; state[offset++] = (byte)z80.r2;
        state[offset++] = (byte)z80.iff1; state[offset++] = (byte)z80.iff2;
        state[offset++] = (byte)z80.halt; state[offset++] = (byte)z80.im; state[offset++] = (byte)z80.i;
        state[offset++] = (byte)z80.nmi_state; state[offset++] = (byte)z80.nmi_pending;
        state[offset++] = (byte)z80.irq_state; state[offset++] = (byte)z80.after_ei;
        offset = (offset + 3) & ~3; PutState32(state, ref offset, z80.cycles);
    }
    private void LoadZ80(ReadOnlySpan<byte> state)
    {
        int offset = 0;
        z80.pc = GetPair(state, ref offset); z80.sp = GetPair(state, ref offset); z80.af = GetPair(state, ref offset);
        z80.bc = GetPair(state, ref offset); z80.de = GetPair(state, ref offset); z80.hl = GetPair(state, ref offset);
        z80.ix = GetPair(state, ref offset); z80.iy = GetPair(state, ref offset); z80.wz = GetPair(state, ref offset);
        z80.af2 = GetPair(state, ref offset); z80.bc2 = GetPair(state, ref offset); z80.de2 = GetPair(state, ref offset); z80.hl2 = GetPair(state, ref offset);
        z80.r = state[offset++]; z80.r2 = state[offset++]; z80.iff1 = state[offset++]; z80.iff2 = state[offset++];
        z80.halt = state[offset++]; z80.im = state[offset++]; z80.i = state[offset++]; z80.nmi_state = state[offset++];
        z80.nmi_pending = state[offset++]; z80.irq_state = state[offset++]; z80.after_ei = state[offset++];
        offset = (offset + 3) & ~3; z80.cycles = GetState32(state, ref offset);
        z80.irq_callback = z80_irq_callback; z80.daisy = null;
    }
    private static void PutPair(Span<byte> state, ref int offset, CpuZ80Pair value) => PutState32(state, ref offset, unchecked((uint)value.Data));
    private static CpuZ80Pair GetPair(ReadOnlySpan<byte> state, ref int offset) => new() { Data = unchecked((int)GetState32(state, ref offset)) };
    private static void PutState32(Span<byte> state, ref int offset, uint value)
    { BinaryPrimitives.WriteUInt32LittleEndian(state[offset..], value); offset += 4; }
    private static uint GetState32(ReadOnlySpan<byte> state, ref int offset)
    { uint value = BinaryPrimitives.ReadUInt32LittleEndian(state[offset..]); offset += 4; return value; }
    private static void WriteStateBytes(Span<byte> state, ref int offset, ReadOnlySpan<byte> bytes)
    { bytes.CopyTo(state[offset..]); offset += bytes.Length; }
    private static void ReadStateBytes(ReadOnlySpan<byte> state, ref int offset, Span<byte> bytes)
    { state.Slice(offset, bytes.Length).CopyTo(bytes); offset += bytes.Length; }
}
