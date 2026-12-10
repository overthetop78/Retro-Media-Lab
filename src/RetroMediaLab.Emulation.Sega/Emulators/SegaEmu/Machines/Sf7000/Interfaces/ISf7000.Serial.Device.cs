namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Sf7000.Interfaces;

internal interface ISf7000SerialDevice
{
    (bool RxD, bool Cts, bool Dsr) InputPins { get; }
    void SetOutputPins(bool txD, bool rts, bool dtr);
}
