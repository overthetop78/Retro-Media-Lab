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

    private void SendJvsMessage(uint node, uint channel, uint length, ReadOnlySpan<byte> data)
    {
        if (node - 1 < IoBoards.Count)
        {
            Span<byte> response = stackalloc byte[256];
            uint outputLength = IoBoards[(int)node - 1].HandleJvsMessage(data, length, response);
            if (outputLength > 0 && _receiveLength[channel] + outputLength + 3 <= 258)
            {
                int offset = (int)_receiveLength[channel];
                int channelIndex = (int)channel;
                Span<byte> output = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref _receiveBuffer[channelIndex, offset], 258 - offset);
                if (_crazyMode)
                {
                    output[0] = 0;
                    output[1] = (byte)outputLength;
                    response[..(int)outputLength].CopyTo(output[2..]);
                    _receiveLength[channel] += outputLength + 2;
                }
                else
                {
                    output[0] = (byte)node;
                    output[1] = 0;
                    output[2] = (byte)outputLength;
                    response[..(int)outputLength].CopyTo(output[3..]);
                    _receiveLength[channel] += outputLength + 3;
                }
            }
        }
    }


    private void SendJvsMessages(uint node, uint channel, bool useRepeat, uint length, byte* source, bool repeatFirst)
    {
        Span<byte> buffer = stackalloc byte[256];
        if (source != null)
            new ReadOnlySpan<byte>(source, (int)length).CopyTo(buffer);
        if (node == AllNodes)
        {
            for (uint i = 0; i < IoBoards.Count; i++)
                SendJvsMessage(i + 1, channel, length, buffer);
        }
        else if (node is >= 1 and <= 32)
        {
            int index = (int)node - 1;
            int repeatLength = _repeatRequests[index, 0];
            if (useRepeat && repeatLength > 0)
            {
                var repeated = System.Runtime.InteropServices.MemoryMarshal.CreateReadOnlySpan(ref _repeatRequests[index, 1], repeatLength);
                if (repeatFirst)
                {
                    buffer[..(int)length].CopyTo(buffer[repeatLength..]);
                    repeated.CopyTo(buffer);
                }
                else
                {
                    repeated.CopyTo(buffer[(int)length..]);
                }
                length += (uint)repeatLength;
            }
            SendJvsMessage(node, channel, length, buffer);
        }
    }

}
