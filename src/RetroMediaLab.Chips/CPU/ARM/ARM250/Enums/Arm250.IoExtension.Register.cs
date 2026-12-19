namespace RetroMediaLab.Chips.CPU.ARM.ARM250.Enums;

/// <summary>Registres IOEB internes ; la carte sélectionne leur fenêtre d’adresses.</summary>
public enum Arm250IoExtensionRegister : byte
{
    VideoControl = 0x48,
    DeviceId = 0x50,
    PrinterClear = 0x58,
    MonitorId = 0x70,
    Joystick1 = 0x78,
    Joystick2 = 0x7c
}
