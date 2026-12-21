using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.RFID;
using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple.MapleDeviceType;
using System.Diagnostics;


namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal static partial class MapleDevices
{
    internal static MapleDevice? Create(MapleMachine machine, MapleDeviceType type, bool physicalStorage)
    {
        if ((machine.Settings.Platform.System == Sh4PlatformSystem.Atomiswave))
        {
            if (type == SegaController)
                return new MapleAtomiswaveController();
            if (type == LightGun)
                return new MapleAtomiswaveLightGun();
        }

        if (machine.ResolveHostedPeripheral?.Invoke(type, physicalStorage) is { } hosted)
            return hosted;

        if (machine.ResolveStatefulPeripheral?.Invoke(type) is { } stateful)
            return new MapleExternalStatefulPeripheral(type, stateful);

        if (machine.ResolveRawPeripheral?.Invoke(type) is { } rawHandler)
            return new MapleExternalRawPeripheral(type, rawHandler);

        if (machine.ResolvePeripheral?.Invoke(type) is { } handler)
            return new MapleExternalPeripheral(type, handler, machine.ResolvePositionSampler?.Invoke(type));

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
