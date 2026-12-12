using RetroMediaLab.Chips.Common.Memory;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;
internal sealed partial class SegaInput
{
    public void input_refresh()
    {
        unchecked
        {
            int i = default;
            for (i = 0; (i < SegaInputConstants.DeviceCount); i++) {
            switch ((SegaInputDeviceType)input.dev[(int)(i)]) {
            case SegaInputDeviceType.Pad6Buttons:
            {
            gamepad_refresh(i);
            break;
            }
            case SegaInputDeviceType.LightGun:
            {
            lightgun_refresh(i);
            break;
            }
            }
            }
        }
    }
    public void input_end_frame(uint cycles)
    {
        unchecked
        {
            int i = default;
            for (i = 0; (i < SegaInputConstants.DeviceCount); i++) {
            switch ((SegaInputDeviceType)input.dev[(int)(i)]) {
            case SegaInputDeviceType.Pad3Buttons:
            case SegaInputDeviceType.Pad6Buttons:
            {
            gamepad_end_frame(i, cycles);
            break;
            }
            }
            }
        }
    }
}
