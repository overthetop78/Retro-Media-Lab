using RetroMediaLab.Chips.Common.Memory;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;
internal sealed partial class SegaInput
{
    private void BindIoPorts()
    {
        unchecked
        {

            switch ((SegaInputPortType)input.system[(int)(0)]) {
            case SegaInputPortType.Gamepad:
            {
            port[(int)(0)].data_w = ((unchecked((int)(input.dev[(int)(0)])) == 2) ? dummy_write : gamepad_1_write);
            port[(int)(0)].data_r = gamepad_1_read;
            break;
            }
            case SegaInputPortType.Mouse:
            {
            port[(int)(0)].data_w = Mouse1Write;
            port[(int)(0)].data_r = Mouse1Read;
            break;
            }
            case SegaInputPortType.Activator:
            {
            port[(int)(0)].data_w = activator_1_write;
            port[(int)(0)].data_r = activator_1_read;
            break;
            }
            case SegaInputPortType.Xe1Ap:
            {
            port[(int)(0)].data_w = xe_1ap_1_write;
            port[(int)(0)].data_r = xe_1ap_1_read;
            break;
            }
            case SegaInputPortType.WayPlay:
            {
            port[(int)(0)].data_w = wayplay_1_write;
            port[(int)(0)].data_r = wayplay_1_read;
            break;
            }
            case SegaInputPortType.TeamPlayer:
            {
            port[(int)(0)].data_w = teamplayer_1_write;
            port[(int)(0)].data_r = teamplayer_1_read;
            break;
            }
            case SegaInputPortType.MasterTap:
            {
            port[(int)(0)].data_w = mastertap_1_write;
            port[(int)(0)].data_r = mastertap_1_read;
            break;
            }
            case SegaInputPortType.LightPhaser:
            {
            port[(int)(0)].data_w = dummy_write;
            port[(int)(0)].data_r = phaser_1_read;
            break;
            }
            case SegaInputPortType.Paddle:
            {
            port[(int)(0)].data_w = paddle_1_write;
            port[(int)(0)].data_r = paddle_1_read;
            break;
            }
            case SegaInputPortType.SportsPad:
            {
            port[(int)(0)].data_w = sportspad_1_write;
            port[(int)(0)].data_r = sportspad_1_read;
            break;
            }
            case SegaInputPortType.GraphicBoard:
            {
            port[(int)(0)].data_w = GraphicBoard1Write;
            port[(int)(0)].data_r = GraphicBoard1Read;
            break;
            }
            case SegaInputPortType.Smash:
            {
            port[(int)(0)].data_w = dummy_write;
            port[(int)(0)].data_r = smash_1_read;
            break;
            }
            default:
            {
            port[(int)(0)].data_w = dummy_write;
            port[(int)(0)].data_r = dummy_read;
            break;
            }
            }
            switch ((SegaInputPortType)input.system[(int)(1)]) {
            case SegaInputPortType.Gamepad:
            {
            port[(int)(1)].data_w = ((unchecked((int)(input.dev[(int)(4)])) == 2) ? dummy_write : gamepad_2_write);
            port[(int)(1)].data_r = gamepad_2_read;
            break;
            }
            case SegaInputPortType.Mouse:
            {
            port[(int)(1)].data_w = Mouse2Write;
            port[(int)(1)].data_r = Mouse2Read;
            break;
            }
            case SegaInputPortType.Xe1Ap:
            {
            port[(int)(1)].data_w = xe_1ap_2_write;
            port[(int)(1)].data_r = xe_1ap_2_read;
            break;
            }
            case SegaInputPortType.Activator:
            {
            port[(int)(1)].data_w = activator_2_write;
            port[(int)(1)].data_r = activator_2_read;
            break;
            }
            case SegaInputPortType.Menacer:
            {
            port[(int)(1)].data_w = dummy_write;
            port[(int)(1)].data_r = menacer_read;
            break;
            }
            case SegaInputPortType.Justifier:
            {
            port[(int)(1)].data_w = justifier_write;
            port[(int)(1)].data_r = justifier_read;
            break;
            }
            case SegaInputPortType.WayPlay:
            {
            port[(int)(1)].data_w = wayplay_2_write;
            port[(int)(1)].data_r = wayplay_2_read;
            break;
            }
            case SegaInputPortType.TeamPlayer:
            {
            port[(int)(1)].data_w = teamplayer_2_write;
            port[(int)(1)].data_r = teamplayer_2_read;
            break;
            }
            case SegaInputPortType.MasterTap:
            {
            port[(int)(1)].data_w = mastertap_2_write;
            port[(int)(1)].data_r = mastertap_2_read;
            break;
            }
            case SegaInputPortType.LightPhaser:
            {
            port[(int)(1)].data_w = dummy_write;
            port[(int)(1)].data_r = phaser_2_read;
            break;
            }
            case SegaInputPortType.Paddle:
            {
            port[(int)(1)].data_w = paddle_2_write;
            port[(int)(1)].data_r = paddle_2_read;
            break;
            }
            case SegaInputPortType.SportsPad:
            {
            port[(int)(1)].data_w = sportspad_2_write;
            port[(int)(1)].data_r = sportspad_2_read;
            break;
            }
            case SegaInputPortType.GraphicBoard:
            {
            port[(int)(1)].data_w = GraphicBoard2Write;
            port[(int)(1)].data_r = GraphicBoard2Read;
            break;
            }
            case SegaInputPortType.Smash:
            {
            port[(int)(1)].data_w = dummy_write;
            port[(int)(1)].data_r = smash_2_read;
            break;
            }
            default:
            {
            port[(int)(1)].data_w = dummy_write;
            port[(int)(1)].data_r = dummy_read;
            break;
            }
            }
            port[2].data_w = _extensionWrite ?? dummy_write;
            port[2].data_r = _extensionRead ?? dummy_read;
            if (SystemHardware.IsSixteenBit(system_hw))
            {
                _megaDriveIo ??= new RetroMediaLab.Chips.IO.Yamaha.YM6046.Ym6046(io_reg);
                for (int index = 0; index < SegaInputConstants.PortCount + 1; index++)
                    _megaDriveIo.BindPort(index, port[index]);
            }
        }
    }
}
