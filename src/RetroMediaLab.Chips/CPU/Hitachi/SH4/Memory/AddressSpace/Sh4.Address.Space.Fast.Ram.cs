namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed unsafe partial class Sh4AddressSpace
{
    internal bool DirectRamAccessActive
    {
        get
        {
#if SH4_STRICT_MODE
            if (_interpreterMemoryActive) return false;
#endif
            return Configuration.DynarecEnabled && !Mmu.Enabled;
        }
    }
}
