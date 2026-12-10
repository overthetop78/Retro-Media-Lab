namespace RetroMediaLab.Chips.Network.Realtek.RTL8139;

public sealed partial class Rtl8139
{
    private static bool ConfigWritable(Rtl8139State state)
    {
        if ((state.Cfg9346 & Chip9346_op_mask) == Cfg9346_ConfigWrite)
            return true;
        Log("Configuration registers are write-protected");
        return false;
    }

    private static void WriteCfg9346(Rtl8139State state, uint value)
    {
        value &= 0xff;
        Log($"Cfg9346 write val=0x{value:x2}");
        value = SetMasked(value, 0x31, state.Cfg9346);
        uint mode = value & 0xc0;
        uint eeprom = value & 0x0f;
        if (mode == 0x80)
            SetEepromWire(state, (eeprom & 8) != 0 ? 1 : 0, (eeprom & 4) != 0 ? 1 : 0, (eeprom & 2) != 0 ? 1 : 0);
        else if (mode == 0x40)
        {
            value = 0;
            for (int i = 0; i < 3; i++)
            {
                ushort word = state.Eeprom.Contents[7 + i];
                state.Config.MacAddress[i * 2] = (byte)word;
                state.Config.MacAddress[i * 2 + 1] = (byte)(word >> 8);
            }
            System.Buffers.Binary.BinaryPrimitives.WriteUInt16LittleEndian(state.Pci.Config, state.Eeprom.Contents[1]);
            System.Buffers.Binary.BinaryPrimitives.WriteUInt16LittleEndian(state.Pci.Config.AsSpan(2), state.Eeprom.Contents[2]);
            Reset(state);
        }
        state.Cfg9346 = (byte)value;
    }

    private static uint ReadCfg9346(Rtl8139State state)
    {
        uint result = state.Cfg9346;
        if ((result & 0xc0) == 0x80)
        {
            if (GetEepromWire(state) != 0)
                result |= 1;
            else
                result &= ~1u;
        }
        Log($"Cfg9346 read val=0x{result:x2}");
        return result;
    }

    private static void WriteConfig0(Rtl8139State state, uint value)
    {
        value &= 0xff;
        Log($"Config0 write val=0x{value:x2}");
        if (!ConfigWritable(state))
            return;
        state.Config0 = (byte)SetMasked(value, 0xf8, state.Config0);
    }

    private static uint ReadConfig0(Rtl8139State state)
    {
        uint result = state.Config0;
        Log($"Config0 read val=0x{result:x2}");
        return result;
    }

    private static void WriteConfig1(Rtl8139State state, uint value)
    {
        value &= 0xff;
        Log($"Config1 write val=0x{value:x2}");
        if (!ConfigWritable(state))
            return;
        state.Config1 = (byte)SetMasked(value, 0x0c, state.Config1);
    }

    private static uint ReadConfig1(Rtl8139State state)
    {
        uint result = state.Config1;
        Log($"Config1 read val=0x{result:x2}");
        return result;
    }

    private static void WriteConfig3(Rtl8139State state, uint value)
    {
        value &= 0xff;
        Log($"Config3 write val=0x{value:x2}");
        if (!ConfigWritable(state))
            return;
        state.Config3 = (byte)SetMasked(value, 0x8f, state.Config3);
    }

    private static uint ReadConfig3(Rtl8139State state)
    {
        uint result = state.Config3;
        Log($"Config3 read val=0x{result:x2}");
        return result;
    }

    private static void WriteConfig4(Rtl8139State state, uint value)
    {
        value &= 0xff;
        Log($"Config4 write val=0x{value:x2}");
        if (!ConfigWritable(state))
            return;
        state.Config4 = (byte)SetMasked(value, 0x0a, state.Config4);
    }

    private static uint ReadConfig4(Rtl8139State state)
    {
        uint result = state.Config4;
        Log($"Config4 read val=0x{result:x2}");
        return result;
    }

    private static void WriteConfig5(Rtl8139State state, uint value)
    {
        value &= 0xff;
        Log($"Config5 write val=0x{value:x2}");
        state.Config5 = (byte)SetMasked(value, 0x80, state.Config5);
    }

    private static uint ReadConfig5(Rtl8139State state)
    {
        uint result = state.Config5;
        Log($"Config5 read val=0x{result:x2}");
        return result;
    }
}
