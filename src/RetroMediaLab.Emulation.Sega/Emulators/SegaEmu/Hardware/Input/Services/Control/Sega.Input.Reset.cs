using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;

internal sealed partial class SegaInput
{
    public void input_reset()
    {
        for (int slot = 0; slot < SegaInputConstants.DeviceCount; slot++) ResetDevice(slot);
        for (int port = 0; port < SegaInputConstants.PortCount; port++)
            if ((SegaInputPortType)input.system[port] == SegaInputPortType.TeamPlayer) teamplayer_reset(port);
    }

    internal void ResetDevice(int slot)
    {
        switch ((SegaInputDeviceType)input.dev[slot])
        {
            case SegaInputDeviceType.Pad2Buttons:
            case SegaInputDeviceType.Pad3Buttons:
            case SegaInputDeviceType.Pad6Buttons: gamepad_reset(slot); break;
            case SegaInputDeviceType.LightGun: lightgun_reset(slot); break;
            case SegaInputDeviceType.Mouse: mouse_reset(slot); break;
            case SegaInputDeviceType.Activator: activator_reset(slot >> 2); break;
            case SegaInputDeviceType.Xe1Ap: xe_1ap_reset(slot); break;
            case SegaInputDeviceType.Paddle: paddle_reset(slot); break;
            case SegaInputDeviceType.SportsPad: sportspad_reset(slot); break;
            case SegaInputDeviceType.TerebiOekaki: terebi_oekaki_reset(); break;
            case SegaInputDeviceType.GraphicBoard: graphic_board_reset(slot); break;
        }
    }

    internal void ResetPortAdapter(int port)
    {
        switch ((SegaInputPortType)input.system[port])
        {
            case SegaInputPortType.TeamPlayer: teamplayer_reset(port); break;
            case SegaInputPortType.MasterTap: flipflop[port].Reset(); break;
            case SegaInputPortType.WayPlay: wayPlay.Reset(); break;
        }
    }

    public void io_reset()
    {
        if (SystemHardware.IsSixteenBit(system_hw)) ResetMegaDriveRegisters();
        else ResetMasterSystemRegisters();
        input_reset();
    }
}
