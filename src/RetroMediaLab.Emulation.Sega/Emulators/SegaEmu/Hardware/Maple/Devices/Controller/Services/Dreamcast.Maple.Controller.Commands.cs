using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple.MapleProtocol;
using System.Buffers.Binary;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal static partial class DreamcastMapleController
{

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

}
