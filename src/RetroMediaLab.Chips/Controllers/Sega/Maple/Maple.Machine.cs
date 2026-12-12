using System.IO;

namespace RetroMediaLab.Chips.Controllers.Sega.Maple;

public delegate byte MaplePeripheralCommand(int player, byte command, Span<byte> response, out int length);
public delegate int MaplePeripheralFrame(int player, ReadOnlySpan<uint> input, Span<uint> output);

public abstract unsafe class MapleHostedPeripheral(MapleDeviceType type) : MapleBase
{
    internal sealed override MapleDeviceType DeviceType => type;
    internal sealed override void OnSetup() => Initialize();
    internal sealed override bool LinkStatus() => IsLinkReady();
    internal sealed override ReadOnlyMemory<byte>? GetData() => GetPersistentData();

    internal sealed override void Serialize(BinaryWriter writer)
    {
        base.Serialize(writer);
        WriteState(writer);
    }

    internal sealed override void Deserialize(BinaryReader reader, int version)
    {
        base.Deserialize(reader, version);
        ReadState(reader, version);
    }

    protected virtual void Initialize() { }
    protected virtual bool IsLinkReady() => true;
    protected virtual ReadOnlyMemory<byte>? GetPersistentData() => null;
    protected virtual void WriteState(BinaryWriter writer) { }
    protected virtual void ReadState(BinaryReader reader, int version) { }

    protected bool HasPhysicalLink => MapleLink.GetMapleLink(BusId, BusPort) is not null;
    protected bool IsPhysicalLinkConnected => MapleLink.GetMapleLink(BusId, BusPort)?.IsConnected ?? false;

    protected void SendPhysicalFrame(in MapleMessage request) =>
        MapleLink.GetMapleLink(BusId, BusPort)?.Send(request);

    protected bool ExchangePhysicalFrame(in MapleMessage request, out MapleMessage response)
    {
        response = default;
        return MapleLink.GetMapleLink(BusId, BusPort)?.SendReceive(request, out response) ?? false;
    }

    protected bool HandlePhysicalError(in MapleMessage request) =>
        MapleLink.GetMapleLink(BusId, BusPort)?.HandleGetLastError(request) ?? false;
}

public interface IMapleStatefulPeripheral
{
    byte Reply(int player, byte command, ReadOnlySpan<byte> request, Span<byte> response, out int length, out bool relay);
    void Serialize(BinaryWriter writer);
    void Deserialize(BinaryReader reader, int version);
}

internal sealed unsafe class MapleExternalStatefulPeripheral(
    MapleDeviceType type, IMapleStatefulPeripheral device) : MapleBase
{
    internal override MapleDeviceType DeviceType => type;

    public override void Dispose()
    {
        try
        {
            (device as IDisposable)?.Dispose();
        }
        finally
        {
            base.Dispose();
        }
    }

    protected override uint Dma(uint command)
    {
        var request = new ReadOnlySpan<byte>(DmaBufferIn, (int)ReadCount);
        var response = new Span<byte>(DmaBufferOut, (MapleInterface.DmaOutputWordCount - 1) * sizeof(uint));
        byte result = device.Reply(PlayerNumber, (byte)command, request, response, out int length, out bool relay);
        *DmaCountOut = (uint)length;
        if (relay)
            RelayMapleLink();
        return result;
    }

    internal override void Serialize(BinaryWriter writer)
    {
        base.Serialize(writer);
        device.Serialize(writer);
    }

    internal override void Deserialize(BinaryReader reader, int version)
    {
        base.Deserialize(reader, version);
        device.Deserialize(reader, version);
    }
}

internal sealed unsafe class MapleExternalRawPeripheral(MapleDeviceType type, MaplePeripheralFrame handler) : MapleDevice
{
    internal override MapleDeviceType DeviceType => type;

    internal override uint RawDma(uint* input, uint inputLength, uint* output) =>
        (uint)handler(PlayerNumber, new ReadOnlySpan<uint>(input, (int)(inputLength / sizeof(uint))),
            new Span<uint>(output, MapleInterface.DmaOutputWordCount));
}

