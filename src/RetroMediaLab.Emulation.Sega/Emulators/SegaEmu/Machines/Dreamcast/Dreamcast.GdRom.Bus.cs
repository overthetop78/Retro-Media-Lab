using DreamcastBoard = RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.DreamcastEmulator;
using System.IO;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Controllers.NEC.Holly;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed class DreamcastGdRomBus(Sh4Machine sh4, Action<bool> setCommandInterrupt) : IGdRomBus
{
    public int ClockFrequency => Sh4Machine.MainClock;
    public int RegisterEvent(Func<int> callback) => sh4.RegisterPeripheralEvent(callback);
    public void RequestEvent(int id, int cycles) => sh4.RequestPeripheralEvent(id, cycles);
    public void UnregisterEvent(int id) => sh4.UnregisterPeripheralEvent(id);
    public bool IsEventScheduled(int id) => sh4.IsPeripheralEventScheduled(id);
    public void CaptureEvent(BinaryWriter writer, int id) => sh4.CapturePeripheralEvent(writer, id);
    public void RestoreEvent(BinaryReader reader, int id) => sh4.RestorePeripheralEvent(reader, id);
    public void SetCommandInterrupt(bool asserted) => setCommandInterrupt(asserted);
}
