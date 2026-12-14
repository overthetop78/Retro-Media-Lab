using RetroMediaLab.Chips.Controllers.Sega.Maple;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Video.NEC.PowerVr2;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.JVS;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;
using static RetroMediaLab.Chips.Controllers.Sega.Maple.MapleProtocol;
using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple.MapleDevices;
using System.Diagnostics;
using System.IO;
using System.Numerics;
using System.Text;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.RFID;

internal sealed unsafe partial class MapleRfidReaderWriterImpl
{

    protected override uint Dma(uint command)
    {
        switch (command)
        {
            case MDC_DeviceRequest:
            case MDC_AllStatusReq:
                W32(0x00100000);
                W32(0);
                W32(0);
                W32(0);
                W8(0xff);
                W8(0);
                WString("MAPLE/232C CONVERT BD", 30);
                WString("Produced By or Under License From SEGA ENTERPRISES,LTD.", 60);
                W16(0x0069);
                W16(0x0120);
                return command == MDC_DeviceRequest ? MDRS_DeviceStatus : MDRS_DeviceStatusAll;
            case MDCF_GetCondition:
                W32(0x00100000);
                return MDRS_DataTransfer;
            case 0xd0:
                _d4Seen = false;
                goto case 0x90;
            case 0x90:
            case 0x91:
            case 0xa0:
            case 0xd4:
            case 0xc1:
                W32(GetStatus());
                if (command == 0xd4)
                    _d4Seen = true;
                return 0xfe;
            case 0xa1:
                Debug.WriteLine($"RFID card read (data? {_d4Seen})");
                W32(GetStatus());
                WBytes(_cardData.AsSpan(0, _d4Seen ? _cardData.Length : 8));
                return 0xfe;
            case 0xd9:
                _cardLocked = true;
                W32(GetStatus());
                Debug.WriteLine($"RFID card {PlayerNumber} locked");
                return 0xfe;
            case 0xda:
                _cardLocked = false;
                _cardInserted = false;
                W32(GetStatus());
                Debug.WriteLine($"RFID card {PlayerNumber} unlocked");
                Sh4HostNotifications.Notify(Sh4HostNotifications.Translate("Card ejected"), 2000);
                return 0xfe;
            case 0xb1:
                W32(GetStatus());
                int offset = R8() * 4;
                int size = R8() * 4;
                Skip(2);
                Debug.WriteLine($"RFID card write: offset 0x{offset:x} len {size}");
                RBytes(_cardData.AsSpan(offset, Math.Min(size, _cardData.Length - offset)));
                SaveCard();
                return 0xfe;
            case 0xd1:
                int counter = R8();
                switch (counter)
                {
                    case 0x03: counter = 0; break;
                    case 0x0c: counter = 1; break;
                    case 0x30: counter = 2; break;
                    case 0xc0: counter = 3; break;
                    default:
                        Trace.TraceWarning($"Unknown counter selector {counter:x}");
                        counter = 0;
                        break;
                }
                Debug.WriteLine($"RFID decrement {counter}");
                _cardData[19 - counter]--;
                SaveCard();
                W32(GetStatus());
                return 0xfe;
            default:
                return base.Dma(command);
        }
    }

}
