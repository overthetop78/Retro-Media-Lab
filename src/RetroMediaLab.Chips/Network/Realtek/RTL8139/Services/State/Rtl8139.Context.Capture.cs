using System.IO;

namespace RetroMediaLab.Chips.Network.Realtek.RTL8139;

public sealed partial class Rtl8139
{
    internal static void Serialize(Rtl8139State state, BinaryWriter writer)
    {
        writer.Write(state.Pci.Config);
        writer.Write(state.Pci.CheckMask);
        writer.Write(state.Pci.WriteMask);
        writer.Write(System.Runtime.InteropServices.MemoryMarshal.AsBytes(state.Pci.Regions.AsSpan()));
        writer.Write(state.Phys);
        writer.Write(state.Mult);
        foreach (uint value in state.TxStatus)
            writer.Write(value);
        foreach (uint value in state.TxAddr)
            writer.Write(value);
        writer.Write(state.RxBuf);
        writer.Write(state.RxBufferSize);
        writer.Write(state.RxBufPtr);
        writer.Write(state.RxBufAddr);
        writer.Write(state.IntrStatus);
        writer.Write(state.IntrMask);
        writer.Write(state.TxConfig);
        writer.Write(state.RxConfig);
        writer.Write(state.RxMissed);
        writer.Write(state.Cscr);
        writer.Write(state.Cfg9346);
        writer.Write(state.Config0);
        writer.Write(state.Config1);
        writer.Write(state.Config3);
        writer.Write(state.Config4);
        writer.Write(state.Config5);
        writer.Write(state.ClockEnabled);
        writer.Write(state.ChipCommand);
        writer.Write(state.MultiIntr);
        writer.Write(state.BasicModeCtrl);
        writer.Write(state.BasicModeStatus);
        writer.Write(state.NWayAdvert);
        writer.Write(state.NWayLpar);
        writer.Write(state.NWayExpansion);
        writer.Write(state.Config.MacAddress);
        writer.Write(state.CurrentTxDescriptor);
        foreach (ushort value in state.Eeprom.Contents)
            writer.Write(value);
        writer.Write(state.Eeprom.Mode | (state.Eeprom.WriteEnabled ? EepromWriteEnabledContextFlag : 0));
        writer.Write(state.Eeprom.Tick);
        writer.Write(state.Eeprom.Address);
        writer.Write(state.Eeprom.Input);
        writer.Write(state.Eeprom.Output);
        writer.Write(state.Eeprom.Cs);
        writer.Write(state.Eeprom.Sk);
        writer.Write(state.Eeprom.Di);
        writer.Write(state.Eeprom.Do);
        writer.Write(state.Tctr);
        writer.Write(state.TimerInt);
        writer.Write(state.TctrBase);
        state.Bus.CaptureEvent(writer, state.SchedulerId);
    }
}
