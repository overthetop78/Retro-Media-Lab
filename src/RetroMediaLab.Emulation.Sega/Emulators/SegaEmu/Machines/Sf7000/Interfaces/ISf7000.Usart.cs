namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Sf7000.Interfaces;

internal interface ISf7000Usart
{
    byte Read(bool control);
    void Write(bool control, byte value);
    void Connect(ISf7000SerialDevice? device);
}
