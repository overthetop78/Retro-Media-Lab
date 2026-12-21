namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

public sealed partial class MapleMachine
{

    public void ConfigurePort(int port, MapleDeviceType device, ReadOnlySpan<MapleDeviceType> expansions)
    {
        if (expansions.Length > ExpansionSlotCount)
            throw new ArgumentOutOfRangeException(nameof(expansions));

        this.Settings.MainDevices[port] = device;
        for (int slot = 0; slot < ExpansionSlotCount; slot++)
            this.Settings.ExpansionDevices[port, slot] = slot < expansions.Length ? expansions[slot] : MapleDeviceType.None;
    }


    public void ConfigureStorage(Func<string> arcadePath) => this.Storage.Configure(arcadePath);

}
