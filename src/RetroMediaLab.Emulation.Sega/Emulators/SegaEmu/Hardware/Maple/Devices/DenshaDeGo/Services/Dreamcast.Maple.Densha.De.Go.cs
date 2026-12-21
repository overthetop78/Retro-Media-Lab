namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal sealed partial class DreamcastMapleController
{

    internal byte ReplyDensha(int player, byte command, Span<byte> response, out int length) =>
        Reply(player, command, response, out length, "TAITO 001 Controller"u8,
            0xff0f3f00, 0xf000, 0x00dc, 0x01f4, ControllerKind.Densha);

}
