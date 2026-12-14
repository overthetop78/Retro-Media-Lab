namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

public interface IMapleStatefulPeripheral
{
    byte Reply(int player, byte command, ReadOnlySpan<byte> request, Span<byte> response, out int length, out bool relay);
    void Serialize(BinaryWriter writer);
    void Deserialize(BinaryReader reader, int version);
}
