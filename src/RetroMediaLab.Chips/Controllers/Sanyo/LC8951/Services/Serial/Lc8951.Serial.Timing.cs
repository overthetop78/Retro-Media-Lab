namespace RetroMediaLab.Chips.Controllers.Sanyo.LC8951;

public sealed partial class Lc8951
{
    private void ObserveSerialWordDuration(SerialState serial, int cycle)
    {
        if (serial.HasWordCycle)
        {
            int elapsed = unchecked(cycle - serial.WordCycle);
            long clocks = (long)_clockFrequency * SerialWordCrystalClocks;
            int minimum = (int)(clocks / DecoderCrystalFrequency);
            int maximum = (int)((clocks + DecoderCrystalFrequency - 1) / DecoderCrystalFrequency);
            if (elapsed < minimum) serial.WordStatus0 |= StatusShortWord;
            else if (elapsed > maximum) serial.WordStatus3 |= StatusLongWord;
        }
        serial.WordCycle = cycle;
        serial.HasWordCycle = true;
    }
}
