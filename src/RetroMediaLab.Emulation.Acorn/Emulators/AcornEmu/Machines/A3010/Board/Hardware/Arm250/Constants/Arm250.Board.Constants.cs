namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3010.Board.Hardware.Arm250.Constants;
internal static class Arm250BoardConstants
{
    internal const byte ContextModel = 0;
    internal const int ReferenceClockHz=24_000_000;
    internal const int CpuClockHz=12_000_000;
    internal const int SuperIoAccessTicks=12;
    internal const uint GeneralBase=0x03010000;
    internal const uint GeneralMask=0xfffff000;
    internal const uint DackStart=0x03012000;
    internal const uint DackEnd=0x0302a000;
    internal const uint TerminalStart=0x0302a000;
    internal const uint TerminalEnd=0x03030000;
    internal const uint VideoLatch=0x03350048;
    internal const uint DeviceId=0x03350050;
    internal const uint PrinterClear=0x03350058;
    internal const uint MonitorId=0x03350070;
    internal const uint Joystick1=0x03350078;
    internal const uint Joystick2=0x0335007c;
    internal const byte FloppyInterrupt=0x10;
    internal const byte FloppyRequest=0x01;
    internal const byte SerialInterrupt=0x04;
    internal const byte IdeInterrupt=0x08;
    internal const byte PrinterInterrupt=0x01;
    internal const uint RevolutionNanoseconds=200_000_000;
    internal const int RevolutionTicks=ReferenceClockHz/5;
    internal const int IndexTicks=ReferenceClockHz/500;
    internal const int Cylinders=80;
}
