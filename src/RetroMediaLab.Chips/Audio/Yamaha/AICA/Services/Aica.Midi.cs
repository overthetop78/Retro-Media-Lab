namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal sealed unsafe partial class Aica
{
    internal void MidiSend(byte data)
    {
        // Provisional overflow policy: retain queued bytes, discard the new byte.
        // MIOVF is retained until reset until hardware acknowledgement is established.
        if (_midiInputFifo.Count >= MidiInputFifoCapacity)
        {
            Memory.CommonData->MIOVF = 1;
            return;
        }

        _midiInputFifo.Enqueue(data);
        Memory.CommonData->MIEMP = 0;
        Memory.CommonData->MIFUL = _midiInputFifo.Count == MidiInputFifoCapacity ? 1u : 0u;

        Memory.SCIPD->MIDI_IN = 1;
        UpdateArmInterrupts();
        Memory.MCIPD->MIDI_IN = 1;
        UpdateMainInterrupts();
    }

    internal void ReadMidiRegister(bool readData)
    {
        AicaCommonData* common = Memory.CommonData;
        int count = _midiInputFifo.Count;
        common->MIFUL = count == MidiInputFifoCapacity ? 1u : 0u;
        common->MIEMP = count == 0 ? 1u : 0u;
        if (readData && count != 0)
            common->MIBUF = _midiInputFifo.Dequeue();
        common->MOEMP = 1;
        common->MOFUL = 0;
    }
}
