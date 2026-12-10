namespace RetroMediaLab.Chips.Network.Realtek.RTL8139;

public sealed partial class Rtl8139
{
    private static void ShiftEepromClock(Rtl8139Eeprom eeprom)
    {
        int bit = eeprom.Di != 0 ? 1 : 0;
        eeprom.Tick++;
        Log($"eeprom: tick {eeprom.Tick} eedi={eeprom.Di} eedo={eeprom.Do}");
        switch (eeprom.Mode)
        {
            case Chip9346_enter_command_mode:
                if (bit != 0)
                {
                    eeprom.Mode = Chip9346_read_command;
                    eeprom.Tick = 0;
                    eeprom.Input = 0;
                    Log("eeprom: +++ synchronized, begin command read");
                }
                break;
            case Chip9346_read_command:
                eeprom.Input = (ushort)((eeprom.Input << 1) | (bit & 1));
                if (eeprom.Tick == 8)
                    DecodeEepromCommand(eeprom, (byte)(eeprom.Input & 0xff));
                break;
            case Chip9346_data_read:
                eeprom.Do = (byte)((eeprom.Output & 0x8000) != 0 ? 1 : 0);
                eeprom.Output <<= 1;
                if (eeprom.Tick == 16)
                {
                    eeprom.Mode = Chip9346_enter_command_mode;
                    eeprom.Input = 0;
                    eeprom.Tick = 0;
                    Log("eeprom: +++ end of read, awaiting next command");
                }
                break;
            case Chip9346_data_write:
                eeprom.Input = (ushort)((eeprom.Input << 1) | (bit & 1));
                if (eeprom.Tick == 16)
                {
                    Log($"eeprom write to address 0x{eeprom.Address:x2} data=0x{eeprom.Input:x4}");
                    eeprom.Contents[eeprom.Address] = eeprom.Input;
                    eeprom.Mode = Chip9346_none;
                    eeprom.Tick = 0;
                    eeprom.Input = 0;
                }
                break;
            case Chip9346_data_write_all:
                eeprom.Input = (ushort)((eeprom.Input << 1) | (bit & 1));
                if (eeprom.Tick == 16)
                {
                    Array.Fill(eeprom.Contents, eeprom.Input);
                    Log($"eeprom filled with data=0x{eeprom.Input:x4}");
                    eeprom.Mode = Chip9346_enter_command_mode;
                    eeprom.Tick = 0;
                    eeprom.Input = 0;
                }
                break;
        }
    }
}
