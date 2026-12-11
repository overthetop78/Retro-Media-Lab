using RetroMediaLab.Chips.Common.Memory;

namespace RetroMediaLab.Chips.Controllers.Sega.Holly;

public unsafe interface IHollyPvrDevice
{
    void WriteTa(uint address, MemoryBurst32* data, uint count);
    void SubmitSort(MemoryBurst32* data, uint count);
    void WriteTexture32(uint address, uint value);
    void BindTextureAccessModes(uint[] registers, int firstRegister);
    void UnbindTextureAccessModes(uint[] registers);
}
