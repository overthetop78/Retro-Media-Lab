using System.Buffers.Binary;
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;
internal sealed partial class SegaInput
{
    public int SaveContext(Span<byte> state)
    {
        if (state.Length < ContextSize) throw new ArgumentException(SegaInputDiagnostics.ContextTooShort, nameof(state));
        var w = new ContextWriter(state);
        w.Byte(ContextVersion); w.Byte(system_hw);
        w.Byte(_deviceConfiguration.AutomaticPadType); w.Byte(_deviceConfiguration.PrimaryDevice);
        w.Byte(_deviceConfiguration.AdditionalPads ? (byte)1 : (byte)0);
        w.Bytes(configuredPadTypes);
        w.Ints(old_system);
        w.Bytes(input.system);
        w.Bytes(input.dev);
        w.UShorts(input.pad);
        w.Shorts(input.analog);
        w.Int(input.x_offset);
        w.Int(input.y_offset);
        w.Bytes(io_reg);
        w.Byte(wayPlay.Latch);
        foreach (var device in activator) { w.Byte(device.State); w.Byte(device.Counter); }
        foreach (var device in gamepad) { w.Byte(device.State); w.Byte(device.Counter); w.Byte(device.Timeout); w.UInt(device.Latency); }
        foreach (var device in flipflop) { w.Byte(device.Latch); w.Byte(device.Counter); }
        foreach (var device in boards) { w.Byte(device.State); w.Byte(device.Counter); }
        foreach (var device in phasers) w.Byte(device.State); w.Byte(justifier.State); w.Byte(justifier.Port);
        foreach (var device in mice) { w.Byte(device.State); w.Byte(device.Counter); w.Byte(device.Wait); }
        foreach (var device in paddle) { w.Byte(device.State); w.Byte(device.Counter); }
        foreach (var device in sportspad) { w.Byte(device.State); w.Byte(device.Counter); }
        foreach (var device in teamplayer) { w.Byte(device.State); w.Byte(device.Counter); w.Bytes(device.Table); }
        w.Byte(tablet.Axis); w.Byte(tablet.Busy);
        foreach (var device in xe_1ap) { w.Byte(device.State); w.Byte(device.Counter); w.Byte(device.Latency); }
        if (w.Position != ContextSize) throw new InvalidOperationException(SegaInputDiagnostics.ContextSizeMismatch);
        return w.Position;
    }

    private ref struct ContextWriter
    {
        private Span<byte> target;
        public ContextWriter(Span<byte> target) { this.target = target; Position = 0; }
        public int Position;
        public void Byte(byte value) => target[Position++] = value;
        public void UInt(uint value) { BinaryPrimitives.WriteUInt32LittleEndian(target[Position..], value); Position += 4; }
        public void Int(int value) { BinaryPrimitives.WriteInt32LittleEndian(target[Position..], value); Position += 4; }
        public void UShort(ushort value) { BinaryPrimitives.WriteUInt16LittleEndian(target[Position..], value); Position += 2; }
        public void Bytes(ReadOnlySpan<byte> values) { values.CopyTo(target[Position..]); Position += values.Length; }
        public void Ints(ReadOnlySpan<int> values) { foreach (int value in values) Int(value); }
        public void UShorts(ReadOnlySpan<ushort> values) { foreach (ushort value in values) UShort(value); }
        public void Shorts(ReadOnlySpan<short> values) { foreach (short value in values) UShort(unchecked((ushort)value)); }
    }

}
