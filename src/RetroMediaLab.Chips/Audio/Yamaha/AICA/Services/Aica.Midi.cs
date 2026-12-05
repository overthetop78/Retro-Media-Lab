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
    internal const int MidiInputFifoCapacity = 4;

    internal static void MidiSend(byte data)
    {
        MidiSendBuffer.Enqueue(data);
        SCIPD->MIDI_IN = 1;
        UpdateArmInterrupts();
        MCIPD->MIDI_IN = 1;
        UpdateSh4Interrupts();
    }
}
