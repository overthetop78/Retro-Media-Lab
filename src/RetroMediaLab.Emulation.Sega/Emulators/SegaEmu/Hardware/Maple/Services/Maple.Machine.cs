namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

public static partial class MapleMachine
{

    public static int PortCount => MapleConfiguration.InputState.Length;


    public static int ExpansionSlotCount => MapleSettings.ExpansionSlotCount;


    public static bool AnyStorageEnabled() => MapleLink.AnyStorageEnabled();


    public static void NotifyStart() => MapleLink.Notify(MapleLinkEvent.Start);

    public static void NotifyLoadState() => MapleLink.Notify(MapleLinkEvent.LoadState);

}
