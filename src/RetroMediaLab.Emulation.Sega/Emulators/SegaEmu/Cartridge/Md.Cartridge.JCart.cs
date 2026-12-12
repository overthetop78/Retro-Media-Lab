namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Cartridge;

internal sealed partial class MdCartridge
{
    private uint ReadJCart(uint address) =>
        (uint)ReadJCartController(JCartFirstController) |
        (((uint)ReadJCartController(JCartSecondController) & JCartDataMask) << JCartSecondControllerShift);

    private byte ReadJCartController(int controller) =>
        _input.DeviceTypes[controller] == (byte)Hardware.Input.SegaInputDeviceType.None
            ? JCartDisconnectedData : _input.gamepad_read(controller);

    private void WriteJCart(uint address, uint data)
    {
        byte signal = (byte)((data & JCartThInputMask) << JCartThShift);
        _input.gamepad_write(JCartFirstController, signal, JCartTh);
        _input.gamepad_write(JCartSecondController, signal, JCartTh);
    }
}
