namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed partial class Sh4CacheAndTlbController
{
    internal unsafe nuint PageTableEntryHighPointer
    {
        get
        {
            fixed (uint* registers = Registers)
                return (nuint)(registers + GetRegisterIndex(Sh4MemoryMappedRegisters.PageTableEntryHighAddress));
        }
    }

    internal partial void WriteQueueAddress(uint address, uint value);
}
