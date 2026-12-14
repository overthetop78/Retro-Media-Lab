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

internal static partial class MapleDevices
{
    internal static MapleDevice? Create(MapleDeviceType type, bool physicalStorage)
    {
        if ((MapleSettings.Platform.System == Sh4PlatformSystem.Atomiswave))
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
