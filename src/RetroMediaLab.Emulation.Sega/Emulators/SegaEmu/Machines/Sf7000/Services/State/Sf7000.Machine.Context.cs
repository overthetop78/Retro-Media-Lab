using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;
using System.Buffers.Binary;
using System.IO;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Sf7000.Services;
internal sealed partial class Sf7000Machine
{
    private const int AdditionalRamStart = 8192;
    private const int AdditionalRamSize = 65536 - AdditionalRamStart;
    private int FixedMachineContextSize => 21 + AdditionalRamSize + KeyboardContextSize + _ports.ContextSize;
    private ReadOnlySpan<byte> StateSignature => "SF7000 000000001"u8;
    private int MachineContextSize => checked(FixedMachineContextSize + _drive.ContextSize);

    private void SaveMachineContext(Span<byte> state)
    {
        byte[] disk = _drive.SaveContext();
        int size = checked(FixedMachineContextSize + disk.Length);
        if (state.Length != size)
            throw new ArgumentException("Invalid SF-7000 state destination.", nameof(state));
        BinaryPrimitives.WriteUInt32LittleEndian(state, 0x53464d01);
        BinaryPrimitives.WriteInt32LittleEndian(state[4..], size);
        BinaryPrimitives.WriteUInt64LittleEndian(state[8..], _frameTick);
        state[16] = _iplVisible ? (byte)1 : (byte)0;
        BinaryPrimitives.WriteInt32LittleEndian(state[17..], disk.Length);
        int offset = 21;
        MachineWorkRam.Slice(AdditionalRamStart, AdditionalRamSize).CopyTo(state[offset..]);
        offset += AdditionalRamSize;
        SaveKeyboardContext(state.Slice(offset, KeyboardContextSize));
        offset += KeyboardContextSize;
        _ports.SaveContext(state.Slice(offset, _ports.ContextSize));
        offset += _ports.ContextSize;
        disk.CopyTo(state[offset..]);
    }

    private int ReadMachineContextLength(ReadOnlySpan<byte> state)
    {
        if (state.Length < 21 || BinaryPrimitives.ReadUInt32LittleEndian(state) != 0x53464d01)
            return -1;
        int length = BinaryPrimitives.ReadInt32LittleEndian(state[4..]);
        return length >= FixedMachineContextSize && length <= state.Length ? length : -1;
    }

    private bool CanLoadMachineContext(ReadOnlySpan<byte> state)
    {
        if (ReadMachineContextLength(state) != state.Length || state[16] > 1 || BinaryPrimitives.ReadInt32LittleEndian(state[17..]) != state.Length - FixedMachineContextSize)
            return false;
        int offset = 21 + AdditionalRamSize;
        if (!CanLoadKeyboardContext(state.Slice(offset, KeyboardContextSize)))
            return false;
        offset += KeyboardContextSize;
        if (!_ports.CanLoadContext(state.Slice(offset, _ports.ContextSize)))
            return false;
        offset += _ports.ContextSize;
        return _drive.CanLoadContext(state[offset..]);
    }

    private void LoadMachineContext(ReadOnlySpan<byte> state)
    {
        if (!CanLoadMachineContext(state))
            throw new InvalidDataException("Invalid SF-7000 machine context.");
        int offset = 21 + AdditionalRamSize;
        _drive.LoadContext(state[FixedMachineContextSize..]);
        LoadKeyboardContext(state.Slice(offset, KeyboardContextSize));
        offset += KeyboardContextSize;
        _ports.LoadContext(state.Slice(offset, _ports.ContextSize));
        state.Slice(21, AdditionalRamSize).CopyTo(MachineWorkRam.Slice(AdditionalRamStart, AdditionalRamSize));
        _frameTick = BinaryPrimitives.ReadUInt64LittleEndian(state[8..]);
        _iplVisible = state[16] != 0;
    }

    private void RestoreMachineContextMapping() => MapFlatZ80Memory(_iplVisible ? _ipl : null);
}
