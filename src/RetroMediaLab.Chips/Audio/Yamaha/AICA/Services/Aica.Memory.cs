using System.Runtime.InteropServices;
using static RetroMediaLab.Chips.Audio.Yamaha.AICA.Aica;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal sealed unsafe partial class AicaMemory
{
    private readonly Aica _aica;

    internal AicaMemory(Aica aica) => _aica = aica;

    private readonly uint[] RegisterStorage = GC.AllocateArray<uint>(RegisterSize / sizeof(uint), pinned: true);
    internal Span<byte> RegisterBytes => MemoryMarshal.AsBytes(RegisterStorage.AsSpan());

    internal byte* Registers
    {
        get
        {
            fixed (uint* registers = RegisterStorage)
                return (byte*)registers;
        }
    }

    internal AicaCommonData* CommonData => (AicaCommonData*)&Registers[0x2800];
    internal AicaDspData* DspData => (AicaDspData*)&Registers[0x3000];
    internal AicaInterruptInfo* SCIEB => (AicaInterruptInfo*)&Registers[SCIEB_addr];
    internal AicaInterruptInfo* SCIPD => (AicaInterruptInfo*)&Registers[SCIPD_addr];
    internal AicaInterruptInfo* SCIRE => (AicaInterruptInfo*)&Registers[SCIRE_addr];
    internal AicaInterruptInfo* MCIEB => (AicaInterruptInfo*)&Registers[MCIEB_addr];
    internal AicaInterruptInfo* MCIPD => (AicaInterruptInfo*)&Registers[MCIPD_addr];
    internal AicaInterruptInfo* MCIRE => (AicaInterruptInfo*)&Registers[MCIRE_addr];
    internal AicaDspOutputVolumeRegister* DspOutVolume => (AicaDspOutputVolumeRegister*)&Registers[0x2000];

    private Action<byte>? _midiReceiver;

    internal partial void InitMem()
    {
        RegisterBytes.Clear();
        _aica.Port.RamRegion.Zero();
        _aica.MidiSendBuffer.Clear();
    }

    internal partial void TermMem()
    {
        _midiReceiver = null;
    }

    internal void SetMidiReceiver(Action<byte>? handler)
    {
        _midiReceiver = handler;
    }
}
