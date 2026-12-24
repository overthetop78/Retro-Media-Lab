using System.Diagnostics;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal sealed unsafe partial class Aica
{
    private void AicaInternalDma()
    {
        if (Memory.CommonData->DEXE == 0 || _internalDmaActive)
            return;

        bool clear = Memory.CommonData->DGATE != 0;
        bool toWave = Memory.CommonData->DDIR != 0;
        uint waveAddress = ((Memory.CommonData->DMEA_hi << InternalDmaHighAddressShift) | (Memory.CommonData->DMEA_lo << InternalDmaWordShift)) & Port.RamMask;
        uint registerAddress = Memory.CommonData->DRGA << InternalDmaWordShift;
        uint length = Memory.CommonData->DLG;
        if (!clear || toWave)
            length = Math.Min(length, (Port.RamSize - waveAddress) / sizeof(uint));
        if (!clear || !toWave)
            length = Math.Min(length, registerAddress < InternalDmaRegisterEnd
                ? (InternalDmaRegisterEnd - registerAddress) / sizeof(uint) : 0);

        // Bound accesses to allocated RAM and the known register window for host safety.
        // This does not specify the hardware response to out-of-range DMA.
        _internalDmaActive = true;
        try
        {
            Debug.WriteLine($"{InternalDmaDiagnosticLabel}: {InternalDmaGateLabel}={clear} {InternalDmaDirectionLabel}={toWave} {InternalDmaCountLabel}={length:x}");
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
                for (uint i = 0; i < length; i++, waveAddress += sizeof(uint), registerAddress += sizeof(uint))
                    *(uint*)&Port.Ram[waveAddress] = Port.ReadAicaRegister<uint>(registerAddress);
            }
            else
            {
                for (uint i = 0; i < length; i++, waveAddress += sizeof(uint), registerAddress += sizeof(uint))
                    Port.WriteAicaRegister(registerAddress, *(uint*)&Port.Ram[waveAddress]);
            }
            Memory.CommonData->DEXE = 0;
            Memory.MCIPD->DMA_END = 1;
            UpdateMainInterrupts();
            Memory.SCIPD->DMA_END = 1;
            UpdateArmInterrupts();
        }
        finally
        {
            _internalDmaActive = false;
        }
    }
}
