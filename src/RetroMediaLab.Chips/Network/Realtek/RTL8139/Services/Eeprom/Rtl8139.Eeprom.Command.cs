namespace RetroMediaLab.Chips.Network.Realtek.RTL8139;

public sealed partial class Rtl8139
{
    private static void DecodeEepromCommand(Rtl8139Eeprom eeprom, byte command)
    {
        switch (command & Chip9346_op_mask)
        {
            case Chip9346_op_read:
                eeprom.Address = (byte)(command & EepromAddressMask);
                eeprom.Output = eeprom.Contents[eeprom.Address];
                eeprom.Do = 0; // READ dummy bit before the first data word.
                eeprom.Tick = 0;
                eeprom.Mode = Chip9346_data_read;
                break;
            case Chip9346_op_write:
                eeprom.Address = (byte)(command & EepromAddressMask);
                eeprom.Input = 0;
                eeprom.Tick = 0;
                eeprom.Mode = Chip9346_data_write;
                break;
            case Chip9346_op_erase:
                if (eeprom.WriteEnabled) eeprom.Contents[command & EepromAddressMask] = ushort.MaxValue;
                eeprom.Do = 1;
                eeprom.Mode = Chip9346_none;
                break;
            default:
                eeprom.Mode = Chip9346_none;
                switch (command & Chip9346_op_ext_mask)
                {
                    case Chip9346_op_write_enable:
                        eeprom.WriteEnabled = true;
                        break;
                    case Chip9346_op_write_disable:
                        eeprom.WriteEnabled = false;
                        break;
                    case Chip9346_op_write_all:
                        eeprom.Mode = Chip9346_data_write_all;
                        eeprom.Tick = 0;
                        eeprom.Input = 0;
                        break;
                    case Chip9346_op_erase_all:
                        if (eeprom.WriteEnabled) Array.Fill(eeprom.Contents, ushort.MaxValue);
                        eeprom.Do = 1;
                        break;
                }
                break;
        }
    }
}
