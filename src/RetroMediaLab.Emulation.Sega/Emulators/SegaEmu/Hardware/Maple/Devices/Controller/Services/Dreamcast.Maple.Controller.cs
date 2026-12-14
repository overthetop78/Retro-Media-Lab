namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal static partial class DreamcastMapleController
{

    internal static byte Reply(int player, byte command, Span<byte> response, out int length) =>
        Reply(player, command, response, out length, "Dreamcast Controller"u8,
            Capabilities, UnusedButtons, 0x01ae, 0x01f4, ControllerKind.Standard);

}
