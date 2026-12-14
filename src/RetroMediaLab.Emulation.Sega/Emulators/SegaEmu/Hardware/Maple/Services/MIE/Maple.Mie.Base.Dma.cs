using RetroMediaLab.Chips.Controllers.Sega.Maple;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Video.NEC.PowerVr2;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.JVS;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.RFID;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;
using static RetroMediaLab.Chips.Controllers.Sega.Maple.MapleProtocol;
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
    public override partial uint RawDma(uint* input, uint inputLength, uint* output);

    protected override partial uint Dma(uint command);

    protected partial void Reply(byte code, byte sizeWords = 0);

}

internal abstract unsafe partial class MapleBaseMie
{

    protected partial void Reply(byte code, byte sizeWords)
    {
        W8(code);
        W8(0);
        W8(0x20);
        W8(sizeWords);
    }


    public override partial uint RawDma(uint* input, uint inputLength, uint* output)
    {
#if DUMP_JVS
        Console.Write("JVS IN: ");
        foreach (byte value in new ReadOnlySpan<byte>(input, (int)inputLength))
            Console.Write($"{value:x2} ");
        Console.WriteLine();
#endif
        uint outputLength = 0;
        DmaBufferOut = (byte*)output;
        DmaCountOut = &outputLength;
        DmaBufferIn = (byte*)input + 4;
        DmaCountIn = inputLength - 4;

        uint command = *(byte*)input;
        DmaBufferOut += 4;
        uint response = Dma(command);
        if (response != MDRE_UnknownCmd)
        {
            uint recipient = (input[0] >> 8) & 0xff;
            uint sender = (input[0] >> 16) & 0xff;
            output[0] = response | (sender << 8) | (recipient << 16) | ((outputLength / 4) << 24);
            return outputLength + 4;
        }
        DmaBufferOut -= 4;

        switch (command)
        {
            case MDC_JVSCommand:
                Handle86Subcommand();
                break;
            case MDC_JVSUploadFirmware:
                _firmwareRam ??= new byte[0x10000];
                if (DmaBufferIn[1] == 0xff)
                {
                    uint hash = System.IO.Hashing.XxHash32.HashToUInt32(_firmwareRam);
                    Debug.WriteLine($"JVS Firmware hash {hash:x8}");
                    FirmwareLoaded(hash);
#if DUMP_JVS_FW
                    for (int i = 0; ; i++)
                    {
                        string filename = $"z80_fw_{i}.bin";
                        if (!File.Exists(filename))
                        {
                            Debug.WriteLine($"Saving JVS firmware to {filename}");
                            using var stream = File.Create(filename);
                            foreach (byte value in _firmwareRam)
                            {
                                if (OperatingSystem.IsWindows() && value == (byte)'\n')
                                    stream.WriteByte((byte)'\r');
                                stream.WriteByte(value);
                            }
                            break;
                        }
                    }
#endif
                    _firmwareRam = null;
                    Reply((byte)MDRS_DeviceReply);
                    break;
                }
                int bytes = DmaBufferIn[0] == 0xff ? 0x1c : 0x18;
                ushort address = (ushort)((DmaBufferIn[2] << 8) + DmaBufferIn[3]);
                new ReadOnlySpan<byte>(DmaBufferIn + 4, bytes).CopyTo(_firmwareRam.AsSpan(address));
                byte sum = 0;
                for (int i = 0; i < 0x1c; i++)
                    sum += DmaBufferIn[i];
                Reply((byte)MDC_JVSUploadFirmware, 1);
                W32(sum);
                Reply((byte)MDRS_DeviceReply);
                break;
            case MDC_JVSGetId:
                Debug.WriteLine($"bus[{BusId}] JVS Get Id");
                Reply((byte)MDRS_JVSGetIdReply, 7);
                WBytes(JvsId.AsSpan(0, 28));
                Reply((byte)MDRS_JVSGetIdReply, 5);
                WBytes(JvsId.AsSpan(28, 20));
                break;
            default:
                Debug.WriteLine($"BaseMIE: Unknown Maple command {command:x}");
                Reply((byte)MDRE_UnknownCmd);
                break;
        }
#if DUMP_JVS
        Console.Write("JVS OUT: ");
        foreach (byte value in new ReadOnlySpan<byte>(output, (int)outputLength))
            Console.Write($"{value:x2} ");
        Console.WriteLine();
#endif
        return outputLength;
    }


    protected override partial uint Dma(uint command)
    {
        switch (command)
        {
            case MDC_JVSSelfTest:
                W32(0);
                return MDRS_JVSSelfTestReply;
            case MDC_DeviceRequest:
                return MDRS_DeviceStatus;
            case MDC_AllStatusReq:
                return MDRS_DeviceStatusAll;
            case MDC_DeviceReset:
            case MDC_DeviceKill:
                return MDRS_DeviceReply;
            default:
                return MDRE_UnknownCmd;
        }
    }

}
