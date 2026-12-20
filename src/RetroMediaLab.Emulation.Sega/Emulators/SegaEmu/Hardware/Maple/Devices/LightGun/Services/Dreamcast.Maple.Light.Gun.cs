using DreamcastBoard = RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.DreamcastEmulator;
using HollyChip = RetroMediaLab.Chips.Controllers.NEC.Holly.Holly;
using RetroMediaLab.Chips.Controllers.NEC.Holly;
using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple.MapleProtocol;
using System.Buffers.Binary;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal static class DreamcastMapleLightGun
{
    private const int StatusSize = 112;
    private const int ConditionSize = 12;
    private const uint Capabilities = 0xfe000000;
    private const uint VerticalDirections = 0x30;
    private const uint HorizontalDirections = 0xc0;
    private const uint Trigger = 1u << 2;
    private const uint Reload = 1u << 16;
    private const uint UnusedButtons = 0xff01;

    internal static byte Reply(int player, byte command, Span<byte> response, out int length)
    {
        switch (command)
        {
            case MDC_DeviceRequest:
            case MDC_AllStatusReq:
                length = StatusSize;
                response[..length].Clear();
                BinaryPrimitives.WriteUInt32LittleEndian(response, MFID_7_LightGun | MFID_0_Input);
                BinaryPrimitives.WriteUInt32LittleEndian(response[8..], Capabilities);
                response[16] = 1;
                response.Slice(18, 90).Fill((byte)' ');
                "Dreamcast Gun"u8.CopyTo(response[18..]);
                "Produced By or Under License From SEGA ENTERPRISES,LTD."u8.CopyTo(response[48..]);
                BinaryPrimitives.WriteUInt16LittleEndian(response[108..], 0x0069);
                BinaryPrimitives.WriteUInt16LittleEndian(response[110..], 0x0120);
                return command == MDC_DeviceRequest ? MDRS_DeviceStatus : MDRS_DeviceStatusAll;

            case MDCF_GetCondition:
                uint keys = MapleMachine.ReadControllerInput(player).Keys;
                if ((keys & VerticalDirections) == 0)
                    keys |= VerticalDirections;
                if ((keys & HorizontalDirections) == 0)
                    keys |= HorizontalDirections;
                if ((keys & Reload) == 0)
                    keys &= ~Trigger;

                length = ConditionSize;
                response[..length].Clear();
                BinaryPrimitives.WriteUInt32LittleEndian(response, MFID_0_Input);
                BinaryPrimitives.WriteUInt16LittleEndian(response[4..], (ushort)(keys | UnusedButtons));
                response[8..ConditionSize].Fill(0x80);
                return MDRS_DataTransfer;

            default:
                length = 0;
                return command is MDC_DeviceReset or MDC_DeviceKill ? MDRS_DeviceReply : MDRE_UnknownCmd;
        }
    }

    internal static bool SamplePosition(int player)
    {
        var (x, y, _) = MapleMachine.ReadAbsolutePointer(player);
        if ((MapleMachine.ReadControllerInput(player).Keys & Reload) == 0)
            (x, y) = (-1, -1);

        DreamcastBoard.Instance.Holly.GraphicsSampleLightGunPosition(x, y);
        return true;
    }
}
