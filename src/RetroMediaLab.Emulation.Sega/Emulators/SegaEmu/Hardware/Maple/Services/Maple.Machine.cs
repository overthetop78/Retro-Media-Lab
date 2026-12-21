namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

public sealed partial class MapleMachine
{
    internal global::RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.DreamcastEmulator Owner { get; }
    internal MapleSettings Settings { get; }
    internal MapleConfiguration Configuration { get; }
    internal MapleInterface Interface { get; }
    internal MapleArcadeDevices Arcade { get; }
    internal MapleHostStorage Storage { get; } = new();
    internal MapleLinkRegistry Links { get; }
    internal MapleVmuAudio Audio { get; } = new();
    internal MapleHaptics Haptics { get; } = new();
    internal MapleNetworkOutput NetworkOutput { get; } = new();
    internal DreamcastMapleController Controllers { get; }
    internal DreamcastMapleLightGun LightGun { get; }
    internal DreamcastMapleParaPara ParaPara { get; }
    internal MapleMachine(global::RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.DreamcastEmulator owner)
    {
        Owner = owner;
        Settings = new MapleSettings(this);
        Configuration = new MapleConfiguration(this);
        Interface = new MapleInterface(this);
        Arcade = new MapleArcadeDevices(this);
        Links = new MapleLinkRegistry(this);
        Controllers = new DreamcastMapleController(this);
        LightGun = new DreamcastMapleLightGun(this);
        ParaPara = new DreamcastMapleParaPara(this);
        Bus = new ProtocolBus(this);
    }

    public int PortCount => this.Configuration.InputState.Length;


    public int ExpansionSlotCount => MapleSettings.ExpansionSlotCount;


    public bool AnyStorageEnabled() => this.Links.AnyStorageEnabled();


    public void NotifyStart() => this.Links.Notify(MapleLinkEvent.Start);

    public void NotifyLoadState() => this.Links.Notify(MapleLinkEvent.LoadState);

}
