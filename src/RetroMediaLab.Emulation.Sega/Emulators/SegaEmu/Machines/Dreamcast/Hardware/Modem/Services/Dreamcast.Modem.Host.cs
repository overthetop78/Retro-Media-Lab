using DreamcastBoard = RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.DreamcastEmulator;
using System.Diagnostics;
using System.IO;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Network.Interfaces;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Modem;
internal sealed class DreamcastModemHost : IDreamcastModemHost
{
    public int ClockFrequency => Sh4Machine.MainClock;
    public ulong NowTicks => DreamcastBoard.Instance.Sh4.GetClockCycles();
    public string GameId => DreamcastSettings.Content.GameId;
    public INetworkSession? NetworkSession => DreamcastNetwork.Transport;

    public int Register(Func<int> callback) => DreamcastBoard.Instance.Sh4.RegisterPeripheralEvent(callback);
    public void Request(int id, int ticks) => DreamcastBoard.Instance.Sh4.RequestPeripheralEvent(id, ticks);
    public void Unregister(int id) => DreamcastBoard.Instance.Sh4.UnregisterPeripheralEvent(id);
    public void CaptureTimer(BinaryWriter writer, int id) => DreamcastBoard.Instance.Sh4.CapturePeripheralEvent(writer, id);
    public void RestoreTimer(BinaryReader reader, int id) => DreamcastBoard.Instance.Sh4.RestorePeripheralEvent(reader, id);
    public void SetInterrupt(bool asserted) => DreamcastNetwork.ExpansionInterruptChanged?.Invoke(asserted);
    public void ReportUnsupportedDspAccess(int address, int width) => Trace.TraceWarning(DreamcastModem.UnsupportedDspAccess, address, width);
}
