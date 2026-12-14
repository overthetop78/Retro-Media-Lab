using System.Runtime.InteropServices;
using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple.MapleProtocol;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal sealed unsafe partial class MapleMieImpl
{
    private byte SenseLine(uint node)
        => node == IoBoards.Count
            ? FinalNodeSense
            : IntermediateNodeSense;

    private bool ReceiveJvsMessages(uint channel)
    {
        if (channel >= _receiveLength.Length)
        {
            throw new MapleFrameException(
                MapleFrameDiagnostics.InvalidJVSReceiveChannel);
        }

        uint payload = _receiveLength[channel];

        if (payload > JvsReceiveCapacity)
        {
            throw new MapleFrameException(
                MapleFrameDiagnostics.InvalidJVSReceiveLength);
        }

        const uint headerLength = ReceiveHeaderLength;

        uint words =
            (payload + headerLength - 1) / 4 + 1;

        if (payload == 0)
            EnsureWritable(EmptyReceiveFrameLength);
        else
            EnsureWritable(sizeof(uint) + words * sizeof(uint));

        if (payload == 0)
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

        if (payload == 0)
        {
            W32(0);
            return false;
        }

        W8(0);
        W8(channel);

        W8(_crazyMode
            ? FinalNodeSense
            : SenseLine(_receiveBuffer[channel, 0]));

        uint length =
            words * sizeof(uint) - headerLength;

        WBytes(
            MemoryMarshal.CreateReadOnlySpan(
                ref _receiveBuffer[channel, 0],
                (int)payload));

        uint padding = length - payload;

        if (padding != 0)
        {
            EnsureWritable(padding);

            new Span<byte>(
                DmaBufferOut,
                (int)padding).Clear();

            DmaBufferOut += padding;
            *DmaCountOut += padding;
        }

        _receiveLength[channel] = 0;

        return true;
    }
}
