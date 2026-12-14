using RetroMediaLab.Network.Interfaces;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Bba;
using RetroMediaLab.Chips.Controllers.Sega.GAPS;
using RetroMediaLab.Chips.Network.Realtek.RTL8139;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Bba;

internal sealed partial class Bba : IRtl8139Bus
{
    private readonly IBbaHost _host;
    private readonly Gaps _gaps;
    private Rtl8139? _device;
    private byte[]? _macAddress;

    public Bba(IBbaHost host)
    {
        _host = host;
        _gaps = new Gaps(() => { _device!.Reset(); _host.Transport?.Stop(); }, _host.SetPciInterrupt);
    }

}
