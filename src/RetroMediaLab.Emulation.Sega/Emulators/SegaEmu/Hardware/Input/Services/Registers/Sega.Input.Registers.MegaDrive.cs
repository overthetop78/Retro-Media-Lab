using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;

internal sealed partial class SegaInput
{
    private const byte MegaDriveExpansionAbsent = 0x20;
    private const byte VersionPinMask = 1;
    private void ResetMegaDriveRegisters()
    {
        byte version = (byte)(region_code | (versionPins & VersionPinMask));
        if (system_hw != SystemHardware.MegaCd) version |= MegaDriveExpansionAbsent;
        _megaDriveIo!.Reset(version);
    }
}