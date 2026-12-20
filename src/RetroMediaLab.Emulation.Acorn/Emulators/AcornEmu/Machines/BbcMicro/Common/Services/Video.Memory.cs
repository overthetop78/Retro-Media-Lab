using VideoConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Constants.VideoConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services;

internal sealed partial class Video
{
    private byte ReadVideoMemory(int ma, int raster)
    {
        // IC39 additionne MA8..11 et le terme issu de C0/C1 et MA12.
        // ScreenWrap est le terme déjà choisi par le latch système de la carte.
        var high = (ma >> VideoConstants.MemoryHighShift) & VideoConstants.MemoryHighMask;
        if ((ma & VideoConstants.MemoryWrapSelect) != 0)
            high = (high + (ScreenWrap >> VideoConstants.MemoryHighAddressShift)) & VideoConstants.MemoryHighMask;
        int address;
        if ((ma & VideoConstants.MemoryTeletextSelect) != 0)
            address = VideoConstants.MemoryTeletextBase | (ma & VideoConstants.TeletextRamMask)
                | (_teletextHighBankOnly ? VideoConstants.MemoryTopBankBit << VideoConstants.MemoryHighAddressShift
                    : (high & VideoConstants.MemoryTopBankBit) << VideoConstants.MemoryHighAddressShift);
        else
            address = ((ma & VideoConstants.MemoryLowMask) << VideoConstants.MemoryRasterBits) | (high << VideoConstants.MemoryHighAddressShift) | (raster & VideoConstants.MemoryRasterMask);
        var offset = address & (_ram.Length - 1);
        return ReadMemory?.Invoke(offset) ?? _ram[offset];
    }
}
