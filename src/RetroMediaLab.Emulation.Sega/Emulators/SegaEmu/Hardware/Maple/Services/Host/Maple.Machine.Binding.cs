namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

public sealed partial class MapleMachine
{
    internal Func<MapleDeviceType, bool, MapleHostedPeripheral?>? ResolveHostedPeripheral { get; private set; }

    public void BindHostedPeripherals(Func<MapleDeviceType, bool, MapleHostedPeripheral?>? resolver) =>
        ResolveHostedPeripheral = resolver;


    internal Func<MapleDeviceType, MaplePeripheralCommand?>? ResolvePeripheral { get; private set; }

    internal Func<MapleDeviceType, Func<int, bool>?>? ResolvePositionSampler { get; private set; }

    internal Func<MapleDeviceType, MaplePeripheralFrame?>? ResolveRawPeripheral { get; private set; }

    internal Func<MapleDeviceType, IMapleStatefulPeripheral?>? ResolveStatefulPeripheral { get; private set; }


    public void BindPeripherals(Func<MapleDeviceType, MaplePeripheralCommand?>? resolver,
        Func<MapleDeviceType, Func<int, bool>?>? positionSampler = null,
        Func<MapleDeviceType, MaplePeripheralFrame?>? rawResolver = null,
        Func<MapleDeviceType, IMapleStatefulPeripheral?>? statefulResolver = null)
    {
        ResolvePeripheral = resolver;
        ResolvePositionSampler = positionSampler;
        ResolveRawPeripheral = rawResolver;
        ResolveStatefulPeripheral = statefulResolver;
    }


    internal Action<MapleInputState[]>? RefreshInput { get; private set; }


    public void BindInputRefresh(Action<MapleInputState[]>? refreshInput) =>
        RefreshInput = refreshInput;


    public void BindArcadeSettings(Func<(bool Slave, int DrivingSimSlave)>? readSettings) =>
        this.Settings.ReadArcadeSettings = readSettings;

    public void BindHost(Func<bool> usePhysicalVmuMemory, Action<Action> runOnEmulationThread) =>
        this.Links.BindHost(usePhysicalVmuMemory, runOnEmulationThread);

}
