using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;
using RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;
using RetroMediaLab.Chips.Video.Sega.VDP;
using System.Buffers.Binary;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Sg1000;
internal sealed partial class Sg1000IIRamExpansionMachine
{
    public const string StateVersion = "SEGAEMU 00000005";
    private ReadOnlySpan<byte> StateSignature => "SEGAEMU 00000005"u8;
    private int MachineContextSize => 0;

    private void SaveMachineContext(Span<byte> state)
    {
    }

    private bool CanLoadMachineContext(ReadOnlySpan<byte> state) => state.IsEmpty;
    private void LoadMachineContext(ReadOnlySpan<byte> state)
    {
    }

    private int ReadMachineContextLength(ReadOnlySpan<byte> state) => MachineContextSize;
    private void RestoreMachineContextMapping()
    {
    }

    private void ResetMachineContext()
    {
    }

    private static int Z80ContextSize => CpuZ80<Sg1000IIRamExpansionMachine>.ContextSize;
    public int StateSize => LegacyStateSize + SegaInput.ContextSize + MachineContextSize;
    private int LegacyStateSize => 17 + ((0x2000)) + 16 + Vdp.ContextSize + _sound.ContextSize + Z80ContextSize + (((_sms.ContextSize)));

    public int SaveState(Span<byte> state)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (state.Length < StateSize)
            throw new ArgumentException("State buffer is too short.", nameof(state));
        int offset = 0;
        WriteStateBytes(state, ref offset, StateSignature);
        state[offset++] = system_hw;
        WriteStateBytes(state, ref offset, work_ram.AsSpan(0, (8192)));
        WriteStateBytes(state, ref offset, _input.IoRegisters.Span);
        offset += _vdp.SaveContext(state[offset..]);
        offset += _sound.SaveContext(state[offset..]);
        SaveZ80(state.Slice(offset, Z80ContextSize));
        offset += Z80ContextSize;
        offset += (_sms.SaveContext(state[offset..]));
        offset += _input.SaveContext(state[offset..]);
        SaveMachineContext(state.Slice(offset, MachineContextSize));
        offset += MachineContextSize;
        return offset;
    }

    public int LoadState(Span<byte> state)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (state.Length < 17 || state[16] != system_hw)
            return 0;
        if (!state[..16].SequenceEqual(StateSignature))
            return 0;
        const bool withInput = true;
        int legacyLength = LegacyStateSize;
        int machineOffset = legacyLength + (withInput ? SegaInput.ContextSize : 0);
        if (state.Length < machineOffset)
            return 0;
        int machineLength = ReadMachineContextLength(state[machineOffset..]);
        if (machineLength < 0 || machineLength > state.Length - machineOffset)
            return 0;
        bool withMachine = machineLength != 0;
        if (withMachine && !CanLoadMachineContext(state.Slice(machineOffset, machineLength)))
            return 0;
        int soundOffset = 17 + ((0x2000)) + 16 + Vdp.ContextSize;
        if (!_sound.CanLoadContext(state[soundOffset..]))
            return 0;
        if (withInput && (!SegaInput.CanLoadContext(state[legacyLength..]) || state[legacyLength + 1] != system_hw))
            return 0;
        byte hardwareVersion = _input.IoRegisters.Span[0];
        int offset = 17;
        bool completed = false;
        try
        {
            Reset();
            if (withInput)
                _input.LoadContext(state[legacyLength..]);
            if (withMachine)
                LoadMachineContext(state.Slice(machineOffset, machineLength));
            else
                ResetMachineContext();
            ReadStateBytes(state, ref offset, work_ram.AsSpan(0, (8192)));
            ReadStateBytes(state, ref offset, _input.IoRegisters.Span);
            _input.IoRegisters.Span[0] = hardwareVersion;
            offset += _vdp.LoadContext(state[offset..]);
            offset += _sound.LoadContext(state[offset..], restoreOutput: false);
            psg_config(0, psg_preamp, (_input.IoRegisters.Span[6]));
            LoadZ80(state.Slice(offset, Z80ContextSize));
            offset += Z80ContextSize;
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
        finally
        {
            if (!completed)
                Dispose();
        }
    }

    private void SaveZ80(Span<byte> state) => _z80.SaveContext(state);
    private void LoadZ80(ReadOnlySpan<byte> state) => _z80.LoadContext(state);
    private static void WriteStateBytes(Span<byte> state, ref int offset, ReadOnlySpan<byte> bytes)
    {
        bytes.CopyTo(state[offset..]);
        offset += bytes.Length;
    }

    private static void ReadStateBytes(ReadOnlySpan<byte> state, ref int offset, Span<byte> bytes)
    {
        state.Slice(offset, bytes.Length).CopyTo(bytes);
        offset += bytes.Length;
    }
}
