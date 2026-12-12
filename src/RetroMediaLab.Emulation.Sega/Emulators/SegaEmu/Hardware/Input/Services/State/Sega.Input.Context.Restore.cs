using System.Buffers.Binary;
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;
internal sealed partial class SegaInput
{
    public int LoadContext(ReadOnlySpan<byte> state)
    {
        if (!CanLoadContext(state)) throw new ArgumentException(SegaInputDiagnostics.UnsupportedContext, nameof(state));
        var r = new ContextReader(state);
        r.Byte(); system_hw = r.Byte();
        byte automatic = r.Byte(), primary = r.Byte();
        _deviceConfiguration = new(automatic, primary, r.Byte() != 0);
        r.Bytes(configuredPadTypes);
        r.Ints(old_system);
        r.Bytes(input.system);
        r.Bytes(input.dev);
        r.UShorts(input.pad);
        r.Shorts(input.analog);
        input.x_offset = r.Int();
        input.y_offset = r.Int();
        r.Bytes(io_reg);
        wayPlay.Latch = r.Byte();
        foreach (var device in activator) { device.State = r.Byte(); device.Counter = r.Byte(); }
        foreach (var device in gamepad) { device.State = r.Byte(); device.Counter = r.Byte(); device.Timeout = r.Byte(); device.Latency = r.UInt(); }
        foreach (var device in flipflop) { device.Latch = r.Byte(); device.Counter = r.Byte(); }
        foreach (var device in boards) { device.State = r.Byte(); device.Counter = r.Byte(); }
        foreach (var device in phasers) device.State = r.Byte(); justifier.State = r.Byte(); justifier.Port = r.Byte();
        foreach (var device in mice) { device.State = r.Byte(); device.Counter = r.Byte(); device.Wait = r.Byte(); }
        foreach (var device in paddle) { device.State = r.Byte(); device.Counter = r.Byte(); }
        foreach (var device in sportspad) { device.State = r.Byte(); device.Counter = r.Byte(); }
        foreach (var device in teamplayer) { device.State = r.Byte(); device.Counter = r.Byte(); r.Bytes(device.Table); }
        tablet.Axis = r.Byte(); tablet.Busy = r.Byte();
        foreach (var device in xe_1ap) { device.State = r.Byte(); device.Counter = r.Byte(); device.Latency = r.Byte(); }
        BindIoPorts();
        return r.Position;
    }

    private ref struct ContextReader
    {
        private ReadOnlySpan<byte> source;
        public ContextReader(ReadOnlySpan<byte> source) { this.source = source; Position = 0; }
        public int Position;
        public byte Byte() => source[Position++];
        public uint UInt() { uint value = BinaryPrimitives.ReadUInt32LittleEndian(source[Position..]); Position += 4; return value; }
        public int Int() { int value = BinaryPrimitives.ReadInt32LittleEndian(source[Position..]); Position += 4; return value; }
        public ushort UShort() { ushort value = BinaryPrimitives.ReadUInt16LittleEndian(source[Position..]); Position += 2; return value; }
        public void Bytes(Span<byte> values) { source.Slice(Position, values.Length).CopyTo(values); Position += values.Length; }
        public void Ints(Span<int> values) { for (int i = 0; i < values.Length; i++) values[i] = Int(); }
        public void UShorts(Span<ushort> values) { for (int i = 0; i < values.Length; i++) values[i] = UShort(); }
        public void Shorts(Span<short> values) { for (int i = 0; i < values.Length; i++) values[i] = unchecked((short)UShort()); }
    }
}
