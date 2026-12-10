namespace RetroMediaLab.Chips.Network.Realtek.RTL8139;

public sealed partial class Rtl8139
{
    private static int GetEepromWire(Rtl8139State state) =>
        state.Eeprom.Cs == 0 ? 0 : state.Eeprom.Do;

    private static void SetEepromWire(Rtl8139State state, int cs, int sk, int di)
    {
        var eeprom = state.Eeprom;
        byte oldCs = eeprom.Cs;
        byte oldSk = eeprom.Sk;
        eeprom.Cs = (byte)cs;
        eeprom.Sk = (byte)sk;
        eeprom.Di = (byte)di;
        Log($"eeprom: +++ wires CS={eeprom.Cs} SK={eeprom.Sk} DI={eeprom.Di} DO={eeprom.Do}");
        if (oldCs == 0 && cs != 0)
        {
            eeprom.Tick = 0;
            eeprom.Input = 0;
            eeprom.Output = 0;
            eeprom.Mode = Chip9346_enter_command_mode;
            Log("=== eeprom: begin access, enter command mode");
        }
        if (cs == 0)
        {
            Log("=== eeprom: end access");
            return;
        }
        if (oldSk == 0 && sk != 0)
            ShiftEepromClock(eeprom);
    }
}
