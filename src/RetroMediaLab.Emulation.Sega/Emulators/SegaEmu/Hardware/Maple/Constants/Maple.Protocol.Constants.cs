

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

public static partial class MapleProtocol
{
    public const uint MFID_0_Input = 0x01000000;

    public const uint MFID_1_Storage = 0x02000000;

    public const uint MFID_2_LCD = 0x04000000;

    public const uint MFID_3_Clock = 0x08000000;

    public const uint MFID_4_Mic = 0x10000000;

    public const uint MFID_5_ARGun = 0x20000000;

    public const uint MFID_6_Keyboard = 0x40000000;

    public const uint MFID_7_LightGun = 0x80000000;

    public const uint MFID_8_Vibration = 0x00010000;

    public const uint MFID_9_Mouse = 0x00020000;

    public const uint MFID_10_StorageExt = 0x00040000;

    public const uint MFID_11_Camera = 0x00080000;

    public const byte MDC_DeviceRequest = 0x01;

    public const byte MDC_AllStatusReq = 0x02;

    public const byte MDC_DeviceReset = 0x03;

    public const byte MDC_DeviceKill = 0x04;

    public const byte MDC_DeviceStatus = 0x05;

    public const byte MDC_DeviceAllStatus = 0x06;

    public const byte MDCF_GetCondition = 0x09;

    public const byte MDCF_GetMediaInfo = 0x0A;

    public const byte MDCF_BlockRead = 0x0B;

    public const byte MDCF_BlockWrite = 0x0C;

    public const byte MDCF_GetLastError = 0x0D;

    public const byte MDCF_SetCondition = 0x0E;

    public const byte MDCF_MICControl = 0x0F;

    public const byte MDCF_ARGunControl = 0x10;

    public const byte MDC_JVSUploadFirmware = 0x80;

    public const byte MDC_JVSGetId = 0x82;

    public const byte MDC_JVSSelfTest = 0x84;

    public const byte MDC_JVSCommand = 0x86;

    public const byte MDRS_JVSNone = 0x00;

    public const byte MDRS_DeviceStatus = 0x05;

    public const byte MDRS_DeviceStatusAll = 0x06;

    public const byte MDRS_DeviceReply = 0x07;

    public const byte MDRS_DataTransfer = 0x08;

    public const byte MDRE_UnknownFunction = 0xFE;

    public const byte MDRE_UnknownCmd = 0xFD;

    public const byte MDRE_TransmitAgain = 0xFC;

    public const byte MDRE_FileError = 0xFB;

    public const byte MDRE_LCDError = 0xFA;

    public const byte MDRE_ARGunError = 0xF9;

    public const byte MDRS_JVSGetIdReply = 0x83;

    public const byte MDRS_JVSSelfTestReply = 0x85;

    public const byte MDRS_JVSReply = 0x87;

}
