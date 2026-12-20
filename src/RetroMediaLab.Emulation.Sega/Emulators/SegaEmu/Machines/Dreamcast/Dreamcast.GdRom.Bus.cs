using DreamcastBoard = RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.DreamcastEmulator;
using System.IO;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Controllers.NEC.Holly;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed class DreamcastGdRomBus : IGdRomBus
{
    public int ClockFrequency => Sh4Machine.MainClock;
    public int RegisterEvent(Func<int> callback) => DreamcastBoard.Instance.Sh4.RegisterPeripheralEvent(callback);
    public void RequestEvent(int id, int cycles) => DreamcastBoard.Instance.Sh4.RequestPeripheralEvent(id, cycles);
    public void UnregisterEvent(int id) => DreamcastBoard.Instance.Sh4.UnregisterPeripheralEvent(id);
    public bool IsEventScheduled(int id) => DreamcastBoard.Instance.Sh4.IsPeripheralEventScheduled(id);
    public void CaptureEvent(BinaryWriter writer, int id) => DreamcastBoard.Instance.Sh4.CapturePeripheralEvent(writer, id);
    public void RestoreEvent(BinaryReader reader, int id) => DreamcastBoard.Instance.Sh4.RestorePeripheralEvent(reader, id);
    public void SetCommandInterrupt(bool asserted) => DreamcastEmulator.Instance.Holly.SetGdRomCommandInterrupt(asserted);
}
