using RetroMediaLab.Chips.Common.Memory;
using RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2;

namespace RetroMediaLab.Chips.Controllers.NEC.Holly;

public sealed partial class Holly
{
    public Holly(IHollyHost host, IHollyMapleBus maple)
        : this(host, new PvrGraphicsModule(), maple) { }

    public uint ReadGraphicsRegister(uint address) => _graphicsModule.Registers.Read(address);
    public void WriteGraphicsRegister(uint address, uint value) => _graphicsModule.Registers.Write(address, value);
    public T ReadVideoMemory<T>(uint address) where T : unmanaged => PvrMemory.Read32<T>(_graphicsModule, address);
    public void WriteVideoMemory<T>(uint address, T value) where T : unmanaged =>
        PvrMemory.Write32(_graphicsModule, address, value, internalWrite: false);
    public T ReadGraphicsStream<T>(uint address, bool upper) where T : unmanaged => PvrMemory.ReadArea4<T>(_graphicsModule, address, upper ? SB_LMMODE1 : SB_LMMODE0);
    public void WriteGraphicsStream<T>(uint address, T value, bool upper) where T : unmanaged =>
        PvrMemory.WriteArea4(_graphicsModule, address, value, upper ? SB_LMMODE1 : SB_LMMODE0);

#if RML_DYNAREC_COUNTERS
    internal Action<uint, nint>? ObserveGraphicsQueue { get; set; }
#endif

    public unsafe void WriteGraphicsStoreQueue(uint address, MemoryBurst32* data)
    {
#if RML_DYNAREC_COUNTERS
        ObserveGraphicsQueue?.Invoke(address, (nint)data);
#endif
        PvrMemory.WriteStoreQueueData(_graphicsModule, address, data, SB_LMMODE0, SB_LMMODE1);
    }

}
