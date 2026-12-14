using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Video.NEC.PowerVr2;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.JVS;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.RFID;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;
using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple.MapleProtocol;
using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple.MapleDevices;
using System.Diagnostics;
using System.IO;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal abstract unsafe partial class MapleBaseMie
{
    protected virtual partial void Handle86Subcommand();

}

internal abstract unsafe partial class MapleBaseMie
{

    protected virtual partial void Handle86Subcommand()
    {
        EnsureReadable(1);
        Debug.WriteLine($"{MapleFrameDiagnostics.BaseMIEUnhandledJVSCommandXSubcodeFormatPart0}{DmaBufferIn[0]:x}");
        Reply((byte)MDRE_UnknownCmd);
    }

}

internal sealed unsafe partial class MapleMieImpl
{

    protected override void Handle86Subcommand()
    {
        if (DmaCountIn == 0)
        {
            Reply((byte)MDRS_JVSReply);
            return;
        }
        uint subcode = DmaBufferIn[0];
        if (_crazyMode)
        {
            switch (subcode)
            {
                case 0x13: subcode = 0x17; break;
                case 0x17: subcode = 0x13; break;
            }
        }
        Validate86Subcommand(subcode);

        byte node = 0;
        byte* command = null;
        uint length = 0;
        byte channel = 0;
        if (DmaCountIn >= 3)
        {
            if (subcode != 0x13 && DmaCountIn >= 8)
            {
                node = DmaBufferIn[6];
                length = DmaBufferIn[7];
                command = DmaBufferIn + 8;
                channel = (byte)(DmaBufferIn[5] & 0x1f);
            }
            else
            {
                node = DmaBufferIn[1];
                length = DmaBufferIn[2];
                command = DmaBufferIn + 3;
            }
        }

        switch (subcode)
        {
            case 0x13:
                if (length > 0 && node is > 0 and <= 0x1f)
                {
                    Debug.WriteLine($"{MapleFrameDiagnostics.JVSNodeStoringCmdBytesFormatPart0}{node}{MapleFrameDiagnostics.JVSNodeStoringCmdBytesFormatPart1}{length}{MapleFrameDiagnostics.JVSNodeStoringCmdBytesFormatPart2}");
                    _repeatRequests[node - 1, 0] = (byte)length;
                    new ReadOnlySpan<byte>(command, (int)length).CopyTo(
                        System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref _repeatRequests[node - 1, 1], (int)length));
                }
                Reply((byte)MDRS_JVSReply, 1);
                W8((uint)DmaBufferIn[0] + 1);
                W8(0);
                W8(length + 1);
                W8(0);
                break;
            case 0x15:
                ReceiveJvsMessages(DmaBufferIn[1]);
                if (_hotd2p)
                {
                    SendJvsMessages(node, channel, true, length, command, false);
                    Reply((byte)MDRS_JVSReply, 1);
                    W8(0x18);
                    W8(channel);
                    W8(SenseLine(node));
                    W8(0);
                }
                break;
            case 0x17:
                _receiveLength[channel] = 0;
                SendJvsMessages(node, channel, false, length, command, false);
                Reply((byte)MDRS_JVSReply, 1);
                W8(0x18);
                W8(channel);
                W8(0x8e);
                W8(0);
                break;
            case 0x19:
                _receiveLength[channel] = 0;
                SendJvsMessages(node, channel, true, length, command, true);
                Reply((byte)MDRS_JVSReply, 1);
                W8(0x18);
                W8(channel);
                W8(SenseLine(node));
                W8(0);
                break;
            case 0x21:
                _receiveLength[channel] = 0;
                SendJvsMessages(node, channel, true, length, command, false);
                Reply((byte)MDRS_JVSReply, 1);
                W8(0x18);
                W8(channel);
                W8(SenseLine(node));
                W8(0);
                break;
            case 0x35:
                ReceiveJvsMessages(channel);
                goto case 0x27;
            case 0x27:
                _receiveLength[channel] = 0;
                uint count = DmaBufferIn[6];
                uint index = 7;
                for (uint i = 0; i < count; i++)
                {
                    node = DmaBufferIn[index];
                    length = DmaBufferIn[index + 1];
                    command = DmaBufferIn + index + 2;
                    index += length + 2;
                    SendJvsMessages(node, channel, true, length, command, false);
                }
                Reply((byte)MDRS_JVSReply, 1);
                W8(0x26);
                W8(channel);
                W8(SenseLine(node));
                W8(0);
                break;
            case 0x33:
                ReceiveJvsMessages(channel);
                SendJvsMessages(node, channel, true, length, command, false);
                Reply((byte)MDRS_JVSReply, 1);
                W8(0x18);
                W8(channel);
                W8(SenseLine(node));
                W8(0);
                break;
            case 0x0b:
            {
                int address = DmaBufferIn[1];
                int size = DmaBufferIn[2];
                Debug.WriteLine($"{MapleFrameDiagnostics.EEpromWriteFormatPart0}{address:x8}{MapleFrameDiagnostics.HexByteFormatPart0}{size:x8}");
                address %= _eeprom.Length;
                size = Math.Min(_eeprom.Length - address, size);
                new ReadOnlySpan<byte>(DmaBufferIn + 4, size).CopyTo(_eeprom.AsSpan(address));
                string path = GetEepromPath();
                if (path.Length != 0)
                {
                    try
                    {
                        File.WriteAllBytes(path, _eeprom);
                        Debug.WriteLine($"{MapleFrameDiagnostics.SavedEEPROMToFormatPart0}{path}");
                    }
                    catch (IOException) { Trace.TraceWarning($"{MapleFrameDiagnostics.EEPROMSAVEFAILEDToFormatPart0}{path}"); }
                    catch (UnauthorizedAccessException) { Trace.TraceWarning($"{MapleFrameDiagnostics.EEPROMSAVEFAILEDToFormatPart0}{path}"); }
                }
                Reply((byte)MDRS_JVSReply, 1);
                WBytes(_eeprom.AsSpan(0, 4));
                break;
            }
            case 0x03:
            {
                int address = DmaBufferIn[1] % _eeprom.Length;
                Reply((byte)MDRS_JVSReply, (byte)(_eeprom.Length / 4));
                WBytes(_eeprom.AsSpan(address));
                break;
            }
            case 0x31:
                Reply((byte)MDRS_JVSReply, 5);
                W8(0x32);
                W8(0xff);
                W8(0xff);
                W8(0xff);
                W8(0);
                W8(0xff);
                byte value = 0xf9;
                if (MapleSettings.Naomi.DrivingSimSlave == 1)
                    value |= 2;
                else if (MapleSettings.Naomi.DrivingSimSlave == 2)
                    value |= 4;
                W8(value);
                W8(0xff);
                W32(0);
                W32(0);
                W32(0);
                break;
            case 0x01:
                Reply((byte)MDRS_JVSReply, 1);
                W8(2);
                W8(0);
                W8(0);
                W8(0);
                break;
            case 0x41:
                Debug.WriteLine(MapleFrameDiagnostics.JVSRSResetFormat);
                if (_serialPipe is not null)
                    while (_serialPipe.Available() != 0)
                        _serialPipe.Read();
                break;
            case 0x47:
                Debug.WriteLine($"{MapleFrameDiagnostics.JVSRSSendFormatPart0}{DmaBufferIn[4]:x2}");
                _serialPipe?.Write(DmaBufferIn[4]);
                break;
            case 0x4d:
                int available = _serialPipe is null ? 0 : Math.Min(_serialPipe.Available(), 0xfe);
                Debug.WriteLine($"{MapleFrameDiagnostics.JVSRSReceiveBytesFormatPart0}{available}{MapleFrameDiagnostics.JVSRSReceiveBytesFormatPart1}");
                Reply((byte)MDRS_JVSReply, (byte)(1 + (available + 3) / 4));
                W8(0);
                W8(0);
                W8(0);
                W8((uint)(available == 0 ? 0xff : available));
                for (int i = 0; i < ((available + 3) / 4) * 4; i++)
                    W8(i >= available ? (byte)0 : _serialPipe!.Read());
                break;
            case 0x49:
            case 0x4b:
            case 0x4f:
                break;
            default:
                Debug.WriteLine($"{MapleFrameDiagnostics.JVSUnknownXSubcommandFormatPart0}{subcode:x}");
                Reply((byte)MDRE_UnknownCmd);
                break;
        }
    }

}
