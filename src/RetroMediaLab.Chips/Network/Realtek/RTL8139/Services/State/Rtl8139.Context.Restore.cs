using System.IO;

namespace RetroMediaLab.Chips.Network.Realtek.RTL8139;

public sealed partial class Rtl8139
{
    internal static bool Deserialize(Rtl8139State? state, BinaryReader reader, int version)
    {
        if (state is null)
        {
            Span<byte> skipped = stackalloc byte[1221];
            reader.BaseStream.ReadExactly(skipped);
            return false;
        }
        reader.BaseStream.ReadExactly(state.Pci.Config);
        reader.BaseStream.ReadExactly(state.Pci.CheckMask);
        reader.BaseStream.ReadExactly(state.Pci.WriteMask);
        reader.BaseStream.ReadExactly(System.Runtime.InteropServices.MemoryMarshal.AsBytes(state.Pci.Regions.AsSpan()));
        reader.BaseStream.ReadExactly(state.Phys);
        reader.BaseStream.ReadExactly(state.Mult);
        for (int i = 0; i < state.TxStatus.Length; i++)
            state.TxStatus[i] = reader.ReadUInt32();
        for (int i = 0; i < state.TxAddr.Length; i++)
            state.TxAddr[i] = reader.ReadUInt32();
        state.RxBuf = reader.ReadUInt32();
        state.RxBufferSize = reader.ReadUInt32();
        state.RxBufPtr = reader.ReadUInt32();
        state.RxBufAddr = reader.ReadUInt32();
        state.IntrStatus = reader.ReadUInt16();
        state.IntrMask = reader.ReadUInt16();
        state.TxConfig = reader.ReadUInt32();
        state.RxConfig = reader.ReadUInt32();
        state.RxMissed = reader.ReadUInt32();
        state.Cscr = reader.ReadUInt16();
        state.Cfg9346 = reader.ReadByte();
        state.Config0 = reader.ReadByte();
        state.Config1 = reader.ReadByte();
        state.Config3 = reader.ReadByte();
        state.Config4 = reader.ReadByte();
        state.Config5 = reader.ReadByte();
        state.ClockEnabled = reader.ReadByte();
        state.ChipCommand = reader.ReadByte();
        state.MultiIntr = reader.ReadUInt16();
        state.BasicModeCtrl = reader.ReadUInt16();
        state.BasicModeStatus = reader.ReadUInt16();
        state.NWayAdvert = reader.ReadUInt16();
        state.NWayLpar = reader.ReadUInt16();
        state.NWayExpansion = reader.ReadUInt16();
        reader.BaseStream.ReadExactly(state.Config.MacAddress);
        state.CurrentTxDescriptor = reader.ReadUInt32();
        for (int i = 0; i < state.Eeprom.Contents.Length; i++)
            state.Eeprom.Contents[i] = reader.ReadUInt16();
        int eepromMode = reader.ReadInt32();
        state.Eeprom.Mode = eepromMode & 0xff;
        state.Eeprom.WriteEnabled = (eepromMode & EepromWriteEnabledContextFlag) != 0;
        state.Eeprom.Tick = reader.ReadUInt32();
        state.Eeprom.Address = reader.ReadByte();
        state.Eeprom.Input = reader.ReadUInt16();
        state.Eeprom.Output = reader.ReadUInt16();
        state.Eeprom.Cs = reader.ReadByte();
        state.Eeprom.Sk = reader.ReadByte();
        state.Eeprom.Di = reader.ReadByte();
        state.Eeprom.Do = reader.ReadByte();
        state.Tctr = reader.ReadUInt32();
        state.TimerInt = reader.ReadUInt32();
        state.TctrBase = reader.ReadInt64();
        if (version >= 833)
            state.Bus.RestoreEvent(reader, state.SchedulerId);

        SetNextTimer(state);
        UpdateIrq(state);
        return (state.ChipCommand & CmdRxEnb) != 0;
    }
}
