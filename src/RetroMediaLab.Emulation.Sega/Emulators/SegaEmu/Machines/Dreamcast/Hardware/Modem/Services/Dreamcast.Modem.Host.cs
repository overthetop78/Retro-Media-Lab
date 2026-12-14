using System.Diagnostics;
using System.IO;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Network.Interfaces;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Modem;
internal sealed class DreamcastModemHost : IDreamcastModemHost
{
    public int ClockFrequency => Sh4Machine.MainClock;
    public ulong NowTicks => Sh4Machine.GetClockCycles();
    public string GameId => DreamcastSettings.Content.GameId;
    public INetworkSession? NetworkSession => DreamcastNetwork.Transport;

    public int Register(Func<int> callback) => Sh4Machine.RegisterPeripheralEvent(callback);
    public void Request(int id, int ticks) => Sh4Machine.RequestPeripheralEvent(id, ticks);
    public void Unregister(int id) => Sh4Machine.UnregisterPeripheralEvent(id);
    public void CaptureTimer(BinaryWriter writer, int id) => Sh4Machine.CapturePeripheralEvent(writer, id);
    public void RestoreTimer(BinaryReader reader, int id) => Sh4Machine.RestorePeripheralEvent(reader, id);
    public void SetInterrupt(bool asserted) => DreamcastNetwork.ExpansionInterruptChanged?.Invoke(asserted);
    public void ReportUnsupportedDspAccess(int address, int width) => Trace.TraceWarning(DreamcastModem.UnsupportedDspAccess, address, width);
}
