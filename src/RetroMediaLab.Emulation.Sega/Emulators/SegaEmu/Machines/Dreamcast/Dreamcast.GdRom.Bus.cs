using System.IO;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Controllers.Sega.Holly;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed class DreamcastGdRomBus : IGdRomBus
{
    public int ClockFrequency => Sh4Machine.MainClock;
    public int RegisterEvent(Func<int> callback) => Sh4Machine.RegisterPeripheralEvent(callback);
    public void RequestEvent(int id, int cycles) => Sh4Machine.RequestPeripheralEvent(id, cycles);
    public void UnregisterEvent(int id) => Sh4Machine.UnregisterPeripheralEvent(id);
    public bool IsEventScheduled(int id) => Sh4Machine.IsPeripheralEventScheduled(id);
    public void CaptureEvent(BinaryWriter writer, int id) => Sh4Machine.CapturePeripheralEvent(writer, id);
    public void RestoreEvent(BinaryReader reader, int id) => Sh4Machine.RestorePeripheralEvent(reader, id);
    public void SetCommandInterrupt(bool asserted) => DreamcastEmulator.Instance.Holly.SetGdRomCommandInterrupt(asserted);
}
