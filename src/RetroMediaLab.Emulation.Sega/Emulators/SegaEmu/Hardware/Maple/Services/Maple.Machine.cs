using RetroMediaLab.Chips.Controllers.Sega.Maple;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Video.NEC.PowerVr2;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.JVS;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.RFID;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;
using System.IO;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

public static partial class MapleMachine
{

    public static int PortCount => MapleConfiguration.InputState.Length;


    public static int ExpansionSlotCount => MapleSettings.ExpansionSlotCount;


    public static bool AnyStorageEnabled() => MapleLink.AnyStorageEnabled();


    public static void NotifyStart() => MapleLink.Notify(MapleLinkEvent.Start);

    public static void NotifyLoadState() => MapleLink.Notify(MapleLinkEvent.LoadState);

}
