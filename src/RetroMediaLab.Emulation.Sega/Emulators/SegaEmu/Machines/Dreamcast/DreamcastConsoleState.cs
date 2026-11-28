using System.IO;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal static class DreamcastConsoleState
{
    private static byte _atomiswaveMapleDevices;
    private static readonly ulong[] CoinChuteTimes = new ulong[4];
    private static bool _atomiswaveRamTestSkipped;
    private static int _dmaTag;
    private static int _dmaStart = -1;

    internal static void ResetDma()
    {
        _dmaTag = 0;
        _dmaStart = -1;
    }

    internal static void SerializeSystemPeripherals(BinaryWriter writer)
    {
        writer.Write(_atomiswaveMapleDevices);
        foreach (ulong time in CoinChuteTimes)
            writer.Write(time);
        writer.Write(_atomiswaveRamTestSkipped);
        writer.Write(_dmaTag);
        writer.Write(_dmaStart);
        writer.Write(-1);
    }

    internal static void DeserializeSystemPeripherals(DreamcastStateDeserializer deserializer)
    {
        BinaryReader reader = deserializer.Reader;
        DreamcastStateVersion version = deserializer.Version;
        _atomiswaveMapleDevices = reader.ReadByte();
        if (version >= DreamcastStateVersion.V20)
        {
            for (int index = 0; index < CoinChuteTimes.Length; index++)
                CoinChuteTimes[index] = reader.ReadUInt64();
            _atomiswaveRamTestSkipped = reader.ReadBoolean();
        }

        if (version >= DreamcastStateVersion.V27)
            deserializer.Skip(4 + sizeof(uint), DreamcastStateVersion.V51);
        if (version >= DreamcastStateVersion.V34)
            deserializer.Skip<bool>(DreamcastStateVersion.V51);

        if (version >= DreamcastStateVersion.V45)
        {
            int tag = reader.ReadInt32();
            int start = reader.ReadInt32();
            if (reader.ReadInt32() != -1)
                throw new DreamcastStateException("Active cartridge DMA in a Dreamcast console state");
            _dmaTag = tag;
            _dmaStart = start;
        }
    }
}
