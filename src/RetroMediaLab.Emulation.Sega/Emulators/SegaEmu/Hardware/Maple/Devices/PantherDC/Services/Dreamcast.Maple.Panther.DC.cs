namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal static partial class DreamcastMapleController
{

    internal static byte ReplyPanther(int player, byte command, Span<byte> response, out int length) =>
        Reply(player, command, response, out length, "Dreamcast PantherDC Controller"u8,
            0xffff3f00, 0, 0x01ae, 0x01f4, ControllerKind.Panther);

}
