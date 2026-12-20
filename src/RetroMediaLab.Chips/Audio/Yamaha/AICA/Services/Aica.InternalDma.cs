using System.Diagnostics;
using System.Runtime.InteropServices;
using static RetroMediaLab.Chips.Audio.Yamaha.AICA.AicaMemory;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal sealed unsafe partial class Aica
{
    private const uint InternalDmaRegisterEnd = 0x45C8;
    private bool _internalDmaActive;

    private void AicaInternalDma()
    {
        if (Memory.CommonData->DEXE == 0 || _internalDmaActive)
            return;

        bool clear = Memory.CommonData->DGATE != 0;
        bool toWave = Memory.CommonData->DDIR != 0;
        uint waveAddress = ((Memory.CommonData->DMEA_hi << 16) | (Memory.CommonData->DMEA_lo << 2)) & Port.RamMask;
        uint registerAddress = Memory.CommonData->DRGA << 2;
        uint length = Memory.CommonData->DLG;
        if (!clear || toWave)
            length = Math.Min(length, (Port.RamSize - waveAddress) / sizeof(uint));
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
                NativeMemory.Clear(&Port.Ram[waveAddress], length * sizeof(uint));
            }
            else if (clear)
            {
                for (uint i = 0; i < length; i++, registerAddress += sizeof(uint))
                    Port.WriteAicaRegister(registerAddress, 0u);
            }
            else if (toWave)
            {
                for (uint i = 0; i < length; i++, waveAddress += 4, registerAddress += 4)
                    *(uint*)&Port.Ram[waveAddress] = Port.ReadAicaRegister<uint>(registerAddress);
            }
            else
            {
                for (uint i = 0; i < length; i++, waveAddress += 4, registerAddress += 4)
                    Port.WriteAicaRegister(registerAddress, *(uint*)&Port.Ram[waveAddress]);
            }
            Memory.CommonData->DEXE = 0;
            Memory.MCIPD->DMA_END = 1;
            UpdateSh4Interrupts();
            Memory.SCIPD->DMA_END = 1;
            UpdateArmInterrupts();
        }
        finally
        {
            _internalDmaActive = false;
        }
    }
}
