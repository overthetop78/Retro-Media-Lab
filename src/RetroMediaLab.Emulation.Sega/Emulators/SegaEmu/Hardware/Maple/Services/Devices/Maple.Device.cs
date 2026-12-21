using RetroMediaLab.Chips.Controllers.NEC.Holly;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

public abstract unsafe partial class MapleDevice : IDisposable, IHollyMapleDevice
{
    protected internal MapleMachine Machine { get; private set; } = null!;
    internal void BindMachine(MapleMachine machine)
    {
        ArgumentNullException.ThrowIfNull(machine);
        if (Machine is not null) throw new InvalidOperationException();
        Machine = machine;
    }
    public byte MaplePort;

    public byte BusPort;

    public byte BusId;

    public byte PlayerNumber;

    public string LogicalPort = string.Empty;

    public IMapleBus Bus = null!;


    protected internal virtual void OnSetup() { }
    protected virtual void PrepareSetup() { }


    public abstract uint RawDma(uint* input, uint inputLength, uint* output);


    public virtual void Serialize(BinaryWriter writer) => writer.Write(PlayerNumber);


    public virtual void Deserialize(BinaryReader reader, int version) => PlayerNumber = reader.ReadByte();


    public abstract MapleDeviceType DeviceType { get; }


    public virtual bool GetLightGunPosition() => false;

    public virtual ReadOnlyMemory<byte>? GetData() => null;

    public virtual bool LinkStatus() => true;

    public void Setup(uint bus, uint port = 5, int playerNumber = -1)
    {
        MaplePort = (byte)((bus << 6) | (1u << (int)port));
        BusPort = (byte)port;
        BusId = (byte)bus;
        LogicalPort = string.Concat((char)('A' + BusId), BusPort == 5 ? 'x' : (char)('1' + BusPort));
        PlayerNumber = playerNumber == -1 ? BusId : (byte)playerNumber;

        PrepareSetup();
        OnSetup();

    }


    public virtual void Dispose() => Bus = null!;

}