internal sealed class MapleExternalPeripheral(
    MapleDeviceType type, MaplePeripheralCommand handler, Func<int, bool>? samplePosition) : MapleBase
{
    internal override MapleDeviceType DeviceType => type;
    internal override bool GetLightGunPosition() => samplePosition?.Invoke(PlayerNumber) ?? false;

    protected override uint Dma(uint command)
    {
        Span<byte> payload = stackalloc byte[byte.MaxValue * sizeof(uint)];
        byte result = handler(PlayerNumber, (byte)command, payload, out int length);
        WBytes(payload[..length]);
        return result;
    }
}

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

    public static void ClearDigests()
    {
        Array.Clear(MapleSettings.EepromDigest);
        Array.Clear(MapleSettings.VmuDigest);
    }

    public static int PortCount => MapleConfiguration.InputState.Length;

    public static (int X, int Y, bool Pressed) ReadAbsolutePointer(int port)
    {
        MapleInputState input = MapleConfiguration.InputState[port];
        return (input.AbsolutePosition.X, input.AbsolutePosition.Y, (input.MouseButtons & 4) == 0);
    }

    public static void SetAbsolutePointer(int port, int x, int y)
    {
        MapleInputState input = MapleConfiguration.InputState[port];
        input.AbsolutePosition.X = x;
        input.AbsolutePosition.Y = y;
    }

    public static int ExpansionSlotCount => MapleSettings.ExpansionSlotCount;

    public static void ConfigurePort(int port, MapleDeviceType device, ReadOnlySpan<MapleDeviceType> expansions)
    {
        if (expansions.Length > ExpansionSlotCount)
            throw new ArgumentOutOfRangeException(nameof(expansions));

        MapleSettings.MainDevices[port] = device;
        for (int slot = 0; slot < ExpansionSlotCount; slot++)
            MapleSettings.ExpansionDevices[port, slot] = slot < expansions.Length ? expansions[slot] : MapleDeviceType.None;
    }


    public static (uint Keys, short X, short Y, ushort LeftTrigger, ushort RightTrigger) ReadControllerInput(int port)
    {
        MapleInputState input = MapleConfiguration.InputState[port];
        return (input.Keys,
            input.FullAxes[(int)PlainJoystickAxis.X1],
            input.FullAxes[(int)PlainJoystickAxis.Y1],
            input.HalfAxes[(int)PlainJoystickTrigger.L],
            input.HalfAxes[(int)PlainJoystickTrigger.R]);
    }

    public static (short X, short Y) ReadSecondaryStick(int port)
    {
        var axes = MapleConfiguration.InputState[port].FullAxes;
        return (axes[(int)PlainJoystickAxis.X2], axes[(int)PlainJoystickAxis.Y2]);
    }

    public static short ReadThirdHorizontalAxis(int port) =>
        MapleConfiguration.InputState[port].FullAxes[(int)PlainJoystickAxis.X3];

    public static void SetThirdHorizontalAxis(int port, short value) =>
        MapleConfiguration.InputState[port].FullAxes[(int)PlainJoystickAxis.X3] = value;

    public static void SetControllerInput(int port, uint keys, short x, short y, ushort leftTrigger, ushort rightTrigger,
        short secondaryX = 0, short secondaryY = 0)
    {
        MapleInputState input = MapleConfiguration.InputState[port];
        input.Keys = keys;
        input.FullAxes[(int)PlainJoystickAxis.X1] = x;
        input.FullAxes[(int)PlainJoystickAxis.Y1] = y;
        input.FullAxes[(int)PlainJoystickAxis.X2] = secondaryX;
        input.FullAxes[(int)PlainJoystickAxis.Y2] = secondaryY;
        input.HalfAxes[(int)PlainJoystickTrigger.L] = leftTrigger;
        input.HalfAxes[(int)PlainJoystickTrigger.R] = rightTrigger;
    }

    public static void ConfigureStorage(Func<string> arcadePath) => MapleHostStorage.Configure(arcadePath);

    public static bool AnyStorageEnabled() => MapleLink.AnyStorageEnabled();
    public static void SetMultiboardSlaves(int count) => MapleSettings.MultiboardSlaves = count;
    public static void BindHost(Func<bool> usePhysicalVmuMemory, Action<Action> runOnEmulationThread) =>
        MapleLink.BindHost(usePhysicalVmuMemory, runOnEmulationThread);

    public static void NotifyStart() => MapleLink.Notify(MapleLinkEvent.Start);
    public static void NotifyTerminate() => MapleLink.Notify(MapleLinkEvent.Terminate);
    public static void NotifyLoadState() => MapleLink.Notify(MapleLinkEvent.LoadState);
    public static void CreateDevices() => MapleConfiguration.CreateDevices();
    public static void ReconnectPort(int port) => MapleInterface.ReconnectDevice(port, MapleSettings.ExpansionSlotCount);
    public static void DestroyDevices(bool full = true) => MapleConfiguration.DestroyDevices(full);
    public static void SerializeDevices(BinaryWriter writer, Action<BinaryWriter>? captureController = null) => MapleConfiguration.SerializeDevices(writer, captureController);
    public static void DeserializeDevices(BinaryReader reader, int version, bool rollback, Action<BinaryReader, int>? restoreController = null) =>
        MapleConfiguration.DeserializeDevices(reader, version, rollback, restoreController);
    public static void NotifyVBlank() => MapleInterface.VBlank();
}
