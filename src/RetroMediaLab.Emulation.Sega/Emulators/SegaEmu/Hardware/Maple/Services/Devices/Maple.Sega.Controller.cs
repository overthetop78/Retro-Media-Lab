using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Video.NEC.PowerVr2;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.JVS;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.RFID;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;
using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple.MapleDeviceType;
using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple.MapleProtocol;
using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple.MapleDevices;
using System.Buffers.Binary;
using System.Diagnostics;
using System.IO;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal abstract partial class MapleSegaController : MaplePeripheralBase
{
    private readonly PlainJoystickState _joystickState = new();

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


    public override MapleDeviceType DeviceType => SegaController;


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
            {
                PlainJoystickState state = _joystickState;
                state.Reset();
                Config.GetInput(state);
                W32(MFID_0_Input);
                W16(GetButtonState(state));
                for (int i = 0; i < 6; i++)
                    W8(GetAnalogAxis(i, state));
                return MDRS_DataTransfer;
            }

            case MDC_DeviceReset:
            case MDC_DeviceKill:
                return MDRS_DeviceReply;

            default:
                Trace.TraceInformation($"maple_sega_controller: Unknown maple command {command}");
                return MDRE_UnknownCmd;
        }
    }

}
