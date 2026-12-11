using System.IO;
using RetroMediaLab.Chips.Memory.Flash;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Naomi.Hardware.Serial;

internal sealed class NaomiSerialIds
{
    private readonly X76F100SerialFlash MainSerialId = new();
    private readonly X76F100SerialFlash RomSerialId = new();

    internal void WriteBoardId(ushort value)
    {
        MainSerialId.WriteCs((value & 0x20) != 0);
        MainSerialId.WriteRst((value & 0x10) != 0);
        MainSerialId.WriteScl((value & 4) != 0);
        MainSerialId.WriteSda((value & 8) != 0);
    }

    internal ushort ReadBoardId() =>
        (ushort)((MainSerialId.ReadSda() ? 8 : 0) | 1);

    internal void WriteGameId(ushort value)
    {
        RomSerialId.WriteCs((value & 4) != 0);
        RomSerialId.WriteRst((value & 8) != 0);
        RomSerialId.WriteScl((value & 2) != 0);
        RomSerialId.WriteSda((value & 1) != 0);
    }

    internal ushort ReadGameId() => RomSerialId.ReadSda() ? (ushort)0x8000 : (ushort)0;

    internal void Initialize()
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

    internal void SetGameSerialId(ReadOnlySpan<byte> data) => RomSerialId.SetData(data);
    internal ReadOnlySpan<byte> GetGameSerialId() => RomSerialId.GetProtectedData();

    internal void Reset()
    {
        MainSerialId.Reset();
        RomSerialId.Reset();
    }

    internal void Serialize(BinaryWriter writer)
    {
        MainSerialId.Serialize(writer);
        RomSerialId.Serialize(writer);
    }

    internal void Deserialize(BinaryReader reader)
    {
        MainSerialId.Deserialize(reader);
        RomSerialId.Deserialize(reader);
    }
}
