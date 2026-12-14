using RetroMediaLab.Chips.Controllers.Sega.Maple;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;
using static RetroMediaLab.Chips.Controllers.Sega.Maple.MapleProtocol;
using System.Buffers.Binary;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal static class DreamcastMapleController
{
    private const uint Capabilities = 0xfe060f00;
    private const uint VerticalDirections = 0x30;
    private const uint HorizontalDirections = 0xc0;
    private const uint SecondaryVerticalDirections = 0x3000;
    private const uint SecondaryHorizontalDirections = 0xc000;
    private const uint UnusedButtons = 0xf901;
    private const int StickCenter = 128;
    private const int StatusSize = 112;
    private const int ConditionSize = 12;
    private static ReadOnlySpan<byte> Version => "Version 1.010,1998/09/28,315-6211-AB   ,Analog Module : The 4th Edition.5/8  +DF"u8;

    private enum ControllerKind { Standard, TwinStick, AsciiStick, Maracas, PopnMusic, Racing, Densha, Panther }

    internal static byte Reply(int player, byte command, Span<byte> response, out int length) =>
        Reply(player, command, response, out length, "Dreamcast Controller"u8,
            Capabilities, UnusedButtons, 0x01ae, 0x01f4, ControllerKind.Standard);

    internal static byte ReplyTwinStick(int player, byte command, Span<byte> response, out int length) =>
        Reply(player, command, response, out length, "Twin Stick"u8,
            0xfefe0000, 0x0101, 0x00dc, 0x012c, ControllerKind.TwinStick);

    internal static byte ReplyAsciiStick(int player, byte command, Span<byte> response, out int length) =>
        Reply(player, command, response, out length, "ASCII STICK"u8,
            0xff070000, 0xf800, 0x010e, 0x0172, ControllerKind.AsciiStick);

    internal static byte ReplyMaracas(int player, byte command, Span<byte> response, out int length) =>
        Reply(player, command, response, out length, "Maracas Controller"u8,
            0x0f093c00, 0xf6f0, 0x044c, 0x0546, ControllerKind.Maracas);

    internal static byte ReplyPopnMusic(int player, byte command, Span<byte> response, out int length) =>
        Reply(player, command, response, out length, "pop'n music controller"u8,
            0xff060000, 0xf100, 0x00aa, 0x012c, ControllerKind.PopnMusic);

    internal static byte ReplyRacing(int player, byte command, Span<byte> response, out int length) =>
        Reply(player, command, response, out length, "Racing Controller"u8,
            0xfe000700, 0xff01, 0x01b8, 0x0226, ControllerKind.Racing);

    internal static byte ReplyDensha(int player, byte command, Span<byte> response, out int length) =>
        Reply(player, command, response, out length, "TAITO 001 Controller"u8,
            0xff0f3f00, 0xf000, 0x00dc, 0x01f4, ControllerKind.Densha);

    internal static byte ReplyPanther(int player, byte command, Span<byte> response, out int length) =>
        Reply(player, command, response, out length, "Dreamcast PantherDC Controller"u8,
            0xffff3f00, 0, 0x01ae, 0x01f4, ControllerKind.Panther);

    private static byte Reply(int player, byte command, Span<byte> response, out int length,
        ReadOnlySpan<byte> name, uint capabilities, uint unusedButtons, ushort current, ushort maximumCurrent,
        ControllerKind kind)
    {
        switch (command)
        {
            case MDC_DeviceRequest:
            case MDC_AllStatusReq:
                return ReplyStatus(command, response, out length, name, capabilities, current, maximumCurrent);
            case MDCF_GetCondition:
                length = ConditionSize;
                var (keys, x, y, leftTrigger, rightTrigger) = MapleMachine.ReadControllerInput(player);
                if (kind == ControllerKind.Racing)
                {
                    byte steering = EncodeAxis(x);
                    if (steering < 0x40)
                        keys &= ~(1u << 6);
                    else if (steering > 0xbe)
                        keys &= ~(1u << 7);
                }
                if (kind is not (ControllerKind.Maracas or ControllerKind.PopnMusic or ControllerKind.Densha))
                {
                    RejectOppositeDirections(ref keys, VerticalDirections);
                    RejectOppositeDirections(ref keys, HorizontalDirections);
                }
                if (kind is ControllerKind.TwinStick or ControllerKind.Panther)
                {
                    RejectOppositeDirections(ref keys, SecondaryVerticalDirections);
                    RejectOppositeDirections(ref keys, SecondaryHorizontalDirections);
                }

                BinaryPrimitives.WriteUInt32LittleEndian(response, MFID_0_Input);
                BinaryPrimitives.WriteUInt16LittleEndian(response[4..], (ushort)(keys | unusedButtons));
                if (kind == ControllerKind.Maracas)
                {
                    var (secondX, secondY) = MapleMachine.ReadSecondaryStick(player);
                    response[6] = response[7] = 0;
                    response[8] = EncodeAxis(x);
                    response[9] = EncodeAxis(y);
                    response[10] = EncodeAxis(secondX);
                    response[11] = EncodeAxis(secondY);
                    return MDRS_DataTransfer;
                }

                response[6..ConditionSize].Fill(StickCenter);
                switch (kind)
                {
                    case ControllerKind.PopnMusic:
                        response[6..8].Clear();
                        break;
                    case ControllerKind.Densha:
                        response[6..ConditionSize].Fill(byte.MaxValue);
                        response[8..10].Clear();
                        break;
                    case ControllerKind.Racing:
                        response[6] = (byte)(rightTrigger >> 8);
                        response[7] = (byte)(leftTrigger >> 8);
                        response[8] = EncodeAxis(x);
                        break;
                    case ControllerKind.Standard:
                    case ControllerKind.Panther:
                        response[6] = (byte)(rightTrigger >> 8);
                        response[7] = (byte)(leftTrigger >> 8);
                        WriteStick(response[8..], x, y);
                        if (kind == ControllerKind.Panther)
                        {
                            var (secondX, secondY) = MapleMachine.ReadSecondaryStick(player);
                            WriteStick(response[10..], secondX, secondY);
                        }
                        break;
                }
                return MDRS_DataTransfer;
            default:
                length = 0;
                return command is MDC_DeviceReset or MDC_DeviceKill ? MDRS_DeviceReply : MDRE_UnknownCmd;
        }
    }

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

    private static byte EncodeAxis(short value) => (byte)((value >> 8) + StickCenter);

    private static void WriteStick(Span<byte> response, short x, short y)
    {
        var stickX = (sbyte)(x >> 8);
        var stickY = (sbyte)(y >> 8);
        float magnitudeSquared = stickX * stickX + stickY * stickY;
        if (magnitudeSquared > StickCenter * StickCenter)
        {
            float scale = MathF.Sqrt(magnitudeSquared) / StickCenter;
            stickX = unchecked((sbyte)MathF.Round(stickX / scale, MidpointRounding.AwayFromZero));
            stickY = unchecked((sbyte)MathF.Round(stickY / scale, MidpointRounding.AwayFromZero));
        }

        response[0] = (byte)(stickX + StickCenter);
        response[1] = (byte)(stickY + StickCenter);
    }

    private static void RejectOppositeDirections(ref uint keys, uint directions)
    {
        if ((keys & directions) == 0)
            keys |= directions;
    }
}
