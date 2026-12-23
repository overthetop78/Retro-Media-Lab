using RetroMediaLab.Emulation.Sega.Common.Constants;
using RetroMediaLab.Emulation.Sega.Common.Exceptions;
using System.Diagnostics;
using System.IO;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Network.Interfaces;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Modem;
internal sealed class DreamcastModemHost(DreamcastEmulator owner, DreamcastNetwork network) : IDreamcastModemHost
{
    public int ClockFrequency => Sh4Machine.MainClock;
    public ulong NowTicks => owner.Sh4.GetClockCycles();
    public string GameId => owner.Settings.Content.GameId;
    public INetworkSession? NetworkSession => network.Transport;

    public int Register(Func<int> callback) => owner.Sh4.RegisterPeripheralEvent(callback);
    public void Request(int id, int ticks) => owner.Sh4.RequestPeripheralEvent(id, ticks);
    public void Unregister(int id) => owner.Sh4.UnregisterPeripheralEvent(id);
    public void CaptureTimer(BinaryWriter writer, int id) => owner.Sh4.CapturePeripheralEvent(writer, id);
    public void RestoreTimer(BinaryReader reader, int id) => owner.Sh4.RestorePeripheralEvent(reader, id);
    public void SetInterrupt(bool asserted) => network.ExpansionInterruptChanged?.Invoke(asserted);
    public void ReportUnsupportedDspAccess(int address, int width) => Trace.TraceWarning(ExceptionText.Get(CoreErrorResourceKeys.ModemUnsupportedDspAccess, address, width));
}
