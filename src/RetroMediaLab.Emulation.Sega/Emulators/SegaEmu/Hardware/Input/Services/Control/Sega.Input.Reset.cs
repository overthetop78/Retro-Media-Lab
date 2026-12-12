using RetroMediaLab.Chips.Common.Memory;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;
internal sealed partial class SegaInput
{
    public void input_reset()
    {
        unchecked
        {
            int i = default;
            for (i = 0; (i < SegaInputConstants.DeviceCount); i++) {
            switch ((SegaInputDeviceType)input.dev[(int)(i)]) {
            case SegaInputDeviceType.Pad2Buttons:
            case SegaInputDeviceType.Pad3Buttons:
            case SegaInputDeviceType.Pad6Buttons:
            {
            gamepad_reset(i);
            break;
            }
            case SegaInputDeviceType.LightGun:
            {
            lightgun_reset(i);
            break;
            }
            case SegaInputDeviceType.Mouse:
            {
            mouse_reset(i);
            break;
            }
            case SegaInputDeviceType.Activator:
            {
            activator_reset((i >> 2));
            break;
            }
            case SegaInputDeviceType.Xe1Ap:
            {
            xe_1ap_reset(i);
            break;
            }
            case SegaInputDeviceType.Paddle:
            {
            paddle_reset(i);
            break;
            }
            case SegaInputDeviceType.SportsPad:
            {
            sportspad_reset(i);
            break;
            }
            case SegaInputDeviceType.TerebiOekaki:
            {
            terebi_oekaki_reset();
            break;
            }
            case SegaInputDeviceType.GraphicBoard:
            {
            graphic_board_reset(i);
            break;
            }
            default:
            {
            break;
            }
            }
            }
            for (i = 0; (i < SegaInputConstants.PortCount); i++) {
            if ((unchecked((int)(input.system[(int)(i)])) == 13)) {
            teamplayer_reset(i);
            }
            }
        }
    }
    public void io_reset()
    {
        if (SystemHardware.IsSixteenBit(system_hw)) ResetMegaDriveRegisters();
        else ResetMasterSystemRegisters();
        input_reset();
    }
}
