namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

public sealed partial class MapleMachine
{
    public void NotifyTerminate() => this.Links.Notify(MapleLinkEvent.Terminate);

    public void CreateDevices() => this.Configuration.CreateDevices();

    public void ReconnectPort(int port) => this.Interface.ReconnectDevice(port, MapleSettings.ExpansionSlotCount);

    public void DestroyDevices(bool full = true) => this.Configuration.DestroyDevices(full);

    public void NotifyVBlank() => this.Interface.VBlank();

}
