namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal static class MapleFrameDiagnostics
{
    internal const string MapleDataMustContainAtLeastOneWord = "Maple data must contain at least one word.";
    internal const string InvalidExternalPeripheralResponseLength = "Invalid external peripheral response length.";
    internal const string InvalidStatefulPeripheralResponseLength = "Invalid stateful peripheral response length.";
    internal const string InvalidMIEFirmwareAddress = "Invalid MIE firmware address.";
    internal const string InvalidJVSReceiveChannel = "Invalid JVS receive channel.";
    internal const string InvalidJVSReceiveLength = "Invalid JVS receive length.";
    internal const string InvalidJVSChannel = "Invalid JVS channel.";
    internal const string InvalidJVSCommandLength = "Invalid JVS command length.";
    internal const string InvalidJVSResponseLength = "Invalid JVS response length.";
    internal const string InvalidJVSMessage = "Invalid JVS message.";
    internal const string CombinedJVSCommandExceedsCapacity = "Combined JVS command exceeds capacity.";
    internal const string MapleInputBufferOverflow = "Maple input buffer overflow.";
    internal const string MapleOutputBufferOverflow = "Maple output buffer overflow.";
    internal const string MapleStringExceedsItsFieldLength = "Maple string exceeds its field length.";
    internal const string InvalidMIEJVSCommand = "Invalid MIE JVS command.";
    internal const string JVSINFormat = "JVS IN: ";
    internal const string JVSOUTFormat = "JVS OUT: ";
    internal const string JVSRSResetFormat = "JVS: RS422 reset";
    internal const string HexByteFormatPart0 = " ";
    internal const string BusJVSGetIdFormatPart0 = "bus[";
    internal const string BusJVSGetIdFormatPart1 = "] JVS Get Id";
    internal const string BaseMIEUnknownMapleCommandFormatPart0 = "BaseMIE: Unknown Maple command ";
    internal const string JVSFirmwareHashFormatPart0 = "JVS Firmware hash ";
    internal const string ZfwbinFormatPart0 = "z80_fw_";
    internal const string ZfwbinFormatPart1 = ".bin";
    internal const string SavingJVSFirmwareToFormatPart0 = "Saving JVS firmware to ";
    internal const string BaseMIEUnhandledJVSCommandXSubcodeFormatPart0 = "BaseMIE: Unhandled JVS command (0x86) subcode ";
    internal const string JVSNodeStoringCmdBytesFormatPart0 = "JVS node ";
    internal const string JVSNodeStoringCmdBytesFormatPart1 = ": Storing ";
    internal const string JVSNodeStoringCmdBytesFormatPart2 = " cmd bytes";
    internal const string EEpromWriteFormatPart0 = "EEprom write ";
    internal const string SavedEEPROMToFormatPart0 = "Saved EEPROM to ";
    internal const string EEPROMSAVEFAILEDToFormatPart0 = "EEPROM SAVE FAILED to ";
    internal const string JVSRSSendFormatPart0 = "JVS: RS422 send ";
    internal const string JVSRSReceiveBytesFormatPart0 = "JVS: RS422 receive ";
    internal const string JVSRSReceiveBytesFormatPart1 = " bytes";
    internal const string JVSUnknownXSubcommandFormatPart0 = "JVS: Unknown 0x86 sub-command ";
}
