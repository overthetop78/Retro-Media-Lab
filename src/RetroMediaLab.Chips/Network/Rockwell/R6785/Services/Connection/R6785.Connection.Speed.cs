using System.Diagnostics;

namespace RetroMediaLab.Chips.Network.Rockwell.R6785;
public sealed partial class R6785
{
    private bool SetModemSpeedFromConf()
    {
        Registers.SPEED = 0;
        if (Revision != R6785Revision.R6785_19 && (Registers.CONF is >= K56ConfigurationFirst and <= K56ConfigurationLast or >= V90ConfigurationFirst and <= V90ConfigurationLast))
            return false;
        int speed;
        int rxSpeed = 0;
        switch (Registers.CONF)
        {
            default:
                if (Registers.CONF >= 0xe0 && Registers.CONF <= 0xf6)
                {
                    rxSpeed = V90Speeds[Registers.CONF - 0xe0];
                    if (rxSpeed == 0)
                        speed = 0;
                    else
                    {
                        DspRam[DspK56flexV34ReceiverSpeedAddress] = (byte)(Registers.CONF - 0xe0);
                        speed = 33600;
                        Registers.SPEED = 0x10;
                        DspRam[DspK56flexV34TransmitterSpeedAddress] = 0xd;
                    }
                }
                else if (Registers.CONF >= 0x90 && Registers.CONF <= 0x9d)
                {
                    if (Registers.CONF == 0x90)
                        speed = 0;
                    else
                    {
                        rxSpeed = 30000 + (Registers.CONF - 0x90) * 2000;
                        speed = 33600;
                        Registers.SPEED = 0x10;
                    }
                }
                else if (Registers.CONF >= 0xc0 && Registers.CONF <= 0xce)
                {
                    speed = V34Speeds[Registers.CONF - 0xc0];
                    if (speed != 0)
                        Registers.SPEED = (byte)(Registers.CONF - 0xc0 + 2);
                    DspRam[DspK56flexV34ReceiverSpeedAddress] = (byte)(Registers.CONF - 0xc0);
                    DspRam[DspK56flexV34TransmitterSpeedAddress] = DspRam[DspK56flexV34ReceiverSpeedAddress];
                }
                else
                    speed = 0;
                break;
            case 0x31:
                speed = 14400;
                break;
            case 0x32:
                speed = 12000;
                break;
            case 0x34:
                speed = 9600;
                break;
            case 0x38:
                speed = 7200;
                break;
            case 0x76:
                speed = 14400;
                break;
            case 0x72:
                speed = 12000;
                break;
            case 0x74:
                speed = 9600;
                break;
            case 0x75:
                speed = 9600;
                break;
            case 0x78:
                speed = 7200;
                break;
            case 0x71:
                speed = 4800;
                break;
            case 0x70:
                speed = 0;
                break;
            case 0xb1:
                speed = 14400;
                break;
            case 0xb2:
                speed = 12000;
                break;
            case 0xb4:
                speed = 9600;
                break;
            case 0xb8:
                speed = 7200;
                break;
            case 0x14:
                speed = 9600;
                break;
            case 0x12:
                speed = 7200;
                break;
            case 0x11:
                speed = 4800;
                break;
            case 0x02:
                speed = 4800;
                break;
            case 0x01:
                speed = 2400;
                break;
            case 0x84:
                speed = 2400;
                break;
            case 0x82:
                speed = 1200;
                break;
            case 0x52:
                speed = 1200;
                break;
            case 0x51:
                speed = 600;
                break;
            case 0xa0:
                speed = 300;
                break;
            case 0xa8:
                speed = 300;
                break;
            case 0x23:
                speed = 4800;
                break;
            case 0x62:
                speed = 1200;
                break;
            case 0x60:
                speed = 300;
                break;
            case 0xa4:
                speed = 1200;
                rxSpeed = 75;
                break;
            case 0xa1:
                speed = 75;
                rxSpeed = 1200;
                break;
        }

        if (rxSpeed == 0)
            rxSpeed = speed;
        if (rxSpeed > MaximumReceiveBitsPerSecond)
            return false;
        if (speed == 0)
        {
            Registers.SPEED = 0;
            _cyclesPerByte = _bus.ClockFrequency * 8 / 300;
            _txRxRatio = 1f;
        }
        else
        {
            if (Registers.SPEED == 0)
            {
                Registers.SPEED = speed switch
                {
                    14400 => 7,
                    12000 => 6,
                    9600 => 5,
                    7200 => 8,
                    4800 => 4,
                    2400 => 3,
                    1200 => 2,
                    600 => 1,
                    _ => 0
                };
            }

            _cyclesPerByte = _bus.ClockFrequency * 8 / speed;
            _txRxRatio = (float)speed / rxSpeed;
        }

        if (DiagnosticsEnabled)
            Trace.TraceInformation($"{SetModemSpeedFromConfMessage2}{(Registers.ASYN != 0 ? SetModemSpeedFromConfMessage3 : SetModemSpeedFromConfMessage4)}{SetModemSpeedFromConfMessage5}{rxSpeed}{SetModemSpeedFromConfMessage6}{speed}{SetModemSpeedFromConfMessage7}");
        return speed != 0;
    }
}
