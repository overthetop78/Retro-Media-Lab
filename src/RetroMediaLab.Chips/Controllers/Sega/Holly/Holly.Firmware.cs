using System.IO;

namespace RetroMediaLab.Chips.Dreamcast.Holly;

public static class HollyFirmware
{
    public static void AttachG1Device(IHollyG1Device? device) => HollyG1Port.Device = device;
    public static void SetGdRomCommandInterrupt(bool asserted)
    {
        if (asserted) HollyInterruptController.RaiseInterrupt(HollyInterruptId.GdromCommand);
        else HollyInterruptController.CancelInterrupt(HollyInterruptId.GdromCommand);
    }
    public static void RaiseGdRomDmaInterrupt() => HollyInterruptController.RaiseInterrupt(HollyInterruptId.GdromDma);
    public static void ClearGdRomDmaInterrupt() => HollyInterruptController.CancelInterrupt(HollyInterruptId.GdromDma);
    public static void SetGdRomDmaStartAddress(uint address) => HollySystemBus.SB_GDSTARD = address;
    public static void SetLevel2NormalInterruptMask(uint mask) => HollySystemBus.SB_IML2NRM = mask;
    public static void WriteBoardId(ushort value) => NaomiSerialIds.WriteBoardId(value);
    public static ushort ReadBoardId() => NaomiSerialIds.ReadBoardId();
    public static void SerializeBoardSerialIds(BinaryWriter writer) => NaomiSerialIds.Serialize(writer);
    public static void DeserializeBoardSerialIds(BinaryReader reader) => NaomiSerialIds.Deserialize(reader);
    public static void Serialize(BinaryWriter writer) => HollySystemBus.Serialize(writer);
    public static void Deserialize(BinaryReader reader, int version) => HollySystemBus.Deserialize(reader, version);
}
