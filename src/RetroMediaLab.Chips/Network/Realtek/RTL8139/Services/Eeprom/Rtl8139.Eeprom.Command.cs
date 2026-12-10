namespace RetroMediaLab.Chips.Network.Realtek.RTL8139;

public sealed partial class Rtl8139
{
    private static void DecodeEepromCommand(Rtl8139Eeprom eeprom, byte command)
    {
        Log($"eeprom command 0x{command:x2}");
        switch (command & Chip9346_op_mask)
        {
            case Chip9346_op_read:
                eeprom.Address = (byte)(command & EepromAddressMask);
                eeprom.Output = eeprom.Contents[eeprom.Address];
                eeprom.Do = 0;
                eeprom.Tick = 0;
                eeprom.Mode = Chip9346_data_read;
                Log($"eeprom read from address 0x{eeprom.Address:x2} data=0x{eeprom.Output:x4}");
                break;
            case Chip9346_op_write:
                eeprom.Address = (byte)(command & EepromAddressMask);
                eeprom.Input = 0;
                eeprom.Tick = 0;
                eeprom.Mode = Chip9346_none;
                Log($"eeprom begin write to address 0x{eeprom.Address:x2}");
                break;
            default:
                eeprom.Mode = Chip9346_none;
                switch (command & Chip9346_op_ext_mask)
                {
                    case Chip9346_op_write_enable: Log("eeprom write enabled"); break;
                    case Chip9346_op_write_all: Log("eeprom begin write all"); break;
                    case Chip9346_op_write_disable: Log("eeprom write disabled"); break;
                }
                break;
        }
    }
}
