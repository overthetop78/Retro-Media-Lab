using System.Buffers.Binary;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Pico;

internal sealed partial class PicoMachine
{
    private int Z80ProgramCounter => BinaryPrimitives.ReadUInt16LittleEndian(_legacyZ80Context.AsSpan(PicoLegacyCpuConstants.ProgramCounterOffset));
    private int Z80StackPointer
    {
        get => BinaryPrimitives.ReadUInt16LittleEndian(_legacyZ80Context.AsSpan(PicoLegacyCpuConstants.StackPointerOffset));
        set => BinaryPrimitives.WriteUInt16LittleEndian(_legacyZ80Context.AsSpan(PicoLegacyCpuConstants.StackPointerOffset), unchecked((ushort)value));
    }
    private int Z80Hl
    {
        get => BinaryPrimitives.ReadUInt16LittleEndian(_legacyZ80Context.AsSpan(PicoLegacyCpuConstants.HlOffset));
        set => BinaryPrimitives.WriteUInt16LittleEndian(_legacyZ80Context.AsSpan(PicoLegacyCpuConstants.HlOffset), unchecked((ushort)value));
    }
    private int Z80RefreshCounter
    {
        get => _legacyZ80Context[PicoLegacyCpuConstants.RefreshOffset];
        set => _legacyZ80Context[PicoLegacyCpuConstants.RefreshOffset] = unchecked((byte)value);
    }
    private int Z80IrqState
    {
        get => _legacyZ80Context[PicoLegacyCpuConstants.IrqOffset];
        set => _legacyZ80Context[PicoLegacyCpuConstants.IrqOffset] = unchecked((byte)value);
    }
    private uint Z80Cycles
    {
        get => BinaryPrimitives.ReadUInt32LittleEndian(_legacyZ80Context.AsSpan(PicoLegacyCpuConstants.CyclesOffset));
        set => BinaryPrimitives.WriteUInt32LittleEndian(_legacyZ80Context.AsSpan(PicoLegacyCpuConstants.CyclesOffset), value);
    }

    private void SaveZ80(Span<byte> destination)
    {
        destination.Clear();
        _legacyZ80Context.AsSpan(0, PicoLegacyCpuConstants.FlagsEnd).CopyTo(destination);
        _legacyZ80Context.AsSpan(PicoLegacyCpuConstants.CyclesOffset, sizeof(uint))
            .CopyTo(destination[PicoLegacyCpuConstants.CyclesOffset..]);
    }

    private void LoadZ80(ReadOnlySpan<byte> source)
    {
        source[..PicoLegacyCpuConstants.FlagsEnd].CopyTo(_legacyZ80Context);
        source.Slice(PicoLegacyCpuConstants.CyclesOffset, sizeof(uint))
            .CopyTo(_legacyZ80Context.AsSpan(PicoLegacyCpuConstants.CyclesOffset));
    }
}
