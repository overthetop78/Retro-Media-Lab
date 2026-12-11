using System.IO;

namespace RetroMediaLab.Chips.Controllers.Sega.Holly;

public sealed unsafe partial class HollyMapleDma
{
    internal void Serialize(BinaryWriter writer)
    {
        writer.Write(DdtPendingReset);
        writer.Write(SdckbOccupied);
        writer.Write((uint)DmaOut.Count);
        foreach (var (address, start, count) in DmaOut)
        {
            writer.Write(address);
            writer.Write((uint)count);
            foreach (uint value in GetDmaReply(start, count))
                writer.Write(value);
        }
    }

    internal void Deserialize(BinaryReader reader, int version)
    {
        DdtPendingReset = reader.ReadBoolean();
        if (version >= HollyBusConstants.MapleOccupancyContextVersion)
            SdckbOccupied = reader.ReadBoolean();
        ClearDmaReplies();
        if (version >= HollyBusConstants.MapleRepliesContextVersion)
        {
            uint size = reader.ReadUInt32();
            try
            {
                if (size > MaximumDmaReplyCount)
                    throw new InvalidDataException(HollyDiagnostics.MapleDMAReplyCount);
                if (reader.BaseStream.CanSeek && size > (ulong)(reader.BaseStream.Length - reader.BaseStream.Position) / (2 * sizeof(uint)))
                    throw new InvalidDataException(HollyDiagnostics.MapleDMAReplyCount);
                for (uint i = 0; i < size; i++)
                {
                    uint address = reader.ReadUInt32();
                    uint wordCount = reader.ReadUInt32();
                    if (wordCount > DmaOutputWordCount)
                        throw new InvalidDataException(HollyDiagnostics.MapleDMAReplyLength);
                    if (reader.BaseStream.CanSeek && (ulong)wordCount * sizeof(uint) > (ulong)(reader.BaseStream.Length - reader.BaseStream.Position))
                        throw new InvalidDataException(HollyDiagnostics.MapleDMAReplyPayload);
                    Span<uint> words = ReserveDmaReply(address, (int)wordCount);
                    for (int word = 0; word < words.Length; word++)
                        words[word] = reader.ReadUInt32();
                }
            }
            catch { ClearDmaReplies(); throw; }
        }
    }
}
