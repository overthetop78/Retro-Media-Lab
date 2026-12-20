using RetroMediaLab.Chips.Common.Memory;
using System.IO;


namespace RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2;

internal static unsafe partial class PvrMemory
{
    public static byte* ElanRam { get => PvrElan.Ram; set => PvrElan.Ram = value; }
    public static uint ElanRamSize => PvrElan.RamSize;

    public static uint ReadRegister(uint address) => PvrRegisters.Read(address);
    public static void WriteRegister(uint address, uint data) => PvrRegisters.Write(address, data);

    public static partial void TaWrite(uint address, MemoryBurst32* data, uint count);
    internal static partial void WriteStoreQueueData(uint address, MemoryBurst32* queue);
    internal static partial void YuvInit();
    internal static partial void YuvSerialize(BinaryWriter writer);
    internal static partial void YuvDeserialize(BinaryReader reader);
    internal static partial void YuvReset();

    internal static partial T Read32<T>(uint address) where T : unmanaged;
    public static partial void Write32<T>(uint address, T data, bool internalWrite = false) where T : unmanaged;
    internal static partial T ReadArea4<T>(uint address, bool upper) where T : unmanaged;
    internal static partial void WriteArea4<T>(uint address, T data, bool upper) where T : unmanaged;
}
