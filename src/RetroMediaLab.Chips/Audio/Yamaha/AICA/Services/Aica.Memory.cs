using RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.Dsp;
using System.Runtime.InteropServices;
using static RetroMediaLab.Chips.Audio.Yamaha.AICA.Aica;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal sealed unsafe partial class AicaMemory
{
    internal AicaMemory(Aica aica) => _aica = aica;

    internal Span<byte> RegisterBytes => MemoryMarshal.AsBytes(RegisterStorage.AsSpan());

    internal byte* Registers
    {
        get
        {
            fixed (uint* registers = RegisterStorage)
                return (byte*)registers;
        }
    }

    internal AicaCommonData* CommonData => (AicaCommonData*)&Registers[CommonDataAddress];
    internal AicaDspData* DspData => (AicaDspData*)&Registers[DspDataAddress];
    internal AicaInterruptInfo* SCIEB => (AicaInterruptInfo*)&Registers[SCIEB_addr];
    internal AicaInterruptInfo* SCIPD => (AicaInterruptInfo*)&Registers[SCIPD_addr];
    internal AicaInterruptInfo* SCIRE => (AicaInterruptInfo*)&Registers[SCIRE_addr];
    internal AicaInterruptInfo* MCIEB => (AicaInterruptInfo*)&Registers[MCIEB_addr];
    internal AicaInterruptInfo* MCIPD => (AicaInterruptInfo*)&Registers[MCIPD_addr];
    internal AicaInterruptInfo* MCIRE => (AicaInterruptInfo*)&Registers[MCIRE_addr];
    internal AicaDspOutputVolumeRegister* DspOutVolume => (AicaDspOutputVolumeRegister*)&Registers[DspOutputVolumeAddress];

    internal void ClearMemory()
    {
        RegisterBytes.Clear();
        _aica.Port.RamRegion.Zero();
    }

    internal void SetMidiReceiver(Action<byte>? handler)
    {
        _midiReceiver = handler;
    }
}
