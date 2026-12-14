namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal static partial class DreamcastMapleController
{

    internal static byte ReplyTwinStick(int player, byte command, Span<byte> response, out int length) =>
        Reply(player, command, response, out length, "Twin Stick"u8,
            0xfefe0000, 0x0101, 0x00dc, 0x012c, ControllerKind.TwinStick);

}
