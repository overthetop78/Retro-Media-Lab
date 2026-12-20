using RetroMediaLab.Chips.Common.Memory;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using RetroMediaLab.Chips.Memory;

using static RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2.PvrRegisters;

namespace RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2;

internal static unsafe partial class PvrMemory
{
    internal static partial T Read32<T>(PvrGraphicsModule module, uint address) where T : unmanaged =>
        *(T*)(module.VramPointer + (Map32(module, address) & ~((uint)sizeof(T) - 1)));

    public static partial void Write32<T>(PvrGraphicsModule module, uint address, T data, bool internalWrite) where T : unmanaged
    {
        if (!internalWrite && sizeof(T) == 1)
        {
            Trace.TraceInformation($"{address:x8}: 8-bit VRAM writes are not possible");
            return;
        }

        address &= ~((uint)sizeof(T) - 1);
        uint vramAddress = address & module.VramMask;
        if (vramAddress >= module.Renderer.FramebufferWatchStart && vramAddress < module.Renderer.FramebufferWatchEnd)
            module.Renderer.FramebufferDirty = true;

        uint offset = Map32(module, address);
        lock (module.VramProtection.VramLock)
        {
            module.VramProtection.PrepareManagedWriteLocked(offset, (uint)sizeof(T));
            *(T*)(module.VramPointer + offset) = data;
        }
    }

    public static partial void TaWrite(PvrYuvDecoder yuv, uint address, MemoryBurst32* data, uint count)
    {
        if ((address & 0x800000) == 0)
            PowerVr2Ta.VertexData(yuv.Module, data, count);
        else
            yuv.WriteData(data, count);
    }

    internal static partial void WriteStoreQueueData(PvrGraphicsModule module, uint address, MemoryBurst32* queue, uint lowerAccessMode, uint upperAccessMode)
    {
        uint writeAddress = address & 0x01FFFFE0;
        if (writeAddress < 0x800000)
        {
            PowerVr2Ta.VertexData32(module, queue);
        }
        else if (writeAddress < 0x1000000)
        {
            module.Yuv.WriteData(queue, 1);
        }
        else
        {
            Debug.WriteLine($"Vram TAWriteSQ 0x{address:X} SB_LMMODE0 {lowerAccessMode}");
            bool path64Bit = ((address & 0x02000000) != 0
                ? upperAccessMode : lowerAccessMode) == 0;
            if (path64Bit)
            {
                uint offset = writeAddress & module.VramMask;
                lock (module.VramProtection.VramLock)
                {
                    module.VramProtection.PrepareManagedWriteLocked(offset, (uint)sizeof(MemoryBurst32));
                    var destination = (MemoryBurst32*)(module.VramPointer + offset);
                    *destination = *queue;
                }
            }
            else
            {
                for (uint i = 0; i < sizeof(MemoryBurst32); i += 4)
                    Write32(module, writeAddress + i, *(uint*)((byte*)queue + i));
            }
        }
    }

    private const uint VramBankBit = 0x400000;

    private static uint Map32(PvrGraphicsModule module, uint offset32)
    {
        uint staticBits = module.VramMask - (VramBankBit * 2 - 1) + 3;
        const uint offsetBits = (VramBankBit - 1) & ~3u;
        uint bank = (offset32 & VramBankBit) / VramBankBit;
        uint result = offset32 & staticBits;
        result |= (offset32 & offsetBits) * 2;
        result |= bank * 4;
        return result;
    }

    internal static partial T ReadArea4<T>(PvrGraphicsModule module, uint address, uint accessMode) where T : unmanaged
    {
        bool access32 = accessMode == 1;
        if (access32)
            return Read32<T>(module, address);
        else
            return *(T*)(module.VramPointer + (address & module.VramMask));
    }

    internal static partial void WriteArea4<T>(PvrGraphicsModule module, uint address, T data, uint accessMode) where T : unmanaged
    {
        bool access32 = accessMode == 1;
        if (access32)
            Write32(module, address, data);
        else
        {
            uint offset = address & module.VramMask;
            lock (module.VramProtection.VramLock)
            {
                module.VramProtection.PrepareManagedWriteLocked(offset, (uint)sizeof(T));
                *(T*)(module.VramPointer + offset) = data;
            }
        }
    }
}
