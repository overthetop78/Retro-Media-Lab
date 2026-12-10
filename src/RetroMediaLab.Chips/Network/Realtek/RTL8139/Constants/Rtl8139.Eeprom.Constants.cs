namespace RetroMediaLab.Chips.Network.Realtek.RTL8139;

public sealed partial class Rtl8139
{
    private const int Cfg9346_Normal = 0x00;
    private const int Cfg9346_Autoload = 0x40;
    private const int Cfg9346_Programming = 0x80;
    private const int Cfg9346_ConfigWrite = 0xC0;
    private const int Chip9346_op_mask = 0xc0;
    private const int Chip9346_op_read = 0x80;
    private const int Chip9346_op_write = 0x40;
    private const int Chip9346_op_erase = 0xc0;
    private const int Chip9346_op_ext_mask = 0xf0;
    private const int Chip9346_op_write_enable = 0x30;
    private const int Chip9346_op_write_all = 0x10;
    private const int Chip9346_op_erase_all = 0x20;
    private const int EepromWriteEnabledContextFlag = 0x100;
    private const int Chip9346_op_write_disable = 0x00;
    private const int Chip9346_none = 0;
    private const int Chip9346_enter_command_mode = Chip9346_none + 1;
    private const int Chip9346_read_command = Chip9346_enter_command_mode + 1;
    private const int Chip9346_data_read = Chip9346_read_command + 1;
    private const int Chip9346_data_write = Chip9346_data_read + 1;
    private const int Chip9346_data_write_all = Chip9346_data_write + 1;

    private const int EepromAddressMask = 63;
}
