using System.IO;
using RetroMediaLab.Chips.Memory.Flash;

namespace RetroMediaLab.Chips.Dreamcast.Holly;

internal static class NaomiSerialIds
{
    private static readonly X76F100SerialFlash MainSerialId = new();
    private static readonly X76F100SerialFlash RomSerialId = new();

    internal static void WriteBoardId(ushort value)
    {
        MainSerialId.WriteCs((value & 0x20) != 0);
        MainSerialId.WriteRst((value & 0x10) != 0);
        MainSerialId.WriteScl((value & 4) != 0);
        MainSerialId.WriteSda((value & 8) != 0);
    }

    internal static ushort ReadBoardId() =>
        (ushort)((MainSerialId.ReadSda() ? 8 : 0) | 1);

    internal static void WriteGameId(ushort value)
    {
        RomSerialId.WriteCs((value & 4) != 0);
        RomSerialId.WriteRst((value & 8) != 0);
        RomSerialId.WriteScl((value & 2) != 0);
        RomSerialId.WriteSda((value & 1) != 0);
    }

    internal static ushort ReadGameId() => RomSerialId.ReadSda() ? (ushort)0x8000 : (ushort)0;

    internal static void Initialize()
    {
        Span<byte> serialData = stackalloc byte[0x84];
        serialData.Clear();
        ReadOnlySpan<byte> resetAndPasswords =
        [
            0x19, 0x00, 0xaa, 0x55,
            0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
            0x69, 0x79, 0x68, 0x6b, 0x74, 0x6d, 0x68, 0x6d,
            0xa1, 0x09,
        ];
        resetAndPasswords.CopyTo(serialData);
        serialData.Slice(22, 30).Fill((byte)' ');
        serialData.Slice(52, 16).Fill((byte)'0');
        RomSerialId.SetData(serialData);
        MainSerialId.SetData(serialData);
    }

    internal static void SetGameSerialId(ReadOnlySpan<byte> data) => RomSerialId.SetData(data);
    internal static ReadOnlySpan<byte> GetGameSerialId() => RomSerialId.GetProtectedData();

    internal static void Reset()
    {
        MainSerialId.Reset();
        RomSerialId.Reset();
    }

    internal static void Serialize(BinaryWriter writer)
    {
        MainSerialId.Serialize(writer);
        RomSerialId.Serialize(writer);
    }

    internal static void Deserialize(BinaryReader reader)
    {
        MainSerialId.Deserialize(reader);
        RomSerialId.Deserialize(reader);
    }
}
