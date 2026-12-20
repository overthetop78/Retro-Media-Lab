using System.Buffers.Binary;

namespace RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Services.Configuration;

internal sealed partial class Upc82C711Configuration
{
    public const int ContextSize = 10;
    public void SaveContext(Span<byte> state)
    {
        if (state.Length < ContextSize) throw new ArgumentException("Short 82C711 configuration context.", nameof(state));
        BinaryPrimitives.WriteUInt32LittleEndian(state, 0x82c71101);
        _registers.CopyTo(state[4..]);
        state[8] = (byte)_unlockWrites;
        state[9] = (byte)_index;
    }
    public bool CanLoadContext(ReadOnlySpan<byte> state) => state.Length == ContextSize &&
        BinaryPrimitives.ReadUInt32LittleEndian(state) == 0x82c71101 && state[8] <= 2 && state[9] <= 15;
    public void LoadContext(ReadOnlySpan<byte> state)
    {
        if (!CanLoadContext(state)) throw new ArgumentException("Invalid 82C711 configuration context.", nameof(state));
        state.Slice(4,4).CopyTo(_registers);
        _unlockWrites = state[8];
        _index = state[9];
    }
}
