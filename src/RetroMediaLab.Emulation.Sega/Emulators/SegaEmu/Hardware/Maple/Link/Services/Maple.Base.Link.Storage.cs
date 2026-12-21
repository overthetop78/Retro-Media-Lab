namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal abstract partial class BaseMapleLink
{

    protected readonly bool StorageSupported;

    protected bool VmuStorage;

}

internal abstract partial class BaseMapleLink
{

    protected void DisableStorage()
    {
        if (!VmuStorage)
            return;
        VmuStorage = false;
        if (IsGameStarted)
        {
            int bus = Bus;
            uint ports = Ports;
            RunOnEmulationThread(() =>
            {
                if (bus != -1 && (ports & 1) != 0)
                    Machine.Interface.ReconnectDevice(bus, 0);
                if (bus != -1 && (ports & 2) != 0)
                    Machine.Interface.ReconnectDevice(bus, 1);
            });
        }
    }


    internal override bool StorageEnabled
    {
        get
        {
            if (!IsConnected)
                return false;
            if (!IsGameStarted)
                return StorageSupported && UsePhysicalVmuMemory;
            return VmuStorage;
        }
    }

}
