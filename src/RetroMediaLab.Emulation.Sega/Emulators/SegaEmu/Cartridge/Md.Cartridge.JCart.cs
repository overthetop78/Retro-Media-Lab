namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Cartridge;

internal sealed partial class MdCartridge
{
    private const int JCartFirstController = 5;
    private const int JCartSecondController = 6;
    private const uint JCartDataMask = 0x3f;
    private const byte JCartTh = 0x40;
    private uint ReadJCart(uint address) =>
        (uint)_input.gamepad_read(JCartFirstController) |
        (((uint)_input.gamepad_read(JCartSecondController) & JCartDataMask) << 8);

    private void WriteJCart(uint address, uint data)
    {
        byte signal = (byte)((data & 1) << 6);
        _input.gamepad_write(JCartFirstController, signal, JCartTh);
        _input.gamepad_write(JCartSecondController, signal, JCartTh);
    }
}
