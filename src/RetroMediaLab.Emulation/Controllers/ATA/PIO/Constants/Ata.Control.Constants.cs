namespace RetroMediaLab.Emulation.Controllers.ATA.PIO.Constants;

public static partial class AtaConstants
{
    public const int RegisterMask = 7;
    public const ushort OpenBusWord = 0xffff;
    public const byte OpenBusByte = 0xff;
    public const byte DisableInterrupt = 0x02;
    public const byte SoftwareReset = 0x04;
    public const int ControlRegister = 6;
    public const int AddressRegister = 7;
    public const int HeadAddressShift = 2;
    public const int HeadAddressMask = HeadMask << HeadAddressShift;
    public const byte AddressWriteGate = 0x40;
    public const byte MasterSelected = 0x02;
    public const byte SlaveSelected = 0x01;
}
