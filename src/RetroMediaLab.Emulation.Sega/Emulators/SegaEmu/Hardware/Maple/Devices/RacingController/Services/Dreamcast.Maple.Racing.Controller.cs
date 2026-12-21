namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal sealed partial class DreamcastMapleController
{

    internal byte ReplyRacing(int player, byte command, Span<byte> response, out int length) =>
        Reply(player, command, response, out length, "Racing Controller"u8,
            0xfe000700, 0xff01, 0x01b8, 0x0226, ControllerKind.Racing);

}
