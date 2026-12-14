using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;
using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple.MapleProtocol;
using System.Buffers.Binary;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal sealed class DreamcastMapleKeyboard
{
    private const int KeyCount = 6;
    private const int StatusSize = 112;
    private const int ConditionSize = 12;
    private const byte UsLayout = 2;

    private readonly byte[] _keys = new byte[KeyCount];
    private byte _modifiers;

    internal void SetInput(byte modifiers, ReadOnlySpan<byte> keys)
    {
        _modifiers = modifiers;
        _keys.AsSpan().Clear();
        keys.CopyTo(_keys);
    }

    internal byte Reply(int player, byte command, Span<byte> response, out int length)
    {
        switch (command)
        {
            case MDC_DeviceRequest:
            case MDC_AllStatusReq:
                length = StatusSize;
                response[..length].Clear();
                BinaryPrimitives.WriteUInt32LittleEndian(response, MFID_6_Keyboard);
                response[4] = UsLayout;
                response[5] = 5;
                response[7] = 0x80;
                response[16] = 0xFF;
                response.Slice(18, 90).Fill((byte)' ');
                "Emulated Dreamcast Keyboard"u8.CopyTo(response[18..]);
                "Produced By or Under License From SEGA ENTERPRISES,LTD."u8.CopyTo(response[48..]);
                BinaryPrimitives.WriteUInt16LittleEndian(response[108..], 0x01AE);
                BinaryPrimitives.WriteUInt16LittleEndian(response[110..], 0x01F5);
                return command == MDC_DeviceRequest ? MDRS_DeviceStatus : MDRS_DeviceStatusAll;
            case MDCF_GetCondition:
                length = ConditionSize;
                BinaryPrimitives.WriteUInt32LittleEndian(response, MFID_6_Keyboard);
                response[4] = _modifiers;
                response[5] = 0;
                _keys.CopyTo(response[6..]);
                return MDRS_DataTransfer;
            default:
                length = 0;
                return command is MDC_DeviceReset or MDC_DeviceKill ? MDRS_DeviceReply : MDRE_UnknownCmd;
        }
    }
}
