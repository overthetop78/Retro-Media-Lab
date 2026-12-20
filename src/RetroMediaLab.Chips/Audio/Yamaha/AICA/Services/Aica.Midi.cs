using static RetroMediaLab.Chips.Audio.Yamaha.AICA.AicaMemory;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal sealed unsafe partial class Aica
{
    internal const int MidiInputFifoCapacity = 4;

    internal void MidiSend(byte data)
    {
        // Provisional overflow policy: retain queued bytes, discard the new byte.
        // MIOVF is retained until reset until hardware acknowledgement is established.
        if (MidiSendBuffer.Count >= MidiInputFifoCapacity)
        {
            Memory.CommonData->MIOVF = 1;
            return;
        }

        MidiSendBuffer.Enqueue(data);
        Memory.CommonData->MIEMP = 0;
        Memory.CommonData->MIFUL = MidiSendBuffer.Count == MidiInputFifoCapacity ? 1u : 0u;

        Memory.SCIPD->MIDI_IN = 1;
        UpdateArmInterrupts();
        Memory.MCIPD->MIDI_IN = 1;
        UpdateSh4Interrupts();
    }
}
