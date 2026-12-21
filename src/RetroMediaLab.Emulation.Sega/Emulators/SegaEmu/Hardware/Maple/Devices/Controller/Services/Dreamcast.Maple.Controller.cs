namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal sealed partial class DreamcastMapleController
{
    private readonly MapleMachine _machine;
    internal DreamcastMapleController(MapleMachine machine) => _machine = machine;

    internal byte Reply(int player, byte command, Span<byte> response, out int length) =>
        Reply(player, command, response, out length, "Dreamcast Controller"u8,
            Capabilities, UnusedButtons, 0x01ae, 0x01f4, ControllerKind.Standard);

}
