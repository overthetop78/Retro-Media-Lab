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
    internal static Func<MapleDeviceType, bool, MapleHostedPeripheral?>? ResolveHostedPeripheral { get; private set; }

    public static void BindHostedPeripherals(Func<MapleDeviceType, bool, MapleHostedPeripheral?>? resolver) =>
        ResolveHostedPeripheral = resolver;


    internal static Func<MapleDeviceType, MaplePeripheralCommand?>? ResolvePeripheral { get; private set; }

    internal static Func<MapleDeviceType, Func<int, bool>?>? ResolvePositionSampler { get; private set; }

    internal static Func<MapleDeviceType, MaplePeripheralFrame?>? ResolveRawPeripheral { get; private set; }

    internal static Func<MapleDeviceType, IMapleStatefulPeripheral?>? ResolveStatefulPeripheral { get; private set; }


    public static void BindPeripherals(Func<MapleDeviceType, MaplePeripheralCommand?>? resolver,
        Func<MapleDeviceType, Func<int, bool>?>? positionSampler = null,
        Func<MapleDeviceType, MaplePeripheralFrame?>? rawResolver = null,
        Func<MapleDeviceType, IMapleStatefulPeripheral?>? statefulResolver = null)
    {
        ResolvePeripheral = resolver;
        ResolvePositionSampler = positionSampler;
        ResolveRawPeripheral = rawResolver;
        ResolveStatefulPeripheral = statefulResolver;
    }


    internal static Action<MapleInputState[]>? RefreshInput { get; private set; }


    public static void BindInputRefresh(Action<MapleInputState[]>? refreshInput) =>
        RefreshInput = refreshInput;


    public static void BindArcadeSettings(Func<(bool Slave, int DrivingSimSlave)>? readSettings) =>
        MapleSettings.ReadArcadeSettings = readSettings;

    public static void BindHost(Func<bool> usePhysicalVmuMemory, Action<Action> runOnEmulationThread) =>
        MapleLink.BindHost(usePhysicalVmuMemory, runOnEmulationThread);

}
