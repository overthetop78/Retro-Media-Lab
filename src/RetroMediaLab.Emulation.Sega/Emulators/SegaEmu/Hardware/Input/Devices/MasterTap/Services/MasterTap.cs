namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;

internal sealed partial class MasterTap
{

    internal byte Latch;
    internal byte Counter;

    internal void Reset()
    {
        Latch = 0;
        Counter = 0;
    }

    internal int SelectedController => Counter;

    internal void Write(byte data, byte mask)
    {
        data = (byte)((Latch & ~mask) | (data & mask));

        if ((Latch & Th) != 0 && (data & Th) == 0)
        {
            Counter = (byte)(
                (Counter + 1) & ControllerMask);
        }

        Latch = data;
    }
}
