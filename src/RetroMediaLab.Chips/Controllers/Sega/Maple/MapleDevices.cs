using static RetroMediaLab.Chips.Controllers.Sega.Maple.MapleProtocol;
using System.Buffers.Binary;
using System.Diagnostics;
using System.IO;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Video.NEC.PowerVr2;
using static RetroMediaLab.Chips.Controllers.Sega.Maple.MapleDevices;
using static RetroMediaLab.Chips.Controllers.Sega.Maple.MapleDeviceType;

using RetroMediaLab.Chips.Dreamcast;

namespace RetroMediaLab.Chips.Controllers.Sega.Maple;

internal static partial class MapleDevices
{
    internal const string SegaControllerName = "Dreamcast Controller";
    internal const string SegaDreameyeName1 = "Dreamcast Camera Flash  Device";
    internal const string SegaDreameyeName2 = "Dreamcast Camera Flash LDevice";
    internal const string SegaLightGunName = "Dreamcast Gun";
    internal const string SegaBrand = "Produced By or Under License From SEGA ENTERPRISES,LTD.";

    internal const uint ButtonC = 1u << 0;
    internal const uint ButtonB = 1u << 1;
    internal const uint ButtonA = 1u << 2;
    internal const uint ButtonStart = 1u << 3;
    internal const uint DpadUp = 1u << 4;
    internal const uint DpadDown = 1u << 5;
    internal const uint DpadLeft = 1u << 6;
    internal const uint DpadRight = 1u << 7;
    internal const uint ButtonY = 1u << 9;
    internal const uint ButtonX = 1u << 10;
    internal const uint Dpad2Up = 1u << 12;
    internal const uint Dpad2Down = 1u << 13;
    internal const uint Dpad2Left = 1u << 14;
    internal const uint Dpad2Right = 1u << 15;
    internal const uint ButtonReload = 1u << 16;

    internal static void MutualExclusion(ref uint keyCode, uint mask)
    {
        if ((keyCode & mask) == 0)
            keyCode |= mask;
    }
}

public abstract partial class MapleDevice
{
    internal void Setup(uint bus, uint port = 5, int playerNumber = -1)
    {
        MaplePort = (byte)((bus << 6) | (1u << (int)port));
        BusPort = (byte)port;
        BusId = (byte)bus;
        LogicalPort = string.Concat((char)('A' + BusId), BusPort == 5 ? 'x' : (char)('1' + BusPort));
        PlayerNumber = playerNumber == -1 ? BusId : (byte)playerNumber;
        Config = new MapleConfigMap(this);
        OnSetup();
        MapleInterface.Devices[bus, port] = this;
    }

    public virtual void Dispose() => Config = null!;
}

public abstract unsafe partial class MapleBase
{
    protected bool RelayMapleLink()
    {
        var link = MapleLink.GetMapleLink(BusId, BusPort);
        return link is null || link.Send(*InMessage);
    }
}

internal abstract class MapleSegaController : MapleBase
{
    protected virtual uint GetCapabilities() => 0xfe060f00;

    protected virtual ushort GetButtonState(PlainJoystickState state)
    {
        uint keyCode = state.Keys;
        MutualExclusion(ref keyCode, DpadUp | DpadDown);
        MutualExclusion(ref keyCode, DpadLeft | DpadRight);
        return (ushort)(keyCode | 0xf901);
    }

    protected virtual uint GetAnalogAxis(int index, PlainJoystickState state)
    {
        if (index is 2 or 3)
        {
            sbyte x = (sbyte)(state.Joy[(int)PlainJoystickAxis.X1] - 128);
            sbyte y = (sbyte)(state.Joy[(int)PlainJoystickAxis.Y1] - 128);
            LimitJoystickMagnitude(128, ref x, ref y);
            return (uint)((index == 2 ? x : y) + 128);
        }
        if (index == 0)
            return state.Trigger[(int)PlainJoystickTrigger.R];
        if (index == 1)
            return state.Trigger[(int)PlainJoystickTrigger.L];
        return 0x80;
    }

    internal override MapleDeviceType DeviceType => SegaController;

    protected virtual string DeviceName => SegaControllerName;
    protected virtual string DeviceBrand => SegaBrand;
    protected virtual uint GetCurrent(bool maximum) => maximum ? 0x01f4u : 0x01aeu;

    protected override uint Dma(uint command)
    {
        switch (command)
        {
            case MDC_DeviceRequest:
            case MDC_AllStatusReq:
                W32(MFID_0_Input);
                W32(GetCapabilities());
                W32(0);
                W32(0);
                W8(0xff);
                W8(0);
                WString(DeviceName, 30);
                WString(DeviceBrand, 60);
                W16(GetCurrent(false));
                W16(GetCurrent(true));
                if (command == MDC_AllStatusReq)
                {
                    WBytes("Version 1.010,1998/09/28,315-6211-AB   ,Analog Module : The 4th Edition.5/8  +DF"u8);
                    return MDRS_DeviceStatusAll;
                }
                return MDRS_DeviceStatus;

            case MDCF_GetCondition:
                PlainJoystickState state = new();
                Config.GetInput(state);
                W32(MFID_0_Input);
                W16(GetButtonState(state));
                for (int i = 0; i < 6; i++)
                    W8(GetAnalogAxis(i, state));
                return MDRS_DataTransfer;

            case MDC_DeviceReset:
            case MDC_DeviceKill:
                return MDRS_DeviceReply;

            default:
                Trace.TraceInformation($"maple_sega_controller: Unknown maple command {command}");
                return MDRE_UnknownCmd;
        }
    }
}

