using RetroMediaLab.Chips.Common.Memory;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;
internal sealed partial class SegaInput
{
    public void input_init()
    {
        if (_deviceConfiguration.AdditionalPads && (SegaInputPortType)input.system[1] is
            SegaInputPortType.TeamPlayer or SegaInputPortType.MasterTap or SegaInputPortType.WayPlay or SegaInputPortType.Justifier)
            throw new ArgumentException(nameof(_deviceConfiguration));
        unchecked
        {
            int i = default;
            int padtype = default;
            int player = 0;
            for (i = 0; (i < SegaInputConstants.DeviceCount); i++) {
            input.dev[(int)(i)] = (byte)SegaInputDeviceType.None;
            input.pad[(int)(i)] = unchecked((ushort)(0));
            }
            if (_deviceConfiguration.PrimaryDevice != byte.MaxValue)
            {
                input.dev[0] = _deviceConfiguration.PrimaryDevice;
                return;
            }
            padtype = _deviceConfiguration.AutomaticPadType;
            switch ((SegaInputPortType)input.system[(int)(0)]) {
            case SegaInputPortType.Gamepad:
            {
            if ((unchecked((int)(configuredPadTypes[(int)(player)])) != SegaInputConstants.AutomaticPadSelection)) {
            input.dev[(int)(0)] = configuredPadTypes[(int)(player)];
            } else {
            input.dev[(int)(0)] = unchecked((byte)(padtype));
            }
            player++;
            break;
            }
            case SegaInputPortType.Mouse:
            {
            input.dev[(int)(0)] = (byte)SegaInputDeviceType.Mouse;
            player++;
            break;
            }
            case SegaInputPortType.Activator:
            {
            input.dev[(int)(0)] = (byte)SegaInputDeviceType.Activator;
            player++;
            break;
            }
            case SegaInputPortType.Xe1Ap:
            {
            input.dev[(int)(0)] = (byte)SegaInputDeviceType.Xe1Ap;
            player++;
            break;
            }
            case SegaInputPortType.WayPlay:
            {
            for (i = 0; (i < 4); i++) {
            if ((player < 8)) {
            if ((unchecked((int)(configuredPadTypes[(int)(player)])) != SegaInputConstants.AutomaticPadSelection)) {
            input.dev[(int)(i)] = ConfiguredAdapterPad(player);
            } else {
            input.dev[(int)(i)] = unchecked((byte)((padtype & 1)));
            }
            player++;
            }
            }
            break;
            }
            case SegaInputPortType.TeamPlayer:
            {
            for (i = 0; (i < 4); i++) {
            if ((player < 8)) {
            if ((unchecked((int)(configuredPadTypes[(int)(player)])) != SegaInputConstants.AutomaticPadSelection)) {
            input.dev[(int)(i)] = ConfiguredAdapterPad(player);
            } else {
            input.dev[(int)(i)] = unchecked((byte)((padtype & 1)));
            }
            player++;
            }
            }
            teamplayer_init(0);
            break;
            }
            case SegaInputPortType.MasterTap:
            {
            for (i = 0; (i < 4); i++) {
            if ((player < 8)) {
            input.dev[(int)(i)] = configuredPadTypes[player] == (byte)SegaInputDeviceType.None
                ? (byte)SegaInputDeviceType.None : (byte)SegaInputDeviceType.Pad2Buttons;
            player++;
            }
            }
            break;
            }
            case SegaInputPortType.LightPhaser:
            {
            input.dev[(int)(0)] = (byte)SegaInputDeviceType.LightGun;
            player++;
            break;
            }
            case SegaInputPortType.Paddle:
            {
            input.dev[(int)(0)] = (byte)SegaInputDeviceType.Paddle;
            player++;
            break;
            }
            case SegaInputPortType.SportsPad:
            {
            input.dev[(int)(0)] = (byte)SegaInputDeviceType.SportsPad;
            player++;
            break;
            }
            case SegaInputPortType.GraphicBoard:
            {
            input.dev[(int)(0)] = (byte)SegaInputDeviceType.GraphicBoard;
            player++;
            break;
            }
            case SegaInputPortType.Smash:
            {
            input.dev[(int)(0)] = (byte)SegaInputDeviceType.Smash;
            player++;
            break;
            }
            }
            if ((player == 8)) {
            return;
            }
            switch ((SegaInputPortType)input.system[(int)(1)]) {
            case SegaInputPortType.Gamepad:
            {
            if ((unchecked((int)(configuredPadTypes[(int)(player)])) != SegaInputConstants.AutomaticPadSelection)) {
            input.dev[(int)(4)] = configuredPadTypes[(int)(player)];
            } else {
            input.dev[(int)(4)] = unchecked((byte)(padtype));
            }
            player++;
            break;
            }
            case SegaInputPortType.Mouse:
            {
            input.dev[(int)(4)] = (byte)SegaInputDeviceType.Mouse;
            player++;
            break;
            }
            case SegaInputPortType.Activator:
            {
            input.dev[(int)(4)] = (byte)SegaInputDeviceType.Activator;
            player++;
            break;
            }
            case SegaInputPortType.Xe1Ap:
            {
            input.dev[(int)(4)] = (byte)SegaInputDeviceType.Xe1Ap;
            player++;
            break;
            }
            case SegaInputPortType.Menacer:
            {
            input.dev[(int)(4)] = (byte)SegaInputDeviceType.LightGun;
            player++;
            break;
            }
            case SegaInputPortType.Justifier:
            {
            for (i = 4; (i < 6); i++) {
            if ((player < 8)) {
            input.dev[(int)(i)] = (byte)SegaInputDeviceType.LightGun;
            player++;
            }
            }
            break;
            }
            case SegaInputPortType.TeamPlayer:
            {
            for (i = 4; (i < SegaInputConstants.DeviceCount); i++) {
            if ((player < 8)) {
            if ((unchecked((int)(configuredPadTypes[(int)(player)])) != SegaInputConstants.AutomaticPadSelection)) {
            input.dev[(int)(i)] = ConfiguredAdapterPad(player);
            } else {
            input.dev[(int)(i)] = unchecked((byte)((padtype & 1)));
            }
            player++;
            }
            }
            teamplayer_init(1);
            break;
            }
            case SegaInputPortType.MasterTap:
            {
            for (i = 4; (i < SegaInputConstants.DeviceCount); i++) {
            if ((player < 8)) {
            input.dev[(int)(i)] = configuredPadTypes[player] == (byte)SegaInputDeviceType.None
                ? (byte)SegaInputDeviceType.None : (byte)SegaInputDeviceType.Pad2Buttons;
            player++;
            }
            }
            break;
            }
            case SegaInputPortType.LightPhaser:
            {
            input.dev[(int)(4)] = (byte)SegaInputDeviceType.LightGun;
            player++;
            break;
            }
            case SegaInputPortType.Paddle:
            {
            input.dev[(int)(4)] = (byte)SegaInputDeviceType.Paddle;
            player++;
            break;
            }
            case SegaInputPortType.SportsPad:
            {
            input.dev[(int)(4)] = (byte)SegaInputDeviceType.SportsPad;
            player++;
            break;
            }
            case SegaInputPortType.GraphicBoard:
            {
            input.dev[(int)(4)] = (byte)SegaInputDeviceType.GraphicBoard;
            player++;
            break;
            }
            case SegaInputPortType.Smash:
            {
            input.dev[(int)(4)] = (byte)SegaInputDeviceType.Smash;
            player++;
            break;
            }
            }
            if (_deviceConfiguration.AdditionalPads) {
            for (i = 5; (i < 7); i++) {
            if ((player < 8)) {
            if ((unchecked((int)(configuredPadTypes[(int)(player)])) != SegaInputConstants.AutomaticPadSelection)) {
            input.dev[(int)(i)] = ConfiguredAdapterPad(player);
            } else {
            input.dev[(int)(i)] = unchecked((byte)((padtype & 1)));
            }
            player++;
            }
            }
            }
        }
    }
    private byte ConfiguredAdapterPad(int player) => configuredPadTypes[player] == (byte)SegaInputDeviceType.None
        ? (byte)SegaInputDeviceType.None
        : (byte)(configuredPadTypes[player] & SegaInputConstants.MegaDrivePadTypeMask);

    public void io_init() { input_init(); BindIoPorts(); }
}
