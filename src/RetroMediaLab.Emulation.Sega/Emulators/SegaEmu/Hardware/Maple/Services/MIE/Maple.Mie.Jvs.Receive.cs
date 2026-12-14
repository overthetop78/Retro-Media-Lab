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
using System.Text;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal sealed unsafe partial class MapleMieImpl
{

    private byte SenseLine(uint node) => node == IoBoards.Count ? (byte)0x8e : (byte)0x8f;


    private bool ReceiveJvsMessages(uint channel)
    {
        const uint headerLength = 5 * sizeof(uint) + 3;
        uint words = (_receiveLength[channel] + headerLength - 1) / 4 + 1;
        if (_receiveLength[channel] == 0)
        {
            Reply((byte)MDRS_JVSReply, 5);
            W8(0x32);
        }
        else
        {
            Reply((byte)MDRS_JVSReply, (byte)words);
            W8(0x16);
        }
        W8(0xff);
        W8(0xff);
        W8(0xff);
        W32(0xffffff00);
        W32(0);
        W32(0);

        if (_receiveLength[channel] == 0)
        {
            W32(0);
            return false;
        }

        W8(0);
        W8(channel);
        W8(_crazyMode ? (byte)0x8e : SenseLine(_receiveBuffer[channel, 0]));
        uint length = words * 4 - headerLength;
        var output = new Span<byte>(DmaBufferOut, (int)length);
        int payload = (int)_receiveLength[channel];
        System.Runtime.InteropServices.MemoryMarshal.CreateReadOnlySpan(ref _receiveBuffer[channel, 0], payload).CopyTo(output);
        output[payload..].Clear();
        DmaBufferOut += length;
        *DmaCountOut += length;
        _receiveLength[channel] = 0;
        return true;
    }

}
