using System.Diagnostics;
using System.Numerics;
using System.Runtime.InteropServices;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using static RetroMediaLab.Chips.Audio.Yamaha.AICA.Aica;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal static unsafe partial class AicaMemory
{
    private static readonly uint[] RegisterStorage = GC.AllocateArray<uint>(RegisterSize / sizeof(uint), pinned: true);
    internal static Span<byte> RegisterBytes => MemoryMarshal.AsBytes(RegisterStorage.AsSpan());

    internal static byte* Registers
    {
        get
        {
            fixed (uint* registers = RegisterStorage)
                return (byte*)registers;
        }
    }

    internal static AicaCommonData* CommonData => (AicaCommonData*)&Registers[0x2800];
    internal static AicaDspData* DspData => (AicaDspData*)&Registers[0x3000];
    internal static AicaInterruptInfo* SCIEB => (AicaInterruptInfo*)&Registers[SCIEB_addr];
    internal static AicaInterruptInfo* SCIPD => (AicaInterruptInfo*)&Registers[SCIPD_addr];
    internal static AicaInterruptInfo* SCIRE => (AicaInterruptInfo*)&Registers[SCIRE_addr];
    internal static AicaInterruptInfo* MCIEB => (AicaInterruptInfo*)&Registers[MCIEB_addr];
    internal static AicaInterruptInfo* MCIPD => (AicaInterruptInfo*)&Registers[MCIPD_addr];
    internal static AicaInterruptInfo* MCIRE => (AicaInterruptInfo*)&Registers[MCIRE_addr];
    internal static AicaDspOutputVolumeRegister* DspOutVolume => (AicaDspOutputVolumeRegister*)&Registers[0x2000];

    private static Action<byte>? _midiReceiver;

    internal static partial void InitMem()
    {
        RegisterBytes.Clear();
        AicaInterface.RamRegion.Zero();
        Aica.MidiSendBuffer.Clear();
    }

    internal static partial void TermMem()
    {
        _midiReceiver = null;
    }

    internal static void SetMidiReceiver(Action<byte>? handler)
    {
        _midiReceiver = handler;
    }
}
