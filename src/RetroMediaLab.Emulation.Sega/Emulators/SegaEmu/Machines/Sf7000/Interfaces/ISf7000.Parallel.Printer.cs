namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Sf7000.Interfaces;

internal interface ISf7000ParallelPrinter
{
    bool Busy { get; }
    void WriteByte(byte value);
}
