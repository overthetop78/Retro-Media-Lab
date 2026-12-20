using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Contracts;
using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Enums;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private Sh7095MemoryMode _memoryMode;

    /// <summary>Cached preserves the cache model; DirectMapped uses the Gens/PicoDrive external maps.</summary>
    public Sh7095MemoryMode MemoryMode
    {
        get => _memoryMode;
        set
        {
            if ((uint)value > (uint)Sh7095MemoryMode.DirectMapped) throw new ArgumentOutOfRangeException(nameof(value));
            if (_memoryMode == value) return;
            Cpu.ClearCodeCache(); _fetchMapVersion++; _memoryMode = value;
            _nativeReadPolicy[0] = value == Sh7095MemoryMode.Cached ? (byte)1 : (byte)0;
        }
    }
}
