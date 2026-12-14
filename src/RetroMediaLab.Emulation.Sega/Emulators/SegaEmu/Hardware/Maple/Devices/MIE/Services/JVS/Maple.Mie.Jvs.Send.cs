using System.Runtime.InteropServices;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal sealed unsafe partial class MapleMieImpl
{

    private void SendJvsMessage(
        uint node,
        uint channel,
        uint length,
        ReadOnlySpan<byte> data)
    {
        if (channel >= _receiveLength.Length)
        {
            throw new MapleFrameException(
                MapleFrameDiagnostics.InvalidJVSChannel);
        }

        if (length > (uint)data.Length)
        {
            throw new MapleFrameException(
                MapleFrameDiagnostics.InvalidJVSCommandLength);
        }

        if (length == 0 || node == 0 || node > IoBoards.Count)
            return;

        Span<byte> response =
            stackalloc byte[JvsCommandCapacity];

        uint outputLength = IoBoards[(int)node - 1]
            .HandleJvsMessage(
                data[..(int)length],
                length,
                response);

        if (outputLength == 0)
            return;

        if (outputLength > byte.MaxValue)
        {
            throw new MapleFrameException(
                MapleFrameDiagnostics.InvalidJVSResponseLength);
        }

        uint offset = _receiveLength[channel];

        int headerLength = _crazyMode ? 2 : 3;

        if (offset > JvsReceiveCapacity
            || outputLength + (uint)headerLength
                > JvsReceiveCapacity - offset)
        {
            return;
        }

        Span<byte> destination =
            MemoryMarshal.CreateSpan(
                ref _receiveBuffer[(int)channel, (int)offset],
                headerLength + (int)outputLength);

        if (_crazyMode)
        {
            destination[0] = 0;
            destination[1] = (byte)outputLength;
        }
        else
        {
            destination[0] = (byte)node;
            destination[1] = 0;
            destination[2] = (byte)outputLength;
        }

        response[..(int)outputLength].CopyTo(
            destination[headerLength..]);

        _receiveLength[channel] =
            offset + outputLength + (uint)headerLength;
    }

    private void SendJvsMessages(
        uint node,
        uint channel,
        bool useRepeat,
        uint length,
        byte* source,
        bool repeatFirst)
    {
        if (channel >= _receiveLength.Length
            || length > JvsCommandCapacity
            || (length != 0 && source == null))
        {
            throw new MapleFrameException(
                MapleFrameDiagnostics.InvalidJVSMessage);
        }

        if (node == AllNodes)
        {
            if (length == 0)
                return;

            var data = new ReadOnlySpan<byte>(
                source, (int)length);

            for (uint i = 0; i < IoBoards.Count; i++)
                SendJvsMessage(i + 1, channel, length, data);

            return;
        }

        if (node is < 1 or > JvsNodeCount)
            return;

        int index = (int)node - 1;

        int repeatLength = useRepeat
            ? _repeatRequests[index, 0]
            : 0;

        if (repeatLength == 0)
        {
            if (length != 0)
            {
                SendJvsMessage(
                    node,
                    channel,
                    length,
                    new ReadOnlySpan<byte>(
                        source, (int)length));
            }

            return;
        }

        if (length > JvsCommandCapacity - repeatLength)
        {
            throw new MapleFrameException(
                MapleFrameDiagnostics.CombinedJVSCommandExceedsCapacity);
        }

        int commandLength = (int)length;

        Span<byte> buffer =
            stackalloc byte[JvsCommandCapacity];

        var repeated =
            MemoryMarshal.CreateReadOnlySpan(
                ref _repeatRequests[index, 1],
                repeatLength);

        var current =
            new ReadOnlySpan<byte>(
                source, commandLength);

        if (repeatFirst)
        {
            repeated.CopyTo(buffer);

            current.CopyTo(
                buffer[repeatLength..]);
        }
        else
        {
            current.CopyTo(buffer);

            repeated.CopyTo(
                buffer[commandLength..]);
        }

        int total = commandLength + repeatLength;

        SendJvsMessage(
            node,
            channel,
            (uint)total,
            buffer[..total]);
    }
}
