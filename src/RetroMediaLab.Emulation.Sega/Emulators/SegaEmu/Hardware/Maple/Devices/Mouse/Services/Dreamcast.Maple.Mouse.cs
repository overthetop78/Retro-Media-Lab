using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;
using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple.MapleProtocol;
using System.Buffers.Binary;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal sealed class DreamcastMapleMouse
{
    private const uint Capabilities = 0x00070E00;
    private const int StatusSize = 112;
    private const int ConditionSize = 24;
    private const int AxisCenter = 0x200;
    private const int AxisMaximum = 0x3FF;
    private const byte LeftButton = 4;
    private const byte RightButton = 2;
    private const byte MiddleButton = 8;

    private byte _buttons = byte.MaxValue;
    private (long X, long Y, long Wheel) _movement;

    internal void SetInput(EmulationPointerState pointer)
    {
        _buttons = (byte)(byte.MaxValue ^ ((pointer.Left ? LeftButton : 0)
            | (pointer.Right ? RightButton : 0) | (pointer.Middle ? MiddleButton : 0)));
        _movement.X += pointer.DeltaX;
        _movement.Y += pointer.DeltaY;
        _movement.Wheel += pointer.Wheel;
    }

    internal byte Reply(int player, byte command, Span<byte> response, out int length)
    {
        switch (command)
        {
            case MDC_DeviceRequest:
            case MDC_AllStatusReq:
                length = StatusSize;
                response[..length].Clear();
                BinaryPrimitives.WriteUInt32LittleEndian(response, MFID_9_Mouse);
                BinaryPrimitives.WriteUInt32LittleEndian(response[4..], Capabilities);
                response[16] = byte.MaxValue;
                response.Slice(18, 90).Fill((byte)' ');
                "Emulated Dreamcast Mouse"u8.CopyTo(response[18..]);
                "Produced By or Under License From SEGA ENTERPRISES,LTD."u8.CopyTo(response[48..]);
                BinaryPrimitives.WriteUInt16LittleEndian(response[108..], 0x0190);
                BinaryPrimitives.WriteUInt16LittleEndian(response[110..], 0x01F4);
                return command == MDC_DeviceRequest ? MDRS_DeviceStatus : MDRS_DeviceStatusAll;
            case MDCF_GetCondition:
                length = ConditionSize;
                response[..length].Clear();
                BinaryPrimitives.WriteUInt32LittleEndian(response, MFID_9_Mouse);
                response[4] = _buttons;
                WriteAxis(response[8..], _movement.X);
                WriteAxis(response[10..], _movement.Y);
                WriteAxis(response[12..], _movement.Wheel);
                for (int offset = 14; offset < length; offset += sizeof(ushort))
                    WriteAxis(response[offset..], 0);
                _movement = default;
                return MDRS_DataTransfer;
            default:
                length = 0;
                return command is MDC_DeviceReset or MDC_DeviceKill ? MDRS_DeviceReply : MDRE_UnknownCmd;
        }
    }

    private static void WriteAxis(Span<byte> destination, long relative) =>
        BinaryPrimitives.WriteUInt16LittleEndian(destination, (ushort)(Math.Clamp(relative, -AxisCenter, AxisMaximum - AxisCenter) + AxisCenter));
}
