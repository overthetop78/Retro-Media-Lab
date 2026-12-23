using System.Runtime.ExceptionServices;
using RetroMediaLab.Chips.Network.Realtek.RTL8139;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Bba;

internal sealed partial class Bba
{
    private void Init()
    {
        ReadOnlySpan<byte> macAddress = _macAddress is null ? DefaultMacAddress : _macAddress;
        _device = new Rtl8139(macAddress, this);
        _gaps.Attach(this);
        _gaps.Reset();
        ClearReceive();
        _rxSchedulerId = _host.Register(0, DeliverReceive);
        _host.Request(_rxSchedulerId, RxPollCycles);
    }
    public void Term()
    {
        Exception? failure = null;
        try
        {
            if (_device is { } device)
            {
                try
                {
                    _host.Transport?.Stop();
                }
                catch (Exception error) { failure = error; }
                finally
                {
                    try
                    {
                        device.Dispose();
                    }
                    catch (Exception error)
                    {
                        failure = failure is null ? error : new AggregateException(failure, error);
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
            catch (Exception error)
            {
                failure = failure is null ? error : new AggregateException(failure, error);
            }
            finally
            {
                ClearReceive(releaseBuffers: true);
            }
        }
        if (failure is not null)
            ExceptionDispatchInfo.Throw(failure);
    }
    public void Reset(bool hard)
    {
        if (hard)
        {
            Term();
            if (_host.Enabled)
                Init();
        }
    }

}
