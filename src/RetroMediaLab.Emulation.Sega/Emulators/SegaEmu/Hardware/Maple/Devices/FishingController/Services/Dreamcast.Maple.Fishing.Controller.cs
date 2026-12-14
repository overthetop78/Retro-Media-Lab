using RetroMediaLab.Chips.Controllers.Sega.Maple;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;
using static RetroMediaLab.Chips.Controllers.Sega.Maple.MapleProtocol;
using System.Buffers.Binary;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal sealed class DreamcastMapleFishingController
{
    private const uint DpadUp = 1u << 4;
    private const uint DpadDown = 1u << 5;
    private const uint DpadLeft = 1u << 6;
    private const uint DpadRight = 1u << 7;
    private const int ConditionSize = 12;
    private uint _analogToDpad = uint.MaxValue;

    internal byte Reply(int player, byte command, Span<byte> response, out int length)
    {
        switch (command)
        {
            case MDC_DeviceRequest:
            case MDC_AllStatusReq:
                return DreamcastMapleController.ReplyStatus(command, response, out length,
                    "Dreamcast Fishing Controller"u8, 0xfe063f00, 0x0258, 0x0960);
            case MDCF_GetCondition:
                length = ConditionSize;
                var (keys, x, y, _, rightTrigger) = MapleMachine.ReadControllerInput(player);
                var (secondX, secondY) = MapleMachine.ReadSecondaryStick(player);
                byte axisX = EncodeAxis(x);
                byte axisY = EncodeAxis(y);
                BinaryPrimitives.WriteUInt32LittleEndian(response, MFID_0_Input);
                BinaryPrimitives.WriteUInt16LittleEndian(response[4..], GetButtonState(keys, axisX, axisY));
                response[6] = (byte)(rightTrigger >> 8);
                response[7] = EncodeAxis(MapleMachine.ReadThirdHorizontalAxis(player));
                response[8] = axisX;
                response[9] = axisY;
                response[10] = EncodeAxis(secondX);
                response[11] = EncodeAxis(secondY);
                return MDRS_DataTransfer;
            default:
                length = 0;
                return command is MDC_DeviceReset or MDC_DeviceKill ? MDRS_DeviceReply : MDRE_UnknownCmd;
        }
    }

    private static byte EncodeAxis(short value) => (byte)((value >> 8) + 128);

    private static void RejectOppositeDirections(ref uint keys, uint directions)
    {
        if ((keys & directions) == 0)
            keys |= directions;
    }

    private ushort GetButtonState(uint keys, byte x, byte y)
    {
        if (x < 0x30)
        {
            _analogToDpad &= ~DpadLeft;
            _analogToDpad |= DpadRight;
        }
        else if (x > 0xd0)
        {
            _analogToDpad &= ~DpadRight;
            _analogToDpad |= DpadLeft;
        }
        else
        {
            if (x >= 0x40)
                _analogToDpad |= DpadLeft;
            if (x <= 0xc0)
                _analogToDpad |= DpadRight;
        }

        if (y < 0x30)
        {
            _analogToDpad &= ~DpadUp;
            _analogToDpad |= DpadDown;
        }
        else if (y > 0xd0)
        {
            _analogToDpad &= ~DpadDown;
            _analogToDpad |= DpadUp;
        }
        else
        {
            if (y >= 0x40)
                _analogToDpad |= DpadUp;
            if (y <= 0xc0)
                _analogToDpad |= DpadDown;
        }

        uint keyCode = keys & _analogToDpad;
        RejectOppositeDirections(ref keyCode, DpadUp | DpadDown);
        RejectOppositeDirections(ref keyCode, DpadLeft | DpadRight);
        return (ushort)(keyCode | 0xf901);
    }
}
