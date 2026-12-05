using System.Diagnostics;
using System.Numerics;
using System.Runtime.InteropServices;
using RetroMediaLab.Chips.CPU.ARM.ARMv3.ARM7;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Dreamcast.Holly;
using static RetroMediaLab.Chips.Audio.Yamaha.AICA.AicaMemory;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal static unsafe partial class Aica
{
    private const uint InternalDmaRegisterEnd = 0x45C8;
    private static bool _internalDmaActive;

    private static void AicaInternalDma()
    {
        if (CommonData->DEXE == 0 || _internalDmaActive)
            return;

        bool clear = CommonData->DGATE != 0;
        bool toWave = CommonData->DDIR != 0;
        uint waveAddress = ((CommonData->DMEA_hi << 16) | (CommonData->DMEA_lo << 2)) & AicaInterface.RamMask;
        uint registerAddress = CommonData->DRGA << 2;
        uint length = CommonData->DLG;
        if (!clear || toWave)
            length = Math.Min(length, (AicaInterface.RamSize - waveAddress) / sizeof(uint));
        if (!clear || !toWave)
            length = Math.Min(length, registerAddress < InternalDmaRegisterEnd
                ? (InternalDmaRegisterEnd - registerAddress) / sizeof(uint) : 0);

        // Out-of-range transfers are outside Sega's programming contract. Bound them for
        // host safety; this does not assert that physical hardware truncates illegal DMA.
        _internalDmaActive = true;
        try
        {
            Debug.WriteLine($"AICA internal DMA: clear {clear} toWave {toWave} words {length:x}");
            if (clear && toWave)
            {
                NativeMemory.Clear(&AicaInterface.Ram[waveAddress], length * sizeof(uint));
            }
            else if (clear)
            {
                for (uint i = 0; i < length; i++, registerAddress += sizeof(uint))
                    AicaInterface.WriteAicaRegister(registerAddress, 0u);
            }
            else if (toWave)
            {
                for (uint i = 0; i < length; i++, waveAddress += 4, registerAddress += 4)
                    *(uint*)&AicaInterface.Ram[waveAddress] = AicaInterface.ReadAicaRegister<uint>(registerAddress);
            }
            else
            {
                for (uint i = 0; i < length; i++, waveAddress += 4, registerAddress += 4)
                    AicaInterface.WriteAicaRegister(registerAddress, *(uint*)&AicaInterface.Ram[waveAddress]);
            }
            CommonData->DEXE = 0;
            MCIPD->DMA_END = 1;
            UpdateSh4Interrupts();
            SCIPD->DMA_END = 1;
            UpdateArmInterrupts();
        }
        finally
        {
            _internalDmaActive = false;
        }
    }
}
