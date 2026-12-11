using System.IO;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM;

internal interface IGdRomBus
{
    int ClockFrequency { get; }
    int RegisterEvent(Func<int> callback);
    void RequestEvent(int id, int cycles);
    void UnregisterEvent(int id);
    bool IsEventScheduled(int id);
    void CaptureEvent(BinaryWriter writer, int id);
    void RestoreEvent(BinaryReader reader, int id);
    void SetCommandInterrupt(bool asserted);
}
