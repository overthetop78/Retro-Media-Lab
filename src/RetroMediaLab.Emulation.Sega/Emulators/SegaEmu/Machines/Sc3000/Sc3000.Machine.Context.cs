using System.Buffers.Binary;
using System.IO;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Sc3000;

internal partial class Sc3000Machine
{
    protected override ReadOnlySpan<byte> StateSignature => MachineStateSignature;
    protected override int MachineContextSize => ContextHeaderSize + AdditionalRamSize + KeyboardContextSize;

    protected override void SaveMachineContext(Span<byte> state)
    {
        if (state.Length != MachineContextSize) throw new ArgumentException(nameof(state));
        BinaryPrimitives.WriteUInt32LittleEndian(state, ContextSignature);
        state[BasicCartridgeFlagOffset] = HasBasicCartridge ? (byte)1 : (byte)0;
        MachineWorkRam.Slice(AdditionalRamStart, AdditionalRamSize).CopyTo(state[ContextHeaderSize..]);
        SaveKeyboardContext(state.Slice(ContextHeaderSize + AdditionalRamSize, KeyboardContextSize));
    }

    protected override bool CanLoadMachineContext(ReadOnlySpan<byte> state) =>
        state.Length == MachineContextSize &&
        BinaryPrimitives.ReadUInt32LittleEndian(state) == ContextSignature &&
        state[BasicCartridgeFlagOffset] == (HasBasicCartridge ? 1 : 0) &&
        CanLoadKeyboardContext(state.Slice(ContextHeaderSize + AdditionalRamSize, KeyboardContextSize));

    protected override void LoadMachineContext(ReadOnlySpan<byte> state)
    {
        if (!CanLoadMachineContext(state)) throw new InvalidDataException(nameof(state));
        state.Slice(ContextHeaderSize, AdditionalRamSize).CopyTo(MachineWorkRam[AdditionalRamStart..]);
        LoadKeyboardContext(state.Slice(ContextHeaderSize + AdditionalRamSize, KeyboardContextSize));
    }
}
