namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;

internal sealed partial class LightPhaser
{
    internal byte State;
    internal void Reset() => State = Th;
    internal byte Read(ushort buttons, short x, short y, int horizontalCounter, int verticalCounter, bool enabled, out bool latch)
    {
        byte result = unchecked((byte)~((buttons >> 2) & TriggerMask));
        latch = false;
        if (enabled && Math.Abs(y - verticalCounter) <= VerticalTolerance && Math.Abs(x - (horizontalCounter << 1)) <= HorizontalTolerance)
        {
            result &= unchecked((byte)~Th);
            if (State != 0) { State = 0; latch = true; }
            else State = 1;
        }
        return (byte)(result & DataMask);
    }
}
