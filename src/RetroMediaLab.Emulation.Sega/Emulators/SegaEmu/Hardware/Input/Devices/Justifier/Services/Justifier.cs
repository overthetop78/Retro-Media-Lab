namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;

internal sealed partial class Justifier
{
    internal byte State;
    internal byte Port;
    internal void Reset() { State = Th; Port = 4; }
    internal byte Read(ushort buttons) => (State & Th) != 0 ? Identification : (byte)(((~buttons >> 6) & ButtonMask) | OutputMask);
    internal void Write(byte data, byte mask)
    {
        data &= mask;
        Port = (byte)(4 + ((data >> 5) & 1));
        State = data;
    }
}
