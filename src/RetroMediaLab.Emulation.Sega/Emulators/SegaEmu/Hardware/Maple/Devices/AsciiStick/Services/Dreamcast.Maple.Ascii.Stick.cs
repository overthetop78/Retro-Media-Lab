namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal static partial class DreamcastMapleController
{

    internal static byte ReplyAsciiStick(int player, byte command, Span<byte> response, out int length) =>
        Reply(player, command, response, out length, "ASCII STICK"u8,
            0xff070000, 0xf800, 0x010e, 0x0172, ControllerKind.AsciiStick);

}
