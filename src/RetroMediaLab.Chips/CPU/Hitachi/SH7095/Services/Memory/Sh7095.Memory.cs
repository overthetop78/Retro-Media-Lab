using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Contracts;
using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Enums;
using RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private Sh7095MemoryMode _memoryMode;

    /// <summary>DirectMapped delegates ordinary memory accesses to the external bus.</summary>
    public Sh7095MemoryMode MemoryMode
    {
        get => _memoryMode;
        set
        {
            if ((uint)value > (uint)Sh7095MemoryMode.DirectMapped) throw new ArgumentOutOfRangeException(nameof(value));
            if (_memoryMode == value) return;
            Cpu.ClearCodeCache(); _fetchMapVersion++; _memoryMode = value;
            _nativeReadPolicy[0] = value == Sh7095MemoryMode.Cached ? (byte)1 : (byte)0;
            if (_physicalBus is null && _external is ISh2NativeMappedBus)
                Cpu.UseNativeMappedReads = value == Sh7095MemoryMode.DirectMapped;
        }
    }
}
