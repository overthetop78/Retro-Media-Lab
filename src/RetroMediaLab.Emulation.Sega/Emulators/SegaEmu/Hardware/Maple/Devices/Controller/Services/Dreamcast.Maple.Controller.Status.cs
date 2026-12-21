using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple.MapleProtocol;
using System.Buffers.Binary;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal sealed partial class DreamcastMapleController
{

    internal static byte ReplyStatus(byte command, Span<byte> response, out int length,
        ReadOnlySpan<byte> name, uint capabilities, ushort current, ushort maximumCurrent)
    {
        length = StatusSize;
        response[..length].Clear();
        BinaryPrimitives.WriteUInt32LittleEndian(response, MFID_0_Input);
        BinaryPrimitives.WriteUInt32LittleEndian(response[4..], capabilities);
        response[16] = byte.MaxValue;
        response.Slice(18, 90).Fill((byte)' ');
        name.CopyTo(response[18..]);
        "Produced By or Under License From SEGA ENTERPRISES,LTD."u8.CopyTo(response[48..]);
        BinaryPrimitives.WriteUInt16LittleEndian(response[108..], current);
        BinaryPrimitives.WriteUInt16LittleEndian(response[110..], maximumCurrent);
        if (command == MDC_DeviceRequest)
            return MDRS_DeviceStatus;

        Version.CopyTo(response[StatusSize..]);
        length += Version.Length;
        return MDRS_DeviceStatusAll;
    }

}
