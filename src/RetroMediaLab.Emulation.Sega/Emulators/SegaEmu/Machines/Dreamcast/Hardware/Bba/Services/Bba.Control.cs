using RetroMediaLab.Chips.Network.Realtek.RTL8139;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Bba;

internal sealed partial class Bba
{
    private void Init()
    {
        _device = new Rtl8139(_macAddress ?? [0x0c, 0x0a, 0x0f, 0x0e, 0, 0], this);
        _gaps.Attach(_device);
        _gaps.Reset();
        ClearReceive();
        _rxSchedulerId = _host.Register(0, DeliverReceive);
        _host.Request(_rxSchedulerId, RxPollCycles);
    }
    public void Term()
    {
        try
        {
            if (_device is { } device)
            {
                try
                {
                    _host.Transport?.Stop();
                }
                finally
                {
                    try
                    {
                        device.Dispose();
                    }
                    finally
                    {
                        _device = null;
                        _gaps.Attach(null);
                    }
                }
            }
        }
        finally
        {
            try
            {
                if (_rxSchedulerId != -1)
                {
                    _host.Unregister(_rxSchedulerId);
                    _rxSchedulerId = -1;
                }
            }
            finally
            {
                ClearReceive(releaseBuffers: true);
            }
        }
    }
    public void Reset(bool hard)
    {
        if (hard)
        {
            Term();
            var platform = _host;
            if (_host.Enabled && (platform.IsSupported))
                Init();
        }
    }

}
