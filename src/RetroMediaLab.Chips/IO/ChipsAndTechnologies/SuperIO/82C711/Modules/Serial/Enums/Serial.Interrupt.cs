namespace RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Serial.Enums;

internal enum SerialControllerInterrupt : byte
{
    ModemStatus = 0x00,
    None = 0x01,
    TransmitEmpty = 0x02,
    ReceivedData = 0x04,
    LineStatus = 0x06
}
