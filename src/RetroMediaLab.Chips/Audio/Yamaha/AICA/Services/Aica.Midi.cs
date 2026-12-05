using static RetroMediaLab.Chips.Audio.Yamaha.AICA.AicaMemory;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal static unsafe partial class Aica
{
    internal const int MidiInputFifoCapacity = 4;

    internal static void MidiSend(byte data)
    {
        // Provisional overflow policy: retain queued bytes, discard the new byte.
        // MIOVF is retained until reset until hardware acknowledgement is established.
        if (MidiSendBuffer.Count >= MidiInputFifoCapacity)
        {
            CommonData->MIOVF = 1;
            return;
        }

        MidiSendBuffer.Enqueue(data);
        CommonData->MIEMP = 0;
        CommonData->MIFUL = MidiSendBuffer.Count == MidiInputFifoCapacity ? 1u : 0u;

        SCIPD->MIDI_IN = 1;
        UpdateArmInterrupts();
        MCIPD->MIDI_IN = 1;
        UpdateSh4Interrupts();
    }
}
