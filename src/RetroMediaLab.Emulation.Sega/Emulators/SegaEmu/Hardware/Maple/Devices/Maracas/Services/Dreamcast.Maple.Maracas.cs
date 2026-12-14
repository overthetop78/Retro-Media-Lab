namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal static partial class DreamcastMapleController
{

    internal static byte ReplyMaracas(int player, byte command, Span<byte> response, out int length) =>
        Reply(player, command, response, out length, "Maracas Controller"u8,
            0x0f093c00, 0xf6f0, 0x044c, 0x0546, ControllerKind.Maracas);

}
