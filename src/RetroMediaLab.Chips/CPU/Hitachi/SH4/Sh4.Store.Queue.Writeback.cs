using RetroMediaLab.Chips.Common.Memory;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed unsafe partial class Sh4AddressSpace
{
    private readonly uint[] QueueAddressTranslation = new uint[2];

    private void WriteTranslatedStoreQueue(uint destination, Sh4Context context, bool mmuEnabled)
    {
        uint address;
        if (mmuEnabled)
        {
            address = Mmu.TranslateStoreQueueWriteBack(destination);
        }
        else
        {
            uint queueAddress = QueueAddressTranslation[(destination >> 5) & 1];
            address = unchecked(queueAddress + (destination & ~31u));
        }

        if (((address >> 26) & 7) != 4)
        {
            WriteStoreQueueWithoutMmu(address, GetStoreQueue(context, destination));
        }
        else
        {
            WriteTileAcceleratorStoreQueue(address, context);
        }
    }

    private static void WriteStoreQueueRamMapped(uint destination, Sh4Context context)
    {
        nuint ram = context.StoreQueueBufferEnd + 0x0C000000;
        nuint address = ram + (destination & (context.AddressSpace.RamMask & ~31u));
        context.AddressSpace.PrepareManagedWrite(address, Sh4ContextLayout.StoreQueueSize);
        GetStoreQueue(context, destination).CopyTo(new Span<byte>((void*)address, Sh4ContextLayout.StoreQueueSize));
    }

    private void WriteStoreQueueRamUnmapped(uint destination, Sh4Context context)
    {
        nuint address = RamBuffer + (destination & (RamMask - 31));
        PrepareManagedWrite(address, Sh4ContextLayout.StoreQueueSize);
        GetStoreQueue(context, destination).CopyTo(new Span<byte>((void*)address, Sh4ContextLayout.StoreQueueSize));
    }

    private void WriteTileAcceleratorStoreQueue(uint address, Sh4Context context)
    {
        fixed (byte* queues = context.StoreQueues)
            ExternalMemoryMap.WriteStoreQueue(address, &((MemoryBurst32*)queues)[(address >> 5) & 1]);
    }

    internal void SetStoreQueueWriteHandler()
    {
        Sh4Context context = RecompilerContext;
        context.Data.StoreQueueWriter = 0; // Preserve the legacy layout slot, without an unused native entry.
        if ((CacheRegisters.MmuControl & 1) == 1)
        {
            context.ManagedStoreQueueWriter = &WriteStoreQueueMmu;

        }
        else
        {
            uint area = (CacheRegisters.QueueAddress0 >> 2) & 7;
            uint secondArea = (CacheRegisters.QueueAddress1 >> 2) & 7;
            QueueAddressTranslation[0] = unchecked((area << 26) - 0xE0000000u);
            QueueAddressTranslation[1] = unchecked((secondArea << 26) - 0xE0000000u);
            // A shared fast handler is valid only when both banks target the same area.
            if (area != secondArea)
                area = uint.MaxValue;
            switch (area)
            {
                case 3:
                    if (VirtualMemoryEnabled)
                    {
                        context.ManagedStoreQueueWriter = &WriteStoreQueueRamMapped;

                    }
                    else
                    {
                        context.ManagedStoreQueueWriter = &WriteStoreQueueUnmapped;

                    }
                    break;
                case 4:
                    context.ManagedStoreQueueWriter = &WriteStoreQueueTa;

                    break;
                default:
                    context.ManagedStoreQueueWriter = &WriteStoreQueueNoMmu;

                    break;
            }
        }
    }

    private static Span<byte> GetStoreQueue(Sh4Context context, uint address)
    {
        int index = (int)((address >> 5) & 1);
        return context.StoreQueues.Slice(index * Sh4ContextLayout.StoreQueueSize, Sh4ContextLayout.StoreQueueSize);
    }

    private static void WriteStoreQueueMmu(uint address, Sh4Context context) =>
        context.AddressSpace.WriteTranslatedStoreQueue(address, context, mmuEnabled: true);

    private static void WriteStoreQueueNoMmu(uint address, Sh4Context context) =>
        context.AddressSpace.WriteTranslatedStoreQueue(address, context, mmuEnabled: false);

    private static void WriteStoreQueueUnmapped(uint address, Sh4Context context) =>
        context.AddressSpace.WriteStoreQueueRamUnmapped(address, context);

    private static void WriteStoreQueueTa(uint address, Sh4Context context) =>
        context.AddressSpace.WriteTileAcceleratorStoreQueue(address, context);

}
