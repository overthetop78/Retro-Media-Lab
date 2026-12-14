namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal static partial class DreamcastMapleController
{

    internal static byte ReplyPopnMusic(int player, byte command, Span<byte> response, out int length) =>
        Reply(player, command, response, out length, "pop'n music controller"u8,
            0xff060000, 0xf100, 0x00aa, 0x012c, ControllerKind.PopnMusic);

}