internal sealed class MapleAtomiswaveController : MapleSegaController
{
    protected override uint GetCapabilities() => 0xff663f00;

    protected override ushort GetButtonState(PlainJoystickState state)
    {
        uint keyCode = state.Keys;
        MutualExclusion(ref keyCode, (uint)(AtomiswaveKey.Up | AtomiswaveKey.Down));
        MutualExclusion(ref keyCode, (uint)(AtomiswaveKey.Left | AtomiswaveKey.Right));
        return (ushort)(keyCode | (uint)AtomiswaveKey.Trigger);
    }

    protected override uint GetAnalogAxis(int index, PlainJoystickState state)
        => index < 2 || index > 5 ? 0x80u : state.Joy[index - 2];
}

internal abstract class MapleLightGun : MapleBase
{
    protected virtual uint TransformKeyCode(uint keyCode)
    {
        MutualExclusion(ref keyCode, DpadUp | DpadDown);
        MutualExclusion(ref keyCode, DpadLeft | DpadRight);
        if ((keyCode & ButtonReload) == 0)
            keyCode &= ~ButtonA;
        return keyCode | 0xff01;
    }

    internal override MapleDeviceType DeviceType => LightGun;

    protected override uint Dma(uint command)
    {
        switch (command)
        {
            case MDC_DeviceRequest:
            case MDC_AllStatusReq:
                W32(MFID_7_LightGun | MFID_0_Input);
                W32(0);
                W32(0xfe000000);
                W32(0);
                W8(1);
                W8(0);
                WString(SegaLightGunName, 30);
                WString(SegaBrand, 60);
                W16(0x0069);
                W16(0x0120);
                return command == MDC_DeviceRequest ? MDRS_DeviceStatus : MDRS_DeviceStatusAll;

            case MDCF_GetCondition:
                PlainJoystickState state = new();
                Config.GetInput(state);
                W32(MFID_0_Input);
                W16(TransformKeyCode(state.Keys));
                W16(0);
                W32(0x80808080);
                return MDRS_DataTransfer;

            case MDC_DeviceReset:
            case MDC_DeviceKill:
                return MDRS_DeviceReply;

            default:
                Trace.TraceInformation($"Light gun: unknown MAPLE COMMAND {command}");
                return MDRE_UnknownCmd;
        }
    }

    internal override bool GetLightGunPosition()
    {
        PlainJoystickState state = new();
        Config.GetInput(state);
        Config.GetAbsCoordinates(out int x, out int y);
        if ((state.Keys & ButtonReload) == 0)
            PvrScanGenerator.ReadLightgunPosition(-1, -1);
        else
            PvrScanGenerator.ReadLightgunPosition(x, y);
        return true;
    }
}

internal sealed class MapleAtomiswaveLightGun : MapleLightGun
{
    protected override uint TransformKeyCode(uint keyCode)
    {
        MutualExclusion(ref keyCode, (uint)(AtomiswaveKey.Up | AtomiswaveKey.Down));
        MutualExclusion(ref keyCode, (uint)(AtomiswaveKey.Left | AtomiswaveKey.Right));
        return (keyCode & (uint)AtomiswaveKey.Trigger) == 0 ? ~(uint)AtomiswaveKey.Button0 : uint.MaxValue;
    }
}

internal static partial class MapleDevices
{
    internal static MapleDevice? Create(MapleDeviceType type, bool physicalStorage)
    {
        if (MapleSettings.Platform.IsAtomiswave)
        {
            if (type == SegaController)
                return new MapleAtomiswaveController();
            if (type == LightGun)
                return new MapleAtomiswaveLightGun();
        }

        if (MapleMachine.ResolveHostedPeripheral?.Invoke(type, physicalStorage) is { } hosted)
            return hosted;

        if (MapleMachine.ResolveStatefulPeripheral?.Invoke(type) is { } stateful)
            return new MapleExternalStatefulPeripheral(type, stateful);

        if (MapleMachine.ResolveRawPeripheral?.Invoke(type) is { } rawHandler)
            return new MapleExternalRawPeripheral(type, rawHandler);

        if (MapleMachine.ResolvePeripheral?.Invoke(type) is { } handler)
            return new MapleExternalPeripheral(type, handler, MapleMachine.ResolvePositionSampler?.Invoke(type));

        switch (type)
        {
            case NaomiJamma:
                return MapleMie.Create();
            case RfidReaderWriter:
                return MapleRfidReaderWriter.Create();
            default:
                Trace.TraceError($"Invalid device type {(int)type}");
                break;
        }
        return null;
    }
}
