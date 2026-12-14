using RetroMediaLab.Chips.Controllers.Sega.Maple;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Video.NEC.PowerVr2;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.JVS;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.RFID;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;
using static RetroMediaLab.Chips.Controllers.Sega.Maple.MapleDeviceType;
using static RetroMediaLab.Chips.Controllers.Sega.Maple.MapleProtocol;
using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple.MapleDevices;
using System.Buffers.Binary;
using System.Diagnostics;
using System.IO;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal abstract partial class MapleLightGun : MaplePeripheralBase
{
    protected virtual uint TransformKeyCode(uint keyCode)
    {
        MutualExclusion(ref keyCode, DpadUp | DpadDown);
        MutualExclusion(ref keyCode, DpadLeft | DpadRight);
        if ((keyCode & ButtonReload) == 0)
            keyCode &= ~ButtonA;
        return keyCode | 0xff01;
    }


    public override MapleDeviceType DeviceType => LightGun;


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


    public override bool GetLightGunPosition()
    {
        PlainJoystickState state = new();
        Config.GetInput(state);
        Config.GetAbsCoordinates(out int x, out int y);
        if ((state.Keys & ButtonReload) == 0)
            PvrMachineLink.SampleLightGunPosition(-1, -1);
        else
            PvrMachineLink.SampleLightGunPosition(x, y);
        return true;
    }

}
