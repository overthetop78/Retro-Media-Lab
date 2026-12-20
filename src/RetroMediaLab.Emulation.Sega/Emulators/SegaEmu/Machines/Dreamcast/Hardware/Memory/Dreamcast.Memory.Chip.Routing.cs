using RetroMediaLab.Chips.Common.Memory;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Controllers.NEC.Holly;
using HollyChip = RetroMediaLab.Chips.Controllers.NEC.Holly.Holly;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Memory;

internal sealed unsafe partial class DreamcastMemoryMap
{
    public bool HandlePeripheralWriteFault(nuint address) => _holly.HandleGraphicsMemoryWrite(address);
    public void WriteStoreQueue(uint address, MemoryBurst32* data) => _holly.WriteGraphicsStoreQueue(address, data);

    int IHollyAddressMap.RegisterHandler(Func<uint, byte>? readByte, Func<uint, ushort>? readWord,
        Func<uint, uint>? readLong, Action<uint, byte>? writeByte,
        Action<uint, ushort>? writeWord, Action<uint, uint>? writeLong) =>
        _sh4.RegisterMemoryHandler(readByte, readWord, readLong, writeByte, writeWord, writeLong);
    void IHollyAddressMap.MapHandler(int handler, uint start, uint end) => _sh4.MapMemoryHandler(handler, start, end);
    void IHollyAddressMap.MapBlock(nuint address, uint start, uint end, uint mask) => _sh4.MapMemoryBlock(address, start, end, mask);
    void IHollyAddressMap.MapBlockMirror(nuint address, uint start, uint end, uint length) => _sh4.MapMemoryBlockMirror(address, start, end, length);
    void IHollyAddressMap.MirrorMapping(uint destination, uint source, uint count) => _sh4.MirrorMemoryMapping(destination, source, count);
}
