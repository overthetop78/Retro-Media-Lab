using System.Buffers.Binary;
using RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Services.Configuration;

namespace RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Services;

public sealed partial class Upc82C711
{
    private const int ContextHeaderSize = 18;
    public int ContextSize => ContextHeaderSize + Upc82C711Configuration.ContextSize + Floppy.ContextSize;
    public byte[] SaveContext()
    {
        byte[] state = new byte[ContextSize];
        SaveContext(state);
        return state;
    }
    public void SaveContext(Span<byte> state)
    {
        if (state.Length < ContextSize) throw new ArgumentException("Short 82C711 context.", nameof(state));
        BinaryPrimitives.WriteUInt32LittleEndian(state, 0x82c70003);
        state[4] = _driveControl;
        state[5] = _rateControl;
        state[6] = (byte)((_driveTypeHigh ? 1 : 0) | (AlternatePrecompensation ? 2 : 0));
        state[7] = _masterReset ? (byte)1 : (byte)0;
        state[8] = _irq ? (byte)1 : (byte)0;
        state[9] = _drq ? (byte)1 : (byte)0;
        BinaryPrimitives.WriteUInt64LittleEndian(state[10..], _crystalTicks);
        Configuration.SaveContext(state.Slice(ContextHeaderSize, Upc82C711Configuration.ContextSize));
        Floppy.SaveContext(state[(ContextHeaderSize + Upc82C711Configuration.ContextSize)..]);
    }
    public bool CanLoadContext(ReadOnlySpan<byte> state) => state.Length >= ContextHeaderSize + Upc82C711Configuration.ContextSize &&
        BinaryPrimitives.ReadUInt32LittleEndian(state) == 0x82c70003 && state[5] <= 3 &&
        state[6] == ((_driveTypeHigh ? 1 : 0) | (AlternatePrecompensation ? 2 : 0)) && state[7] <= 1 && state[8] <= 1 && state[9] <= 1 &&
        Configuration.CanLoadContext(state.Slice(ContextHeaderSize, Upc82C711Configuration.ContextSize)) &&
        Floppy.CanLoadContext(state[(ContextHeaderSize + Upc82C711Configuration.ContextSize)..]);
    public void LoadContext(ReadOnlySpan<byte> state)
    {
        if (!CanLoadContext(state)) throw new ArgumentException("Invalid 82C711 context.", nameof(state));
        // Child loaders are silent and the entire composite was validated first.
        _generation++;
        Configuration.LoadContext(state.Slice(ContextHeaderSize, Upc82C711Configuration.ContextSize));
        Floppy.LoadContext(state[(ContextHeaderSize + Upc82C711Configuration.ContextSize)..]);
        _crystalTicks = BinaryPrimitives.ReadUInt64LittleEndian(state[10..]);
        _driveControl = state[4];
        _rateControl = state[5];
        _masterReset = state[7] != 0;
        _irq = state[8] != 0;
        _drq = state[9] != 0;
    }
}
