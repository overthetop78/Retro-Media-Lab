using RetroMediaLab.Chips.Common.Memory;
using System.IO;


namespace RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2;

internal static unsafe partial class PvrMemory
{


    public static partial void TaWrite(PvrYuvDecoder yuv, uint address, MemoryBurst32* data, uint count);
    internal static partial void WriteStoreQueueData(PvrGraphicsModule module, uint address, MemoryBurst32* queue, uint lowerAccessMode, uint upperAccessMode);

    internal static partial T Read32<T>(PvrGraphicsModule module, uint address) where T : unmanaged;
    public static partial void Write32<T>(PvrGraphicsModule module, uint address, T data, bool internalWrite = false) where T : unmanaged;
    internal static partial T ReadArea4<T>(PvrGraphicsModule module, uint address, uint accessMode) where T : unmanaged;
    internal static partial void WriteArea4<T>(PvrGraphicsModule module, uint address, T data, uint accessMode) where T : unmanaged;
}
