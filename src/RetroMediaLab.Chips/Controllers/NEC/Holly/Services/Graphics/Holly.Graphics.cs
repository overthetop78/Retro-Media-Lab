using RetroMediaLab.Chips.Common.Memory;
using RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2;

namespace RetroMediaLab.Chips.Controllers.NEC.Holly;

public sealed partial class Holly
{
    public Holly(IHollyHost host, IHollyMapleBus maple)
        : this(host, new GraphicsModule(), maple) { }

    public uint ReadGraphicsRegister(uint address) => PvrMemory.ReadRegister(address);
    public void WriteGraphicsRegister(uint address, uint value) => PvrMemory.WriteRegister(address, value);
    public T ReadVideoMemory<T>(uint address) where T : unmanaged => PvrMemory.Read32<T>(address);
    public void WriteVideoMemory<T>(uint address, T value) where T : unmanaged =>
        PvrMemory.Write32(address, value, internalWrite: false);
    public T ReadGraphicsStream<T>(uint address, bool upper) where T : unmanaged => PvrMemory.ReadArea4<T>(address, upper);
    public void WriteGraphicsStream<T>(uint address, T value, bool upper) where T : unmanaged =>
        PvrMemory.WriteArea4(address, value, upper);

    public unsafe void WriteGraphicsStoreQueue(uint address, MemoryBurst32* data) =>
        PvrMemory.WriteStoreQueueData(address, data);

    private sealed unsafe class GraphicsModule : IHollyPvrDevice
    {
        public void WriteTa(uint address, MemoryBurst32* data, uint count) => PvrMemory.TaWrite(address, data, count);
        public void SubmitSort(MemoryBurst32* data, uint count) => PowerVr2Ta.VertexData(data, count);
        public void WriteTexture32(uint address, uint value) => PvrMemory.Write32(address, value, internalWrite: false);
        public void BindTextureAccessModes(uint[] registers, int firstRegister) =>
            PvrMemory.BindTextureAccessModes(registers, firstRegister);
        public void UnbindTextureAccessModes(uint[] registers) => PvrMemory.UnbindTextureAccessModes(registers);
    }
}
